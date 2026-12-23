using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Pathfinding;

namespace NpcMeetup;

public sealed partial class ModEntry : Mod
{
    private const string SaveKey = "meetups";
    private const string ScheduleKey = "cjber.NpcMeetup";
    private const string StateMessage = "state";
    private const string RequestMessage = "request";
    private const string NoticeMessage = "notice";

    private ModConfig config = new();
    private KeybindList askKey = KeybindList.Parse("N");
    private List<Meetup> meetups = new();

    /// <summary>Meetups whose villager has no walking route: they are moved at the meeting time and moved back after.</summary>
    private readonly Dictionary<Meetup, ScheduleStop> warpBack = new();

    /// <summary>Schedule changes made for meetups today, so a cancel can put the villager's day back.</summary>
    private readonly Dictionary<Meetup, AppliedSchedule> applied = new();

    /// <summary>Meetups today that already told the player their villager is waiting.</summary>
    private readonly HashSet<Meetup> announced = new();

    /// <summary>The tile each of today's villagers waits on, so two meetups at one place don't stack them.</summary>
    private readonly Dictionary<Meetup, Point> spots = new();

    private sealed class AppliedSchedule
    {
        public ScheduleOverlay<SchedulePathDescription> Overlay { get; init; } = new();
        public List<SchedulePathDescription> QueuedRemoved { get; init; } = new();
        public ScheduleStop DepartFrom { get; init; }
        public int Depart { get; init; }
        public int MeetEnd { get; init; }
    }

    /// <summary>The next question to show once the current dialogue box closes.</summary>
    private Action? pendingQuestion;

    public override void Entry(IModHelper helper)
    {
        this.config = this.ReadConfig();
        if (this.config.Sanitize())
        {
            this.Monitor.Log("Config had invalid or out-of-range values; using the adjusted settings.", LogLevel.Info);
            helper.WriteConfig(this.config);
        }
        this.askKey = this.ParseAskKey(this.config.AskKey);
        if (!this.config.Enabled)
            this.Monitor.Log("Disabled in config.json; doing nothing until it is turned on.", LogLevel.Info);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Load();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.Reset();
        helper.Events.GameLoop.Saving += (_, _) => this.Save();
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;

        helper.ConsoleCommands.Add("meetup_list", "List planned meetups.", (_, _) => this.ListCommand());
        helper.ConsoleCommands.Add("meetup_ask", "Plan a meetup without the menu: meetup_ask <npc> <place id> <days ahead> <time> [weekly], for example meetup_ask Clint saloon 1 1500 weekly.", this.AskCommand);
        helper.ConsoleCommands.Add("meetup_cancel", "Cancel a planned meetup: meetup_cancel <npc>.", this.CancelCommand);
    }

    private ModConfig ReadConfig()
    {
        try
        {
            return this.Helper.ReadConfig<ModConfig>();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Couldn't read config.json ({ex.Message}); using default settings.", LogLevel.Warn);
            return new ModConfig();
        }
    }

    private KeybindList ParseAskKey(string value)
    {
        try
        {
            return KeybindList.Parse(value);
        }
        catch (FormatException ex)
        {
            this.Monitor.Log($"Couldn't use AskKey '{value}' ({ex.Message}); using N instead.", LogLevel.Warn);
            return KeybindList.Parse("N");
        }
    }

    private static int Today => SDate.Now().DaysSinceStart;

    private string T(string key, object? tokens = null) => this.Helper.Translation.Get(key, tokens).ToString();

    private MeetingPlace? Place(string id) => this.config.Places.FirstOrDefault(p => p.Id == id);

    private string PlaceName(Meetup m) => this.Place(m.PlaceId)?.Name ?? m.PlaceId;

    private string When(Meetup m)
    {
        int offset = m.Day - Today;
        string day = offset switch
        {
            0 => this.T("day.today"),
            1 => this.T("day.tomorrow"),
            _ => this.T("day.on", new { date = SDate.FromDaysSinceStart(m.Day).ToLocaleString(withYear: false) }),
        };
        return this.T("when", new { day, time = Game1.getTimeOfDayString(m.Time) });
    }

    private static string NpcName(string name) => Game1.getCharacterFromName(name)?.displayName ?? name;

    private static bool IsAway(NPC npc) =>
        npc.currentLocation == null || npc.IsInvisible || !string.IsNullOrEmpty(npc.islandScheduleName.Value);

    // Save data

    private void Load()
    {
        this.Reset();
        if (Context.IsMainPlayer)
        {
            List<Meetup>? loaded = this.Helper.Data.ReadSaveData<List<Meetup>>(SaveKey);
            this.meetups = MeetupRules.CleanLoaded(loaded, Today, this.config);
            this.BroadcastState();
        }
        else
            this.RequestState();
    }

    private void Reset()
    {
        this.meetups = new();
        this.warpBack.Clear();
        this.applied.Clear();
        this.announced.Clear();
        this.spots.Clear();
        this.pendingQuestion = null;
    }

    private void Save()
    {
        if (this.config.Enabled && Context.IsMainPlayer)
            this.Helper.Data.WriteSaveData(SaveKey, this.meetups);
    }

    // Day flow

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.warpBack.Clear();
        this.applied.Clear();
        this.announced.Clear();
        this.spots.Clear();
        if (!this.config.Enabled || !Context.IsMainPlayer)
            return;

        this.meetups.RemoveAll(m => m.Completed || m.Day < Today);
        foreach (Meetup m in this.meetups.Where(m => m.Day == Today).ToList())
        {
            if (this.Apply(m, isToday: false))
            {
                this.Notify(
                    "hud.reminder",
                    new Dictionary<string, string>
                    {
                        ["npc"] = NpcName(m.Npc),
                        ["place"] = this.PlaceName(m),
                        ["time"] = Game1.getTimeOfDayString(m.Time),
                    },
                    error: false);
            }
        }
        this.BroadcastState();
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!this.config.Enabled || !Context.IsMainPlayer)
            return;
        foreach (Meetup m in this.meetups.Where(m => m.Day == Today && !m.Completed).ToList())
            this.Miss(m);
    }

    private void OnTimeChanged(object? sender, TimeChangedEventArgs e)
    {
        if (!this.config.Enabled || !Context.IsMainPlayer)
            return;

        int now = e.NewTime;
        foreach (Meetup m in this.meetups.Where(m => m.Day == Today).ToList())
        {
            if (now >= MeetupRules.EndTime(m.Time, this.config.WaitMinutes))
            {
                if (m.Completed)
                    this.SendBack(m);
                else
                    this.Miss(m);
            }
            else if (now >= m.Time)
            {
                this.EnsureAtPlace(m);
                this.AnnounceWaiting(m);
            }
        }
    }

    /// <summary>Tell the player once that the villager has reached the spot, unless they are already there.</summary>
    private void AnnounceWaiting(Meetup m)
    {
        MeetingPlace? place = this.Place(m.PlaceId);
        if (m.Completed || place == null || Game1.currentLocation?.Name == place.Location || !this.announced.Add(m))
            return;
        this.Notify(
            "hud.waiting",
            new Dictionary<string, string> { ["npc"] = NpcName(m.Npc), ["place"] = this.PlaceName(m) },
            error: false);
    }

    /// <summary>Make sure the villager is at the spot once the meeting starts, in case their walk was blocked or delayed.</summary>
    private void EnsureAtPlace(Meetup m)
    {
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        MeetingPlace? place = this.Place(m.PlaceId);
        if (npc == null || place == null || this.IsAtPlace(npc, place))
            return;
        if (npc.controller != null && npc.currentLocation?.Name == place.Location)
            return;

        npc.controller = null;
        npc.temporaryController = null;
        npc.queuedSchedulePaths.RemoveAll(p => p.time <= m.Time);
        Point spot = this.SpotFor(m, place);
        Game1.warpCharacter(npc, place.Location, spot);
        npc.faceDirection(place.Facing);
        this.Monitor.Log($"Moved {m.Npc} to {place.Location} {spot.X},{spot.Y} for the meetup.", LogLevel.Trace);
    }

    /// <summary>The place's own tile, or one beside it when an overlapping meetup already has that.</summary>
    private Point SpotFor(Meetup m, MeetingPlace place)
    {
        if (this.spots.TryGetValue(m, out Point spot))
            return spot;
        HashSet<(int, int)> taken = this.spots
            .Where(s => this.meetups.Contains(s.Key) && s.Key.PlaceId == m.PlaceId && MeetupRules.Overlaps(s.Key.Time, m.Time, this.config.WaitMinutes))
            .Select(s => (s.Value.X, s.Value.Y))
            .ToHashSet();
        GameLocation? location = Game1.getLocationFromName(place.Location);
        (int x, int y) = MeetupRules.FreeSpot(place.X, place.Y, tile => !taken.Contains(tile)
            && (tile == (place.X, place.Y) || location?.isTilePassable(new Vector2(tile.X, tile.Y)) == true));
        return this.spots[m] = new Point(x, y);
    }

    private bool IsAtPlace(NPC npc, MeetingPlace place) =>
        npc.currentLocation?.Name == place.Location
        && Vector2.Distance(npc.Tile, new Vector2(place.X, place.Y)) <= 4f;

    private void Miss(Meetup m)
    {
        this.meetups.Remove(m);
        this.applied.Remove(m);
        this.SendBack(m);
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        if (npc != null && this.config.MissedPenalty > 0)
            Game1.player.changeFriendship(-this.config.MissedPenalty, npc);
        this.Notify(
            m.Weekly ? "hud.missed.weekly" : "hud.missed",
            new Dictionary<string, string>
            {
                ["npc"] = NpcName(m.Npc),
                ["place"] = this.PlaceName(m),
            },
            error: true);
        this.Monitor.Log($"Missed meetup with {m.Npc} at {m.PlaceId} {m.Time}.", LogLevel.Info);
        this.BroadcastState();
    }

    private static string CancelKey(CancelReason reason) => reason switch
    {
        CancelReason.PlaceMissing => "hud.cancelled.placemissing",
        CancelReason.NpcMissing => "hud.cancelled.npcmissing",
        CancelReason.FestivalDay => "hud.cancelled.festival",
        CancelReason.BadWeather => "hud.cancelled.weather",
        _ => "hud.cancelled",
    };

    /// <summary>Cancel a meetup that could not go ahead. A weekly meetup carries on next week after a bad day; <paramref name="renew"/> is false for a request that was refused on the spot.</summary>
    private void Cancel(Meetup m, CancelReason reason, bool renew = true)
    {
        this.meetups.Remove(m);
        this.applied.Remove(m);
        if (renew && m.Weekly && MeetupRules.SeriesSurvives(reason))
            this.meetups.Add(MeetupRules.NextWeekly(m, m.Streak));
        string key = CancelKey(reason);
        this.Notify(
            key,
            new Dictionary<string, string>
            {
                ["npc"] = NpcName(m.Npc),
                ["place"] = this.PlaceName(m),
            },
            error: true);
        this.Monitor.Log($"Cancelled meetup with {m.Npc}: {reason}.", LogLevel.Info);
        this.BroadcastState();
    }

    private void SendBack(Meetup m)
    {
        if (!this.warpBack.Remove(m, out ScheduleStop back))
            return;
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        if (npc == null)
            return;
        npc.controller = null;
        Game1.warpCharacter(npc, back.Location, new Point(back.X, back.Y));
    }

    // Schedule

    /// <summary>Fit the meetup into the villager's schedule for today. Returns false if it had to be cancelled.</summary>
    private bool Apply(Meetup m, bool isToday)
    {
        NPC? found = Game1.getCharacterFromName(m.Npc);
        MeetingPlace? place = this.Place(m.PlaceId);
        CancelReason reason = MeetupRules.CancelReasonFor(place != null, found != null, IsFestival(Today), found != null && IsAway(found), place != null && MeetupRules.BlockedByWeather(this.config, place, IsBadWeatherDay(Today)));
        if (reason != CancelReason.None)
        {
            this.Cancel(m, reason, renew: !isToday);
            return false;
        }

        NPC npc = found!;
        MeetingPlace meetingPlace = place!;
        Dictionary<int, SchedulePathDescription> schedule = npc.Schedule ?? new();
        List<ScheduleStop> stops = schedule.Select(kv => new ScheduleStop(kv.Key, kv.Value.targetLocationName, kv.Value.targetTile.X, kv.Value.targetTile.Y)).ToList();
        var start = new ScheduleStop(0, npc.currentLocation.Name, npc.TilePoint.X, npc.TilePoint.Y);
        Point tile = this.SpotFor(m, meetingPlace);
        var spot = new ScheduleStop(0, meetingPlace.Location, tile.X, tile.Y);
        int meetEnd = MeetupRules.EndTime(m.Time, this.config.WaitMinutes);
        int earliest = MeetupRules.EarliestDepart(isToday, Game1.timeOfDay);

        int depart = MeetupRules.DepartTime(m.Time, 60, earliest);
        SchedulePlan plan = MeetupRules.Plan(stops, start, depart, meetEnd);
        SchedulePathDescription? go = this.TryPath(npc, plan.DepartFrom, spot, meetingPlace.Facing, null, null);
        for (int i = 0; go != null && i < 3; i++)
        {
            int needed = MeetupRules.DepartTime(m.Time, MeetupRules.TravelMinutes(go.route.Count), earliest);
            if (needed >= depart)
                break;
            depart = needed;
            plan = MeetupRules.Plan(stops, start, depart, meetEnd);
            go = this.TryPath(npc, plan.DepartFrom, spot, meetingPlace.Facing, null, null);
        }

        if (go == null)
        {
            // No walking route (for example a modded map): move them at the meeting time and back afterwards.
            this.warpBack[m] = MeetupRules.PositionAt(stops, start, meetEnd);
            this.Monitor.Log($"{m.Npc} has no route to {meetingPlace.Location}; they will be moved there at {m.Time}.", LogLevel.Trace);
            return true;
        }

        SchedulePathDescription? original = plan.ReturnTo.Time > 0 && schedule.TryGetValue(plan.ReturnTo.Time, out SchedulePathDescription? o) ? o : null;
        SchedulePathDescription? back = this.TryPath(npc, spot, plan.ReturnTo, original?.facingDirection ?? 2, original?.endOfRouteBehavior, original?.endOfRouteMessage);

        var overlay = new ScheduleOverlay<SchedulePathDescription>();
        List<int> addedTimes = new() { depart };
        if (back != null)
            addedTimes.Add(meetEnd);
        overlay.Record(schedule, plan.RemoveTimes, addedTimes);
        List<SchedulePathDescription> queuedRemoved = npc.queuedSchedulePaths.Where(p => p.time >= depart && p.time <= meetEnd).ToList();

        foreach (int t in plan.RemoveTimes)
            schedule.Remove(t);
        npc.queuedSchedulePaths.RemoveAll(p => p.time >= depart && p.time <= meetEnd);
        go.time = depart;
        schedule[depart] = go;
        if (back != null)
        {
            back.time = meetEnd;
            schedule[meetEnd] = back;
        }
        else
            this.warpBack[m] = plan.ReturnTo;

        this.applied[m] = new AppliedSchedule
        {
            Overlay = overlay,
            QueuedRemoved = queuedRemoved,
            DepartFrom = plan.DepartFrom,
            Depart = depart,
            MeetEnd = meetEnd,
        };

        if (npc.Schedule == null)
            npc.TryLoadSchedule(ScheduleKey, schedule);
        npc.followSchedule = true;
        npc.ignoreScheduleToday = false;

        this.Monitor.Log($"{m.Npc} leaves {plan.DepartFrom.Location} at {depart} ({go.route.Count} tiles) to meet at {meetingPlace.Location} {tile.X},{tile.Y} at {m.Time}, then heads to {plan.ReturnTo.Location} at {meetEnd}.", LogLevel.Trace);
        return true;
    }

    private SchedulePathDescription? TryPath(NPC npc, ScheduleStop from, ScheduleStop to, int facing, string? behavior, string? message)
    {
        try
        {
            SchedulePathDescription path = npc.pathfindToNextScheduleLocation(ScheduleKey, from.Location, from.X, from.Y, to.Location, to.X, to.Y, facing, behavior, message);
            bool samePlace = from.Location == to.Location && from.X == to.X && from.Y == to.Y;
            return path.route is { Count: > 0 } || samePlace ? path : null;
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"No route for {npc.Name} from {from.Location} to {to.Location}: {ex.Message}", LogLevel.Trace);
            return null;
        }
    }

    // Talking at the meetup

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!this.config.Enabled || !Context.IsPlayerFree)
            return;

        if (e.Button.IsActionButton() && this.TryMeet(e))
            return;

        if (this.askKey.JustPressed())
        {
            NPC? npc = this.NearbyVillager();
            this.Helper.Input.SuppressActiveKeybinds(this.askKey);
            if (npc == null)
            {
                this.ShowPlans();
                return;
            }
            if (!Context.IsMainPlayer)
            {
                this.ShowHud("hud.host-only", new Dictionary<string, string>(), error: true);
                return;
            }
            this.AskWhere(npc);
        }
    }

    private NPC? NearbyVillager()
    {
        Vector2 tile = Game1.player.Tile;
        return Game1.currentLocation.characters
            .Where(n => n.IsVillager && n.CanSocialize)
            .Where(n => Vector2.Distance(n.Tile, tile) <= 2f)
            .OrderBy(n => Vector2.Distance(n.Tile, tile))
            .FirstOrDefault();
    }

    private bool TryMeet(ButtonPressedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return false;
        Vector2 grab = e.Cursor.GrabTile;
        // A click on a villager means that one, even when a waiting neighbour is also in reach.
        NPC? pointed = e.Button is SButton.MouseLeft or SButton.MouseRight
            ? Game1.currentLocation.characters
                .Where(n => n.IsVillager && (Vector2.Distance(n.Tile, grab) <= 1f || n.GetBoundingBox().Contains((int)e.Cursor.AbsolutePixels.X, (int)e.Cursor.AbsolutePixels.Y)))
                .MinBy(n => Vector2.Distance(n.Position + new Vector2(32f, 0f), e.Cursor.AbsolutePixels))
            : null;
        Vector2 front = Game1.player.GetGrabTile();
        foreach (Meetup m in this.meetups
            .Where(m => MeetupRules.InMeetingWindow(m, Today, Game1.timeOfDay, this.config.WaitMinutes))
            .OrderBy(m => Game1.getCharacterFromName(m.Npc) is { } n ? Vector2.Distance(n.Tile, front) : float.MaxValue)
            .ToList())
        {
            NPC? npc = Game1.getCharacterFromName(m.Npc);
            MeetingPlace? place = this.Place(m.PlaceId);
            if (npc == null || place == null || npc.currentLocation != Game1.currentLocation || !this.IsAtPlace(npc, place) || (pointed != null && pointed != npc))
                continue;
            bool near = Vector2.Distance(npc.Tile, Game1.player.Tile) <= 2f;
            if (!near || !(pointed == npc || Vector2.Distance(npc.Tile, front) <= 1f))
                continue;

            this.Helper.Input.Suppress(e.Button);
            this.Meet(m, npc);
            return true;
        }
        return false;
    }

    private void Meet(Meetup m, NPC npc)
    {
        m.Completed = true;
        this.applied.Remove(m);
        npc.facePlayer(Game1.player);
        int bonus = m.Weekly ? MeetupRules.StreakReward(this.config, m.Streak) : 0;
        if (this.config.FriendshipReward + bonus > 0)
            Game1.player.changeFriendship(this.config.FriendshipReward + bonus, npc);
        if (Game1.player.friendshipData.TryGetValue(npc.Name, out Friendship? friendship))
            friendship.TalkedToToday = true;

        bool late = Game1.timeOfDay > MeetupRules.AddMinutes(m.Time, 30);
        string line = this.T(late ? "meet.late" : "meet.ontime", new { place = this.PlaceName(m), player = Game1.player.Name });
        Game1.DrawDialogue(new Dialogue(npc, null, line));
        this.Monitor.Log($"Met {m.Npc} at {m.PlaceId} at {Game1.timeOfDay} (planned {m.Time}, streak {m.Streak}, bonus {bonus}).", LogLevel.Info);
        if (m.Weekly)
            this.PlanNextWeek(m, bonus);
        this.BroadcastState();
    }

    /// <summary>Plan next week's meetup of a weekly series and tell the player about the streak.</summary>
    private void PlanNextWeek(Meetup kept, int bonus)
    {
        Meetup next = MeetupRules.NextWeekly(kept, kept.Streak + 1);
        this.meetups.Add(next);
        var tokens = new Dictionary<string, string>
        {
            ["npc"] = NpcName(kept.Npc),
            ["place"] = this.PlaceName(kept),
            ["when"] = this.When(next),
            ["weeks"] = next.Streak.ToString(),
            ["bonus"] = bonus.ToString(),
        };
        this.Notify(bonus > 0 ? "hud.streak" : "hud.nextweek", tokens, error: false);
    }

    // Asking

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!this.config.Enabled)
        {
            this.pendingQuestion = null;
            return;
        }
        if (this.pendingQuestion != null && Game1.activeClickableMenu == null && Context.IsWorldReady)
        {
            Action next = this.pendingQuestion;
            this.pendingQuestion = null;
            next();
        }
    }

    /// <summary>List the planned meetups and offer to cancel one.</summary>
    private void ShowPlans()
    {
        List<Meetup> plans = MeetupRules.Upcoming(this.meetups, Today);
        if (plans.Count == 0)
        {
            this.ShowHud(Context.IsMainPlayer ? "hud.noplans" : "hud.noplans.farmhand", new Dictionary<string, string> { ["key"] = this.config.AskKey }, error: false);
            return;
        }
        List<Response> choices = plans
            .Select(m => new Response(m.Npc, this.T(PlanItemKey(m), new { npc = NpcName(m.Npc), place = this.PlaceName(m), when = this.When(m), streak = m.Streak })))
            .Append(new Response("cancel", this.T("menu.cancel")))
            .ToList();
        Game1.currentLocation.createQuestionDialogue(this.T(Context.IsMainPlayer ? "menu.plans" : "menu.plans.farmhand"), choices.ToArray(), (_, answer) =>
        {
            Meetup? picked = plans.FirstOrDefault(m => m.Npc == answer);
            if (picked == null)
                return;
            if (!Context.IsMainPlayer)
                this.ShowHud("hud.host-only", new Dictionary<string, string>(), error: true);
            else
                this.pendingQuestion = () => this.ConfirmCancel(picked);
        });
    }

    private static string PlanItemKey(Meetup m) =>
        !m.Weekly ? "menu.plans.item" : m.Streak > 0 ? "menu.plans.item.streak" : "menu.plans.item.weekly";

    private void ConfirmCancel(Meetup m)
    {
        Response[] choices =
        {
            new("yes", this.T("menu.cancelyes")),
            new("no", this.T("menu.cancelno")),
        };
        Game1.currentLocation.createQuestionDialogue(this.T(m.Weekly ? "menu.cancelconfirm.weekly" : "menu.cancelconfirm", new { npc = NpcName(m.Npc), place = this.PlaceName(m), when = this.When(m) }), choices, (_, answer) =>
        {
            if (answer != "yes" || !this.meetups.Contains(m))
                return;
            this.CancelPlanned(m);
            this.ShowHud("hud.cancelledbyyou", new Dictionary<string, string> { ["npc"] = NpcName(m.Npc) }, error: false);
            this.Monitor.Log($"Cancelled the meetup with {m.Npc} from the planned meetups menu.", LogLevel.Info);
        });
    }

    private void AskWhere(NPC npc)
    {
        AskResult willing = MeetupRules.Willingness(this.config, npc.Name, Hearts(npc), this.meetups, Today);
        if (willing != AskResult.Accepted)
        {
            this.Reply(npc, ReplyKey(willing), new { player = Game1.player.Name, hearts = this.config.MinHearts });
            return;
        }

        List<Response> choices = this.config.Places
            .Select(p => new Response(p.Id, p.Name))
            .Append(new Response("cancel", this.T("menu.cancel")))
            .ToList();
        Game1.currentLocation.createQuestionDialogue(this.T("menu.where", new { npc = npc.displayName }), choices.ToArray(), (_, answer) =>
        {
            MeetingPlace? place = this.Place(answer);
            if (place != null)
                this.pendingQuestion = () => this.AskDay(npc, place);
        });
    }

    private void AskDay(NPC npc, MeetingPlace place)
    {
        var choices = new List<Response>();
        foreach (int offset in MeetupRules.AvailableDays(this.config, place, Today, Game1.timeOfDay, IsFestival, IsBadWeatherDay))
        {
            SDate date = SDate.Now().AddDays(offset);
            string label = offset switch
            {
                0 => this.T("day.today"),
                1 => this.T("day.tomorrow"),
                _ => this.T("day.on", new { date = date.ToLocaleString(withYear: false) }),
            };
            choices.Add(new Response(offset.ToString(), label));
        }
        choices.Add(new Response("cancel", this.T("menu.cancel")));
        Game1.currentLocation.createQuestionDialogue(this.T("menu.day", new { place = place.Name }), choices.ToArray(), (_, answer) =>
        {
            if (int.TryParse(answer, out int offset))
                this.pendingQuestion = () => this.AskTime(npc, place, offset);
        });
    }

    private void AskTime(NPC npc, MeetingPlace place, int offset)
    {
        List<Response> choices = MeetupRules.AvailableTimes(this.config, place, offset, Game1.timeOfDay)
            .Select(t => new Response(t.ToString(), Game1.getTimeOfDayString(t)))
            .Append(new Response("cancel", this.T("menu.cancel")))
            .ToList();
        Game1.currentLocation.createQuestionDialogue(this.T("menu.time"), choices.ToArray(), (_, answer) =>
        {
            if (int.TryParse(answer, out int time))
                this.pendingQuestion = () => this.AskRepeat(npc, place, offset, time);
        });
    }

    private void AskRepeat(NPC npc, MeetingPlace place, int offset, int time)
    {
        Response[] choices =
        {
            new("once", this.T("menu.repeat.once")),
            new("weekly", this.T("menu.repeat.weekly")),
            new("cancel", this.T("menu.cancel")),
        };
        Game1.currentLocation.createQuestionDialogue(this.T("menu.repeat", new { npc = npc.displayName, place = place.Name }), choices, (_, answer) =>
        {
            if (answer is "once" or "weekly")
                this.pendingQuestion = () => this.Request(npc, place.Id, offset, time, showDialogue: true, weekly: answer == "weekly");
        });
    }

    /// <summary>Ask the villager, record the meetup if they agree, and return the outcome.</summary>
    private AskResult Request(NPC npc, string placeId, int offset, int time, bool showDialogue, bool weekly = false)
    {
        int day = Today + offset;
        bool available = offset != 0 || !IsAway(npc);
        AskResult result = MeetupRules.Evaluate(this.config, npc.Name, Hearts(npc), this.meetups, placeId, Today, day, time, Game1.timeOfDay, IsFestival, available, IsBadWeatherDay(day));

        var meetup = new Meetup { Npc = npc.Name, PlaceId = placeId, Day = day, Time = time, Weekly = weekly };
        if (result == AskResult.Accepted)
        {
            this.meetups.Add(meetup);
            if (offset == 0 && !this.Apply(meetup, isToday: true))
                result = AskResult.Unavailable;
            else
            {
                this.Monitor.Log($"{npc.Name} agreed to meet at {placeId} on day {day} at {time}.", LogLevel.Info);
                this.BroadcastState();
            }
        }

        if (showDialogue)
        {
            string key = result == AskResult.Accepted && weekly ? "reply.accepted.weekly" : ReplyKey(result);
            this.Reply(npc, key, new { place = this.Place(placeId)?.Name ?? placeId, when = this.When(meetup), player = Game1.player.Name, hearts = this.config.MinHearts });
        }
        return result;
    }

    private static int Hearts(NPC npc) =>
        Game1.player.friendshipData.TryGetValue(npc.Name, out Friendship? f) ? f.Points / NPC.friendshipPointsPerHeartLevel : 0;

    private static string ReplyKey(AskResult result) => "reply." + result.ToString().ToLowerInvariant();

    private void Reply(NPC npc, string key, object tokens)
    {
        npc.facePlayer(Game1.player);
        Game1.DrawDialogue(new Dialogue(npc, null, this.T(key, tokens)));
    }

    /// <summary>Whether rain, a storm or snow is due on a day. Only today and tomorrow are known.</summary>
    private static bool IsBadWeatherDay(int day)
    {
        if (day == Today)
            return Game1.isRaining || Game1.isSnowing || Game1.isLightning || Game1.isGreenRain;
        if (day == Today + 1)
            return Game1.weatherForTomorrow is "Rain" or "Storm" or "Snow" or "GreenRain";
        return false;
    }

    private static bool IsFestival(int day)
    {
        SDate date = SDate.FromDaysSinceStart(day);
        return Utility.isFestivalDay(date.Day, date.Season);
    }

    // Console commands

    private void ListCommand()
    {
        if (!this.config.Enabled)
        {
            this.Monitor.Log("NPC Meetup is disabled in config.json.", LogLevel.Info);
            return;
        }
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Info);
            return;
        }
        if (this.meetups.Count == 0)
            this.Monitor.Log("No meetups planned.", LogLevel.Info);
        foreach (Meetup m in this.meetups.OrderBy(m => m.Day).ThenBy(m => m.Time))
            this.Monitor.Log($"{m.Npc} at {this.PlaceName(m)} ({m.PlaceId}), day {m.Day} at {m.Time}{(m.Weekly ? $", weekly, streak {m.Streak}" : "")}{(m.Completed ? ", met" : "")}", LogLevel.Info);
    }

    private void AskCommand(string name, string[] args)
    {
        if (!this.config.Enabled)
        {
            this.Monitor.Log("NPC Meetup is disabled in config.json.", LogLevel.Info);
            return;
        }
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Info);
            return;
        }
        if (!Context.IsMainPlayer)
        {
            this.Monitor.Log("Only the host can plan meetups.", LogLevel.Info);
            return;
        }
        bool weekly = args.Length == 5 && string.Equals(args[4], "weekly", StringComparison.OrdinalIgnoreCase);
        if (args.Length is < 4 or > 5 || (args.Length == 5 && !weekly) || !int.TryParse(args[2], out int offset) || !int.TryParse(args[3], out int time))
        {
            this.Monitor.Log("Usage: meetup_ask <npc> <place id> <days ahead> <time> [weekly]. Place ids: " + string.Join(", ", this.config.Places.Select(p => p.Id)), LogLevel.Info);
            return;
        }
        NPC? npc = Game1.getCharacterFromName(args[0]);
        if (npc == null)
        {
            this.Monitor.Log($"No villager named {args[0]}.", LogLevel.Info);
            return;
        }
        AskResult result = this.Request(npc, args[1], offset, time, showDialogue: false, weekly: weekly);
        this.Monitor.Log($"{npc.Name}: {result}", LogLevel.Info);
    }

    private void CancelCommand(string name, string[] args)
    {
        if (!this.config.Enabled)
        {
            this.Monitor.Log("NPC Meetup is disabled in config.json.", LogLevel.Info);
            return;
        }
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Info);
            return;
        }
        if (!Context.IsMainPlayer)
        {
            this.Monitor.Log("Only the host can cancel meetups.", LogLevel.Info);
            return;
        }
        Meetup? m = args.Length == 1 ? MeetupRules.Upcoming(this.meetups, Today).FirstOrDefault(x => string.Equals(x.Npc, args[0], StringComparison.OrdinalIgnoreCase)) : null;
        if (m == null)
        {
            this.Monitor.Log("Usage: meetup_cancel <npc> (see meetup_list).", LogLevel.Info);
            return;
        }
        bool restored = this.CancelPlanned(m);
        this.Monitor.Log(
            restored
                ? $"Cancelled the meetup with {m.Npc}. Their schedule returns to normal."
                : $"Cancelled the meetup with {m.Npc}. Their schedule returns to normal tomorrow.",
            LogLevel.Info);
    }

    /// <summary>Drop a planned meetup on the player's say-so and put the villager's day back if it had been changed. Returns whether today's schedule was restored.</summary>
    private bool CancelPlanned(Meetup m)
    {
        this.meetups.Remove(m);
        this.warpBack.Remove(m);
        this.announced.Remove(m);
        bool restored = this.RestoreSchedule(m);
        this.BroadcastState();
        return restored;
    }

    /// <summary>Undo today's schedule change for a cancelled meetup, moving the villager back to their normal day if they had set off.</summary>
    private bool RestoreSchedule(Meetup m)
    {
        if (!this.applied.Remove(m, out AppliedSchedule? patch))
            return false;
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        if (npc?.Schedule == null)
            return false;
        if (!patch.Overlay.Restore(npc.Schedule))
            return false;

        npc.queuedSchedulePaths.RemoveAll(p => p.time >= patch.Depart && p.time <= patch.MeetEnd);
        npc.queuedSchedulePaths.AddRange(patch.QueuedRemoved);
        npc.queuedSchedulePaths.Sort((a, b) => a.time.CompareTo(b.time));

        if (Game1.timeOfDay >= patch.Depart && Game1.timeOfDay < patch.MeetEnd)
        {
            List<ScheduleStop> stops = npc.Schedule
                .Select(kv => new ScheduleStop(kv.Key, kv.Value.targetLocationName, kv.Value.targetTile.X, kv.Value.targetTile.Y))
                .ToList();
            ScheduleStop normalAt = MeetupRules.PositionAt(stops, patch.DepartFrom, Game1.timeOfDay);
            npc.controller = null;
            npc.temporaryController = null;
            Game1.warpCharacter(npc, normalAt.Location, new Point(normalAt.X, normalAt.Y));
        }
        return true;
    }

    // Multiplayer

    private void BroadcastState()
    {
        if (!Context.IsMainPlayer || !Context.IsMultiplayer || !this.config.Enabled)
            return;
        List<Meetup> snapshot = MeetupRules.Upcoming(this.meetups, Today);
        this.Helper.Multiplayer.SendMessage(snapshot, StateMessage, new[] { this.ModManifest.UniqueID }, null);
    }

    private void RequestState()
    {
        if (Context.IsMainPlayer || !Context.IsMultiplayer || !this.config.Enabled || !Context.IsWorldReady)
            return;
        this.Helper.Multiplayer.SendMessage(true, RequestMessage, new[] { this.ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    private void SendStateTo(long playerId)
    {
        List<Meetup> snapshot = MeetupRules.Upcoming(this.meetups, Today);
        this.Helper.Multiplayer.SendMessage(snapshot, StateMessage, new[] { this.ModManifest.UniqueID }, new[] { playerId });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady || e.FromModID != this.ModManifest.UniqueID)
            return;
        switch (e.Type)
        {
            case StateMessage:
                if (Context.IsMainPlayer)
                    return;
                List<Meetup>? state = e.ReadAs<List<Meetup>>();
                this.meetups = (state ?? new()).Where(m => m != null && m.Day >= Today).ToList();
                break;
            case RequestMessage:
                if (!Context.IsMainPlayer || !this.config.Enabled)
                    return;
                this.SendStateTo(e.FromPlayerID);
                break;
            case NoticeMessage:
                if (Context.IsMainPlayer)
                    return;
                MeetupNotice? notice = e.ReadAs<MeetupNotice>();
                if (notice != null)
                    this.ShowHud(notice.Key, notice.Tokens, notice.Error);
                break;
        }
    }

    private void ShowHud(string key, Dictionary<string, string> tokens, bool error)
    {
        Game1.addHUDMessage(new HUDMessage(this.T(key, tokens), error ? HUDMessage.error_type : HUDMessage.newQuest_type));
    }

    private void Notify(string key, Dictionary<string, string> tokens, bool error)
    {
        this.ShowHud(key, tokens, error);
        if (Context.IsMainPlayer && Context.IsMultiplayer)
        {
            this.Helper.Multiplayer.SendMessage(
                new MeetupNotice { Key = key, Tokens = tokens, Error = error },
                NoticeMessage,
                new[] { this.ModManifest.UniqueID },
                null);
        }
    }
}
