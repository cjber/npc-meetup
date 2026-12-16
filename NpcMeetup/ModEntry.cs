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

public sealed class ModEntry : Mod
{
    private const string SaveKey = "meetups";
    private const string ScheduleKey = "cjber.NpcMeetup";

    private ModConfig config = new();
    private KeybindList askKey = KeybindList.Parse("N");
    private List<Meetup> meetups = new();

    /// <summary>Meetups whose villager has no walking route: they are moved at the meeting time and moved back after.</summary>
    private readonly Dictionary<Meetup, ScheduleStop> warpBack = new();

    /// <summary>The next question to show once the current dialogue box closes.</summary>
    private Action? pendingQuestion;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        if (!this.config.Enabled)
        {
            this.Monitor.Log("Disabled in config.json; doing nothing.", LogLevel.Info);
            return;
        }
        this.askKey = KeybindList.Parse(this.config.AskKey);

        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Load();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.Reset();
        helper.Events.GameLoop.Saving += (_, _) => this.Save();
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;

        helper.ConsoleCommands.Add("meetup_list", "List planned meetups.", (_, _) => this.ListCommand());
        helper.ConsoleCommands.Add("meetup_ask", "Plan a meetup without the menu: meetup_ask <npc> <place id> <days ahead> <time>, for example meetup_ask Clint saloon 1 1500.", this.AskCommand);
        helper.ConsoleCommands.Add("meetup_cancel", "Cancel a planned meetup: meetup_cancel <npc>.", this.CancelCommand);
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

    // Save data

    private void Load()
    {
        this.Reset();
        if (Context.IsMainPlayer)
            this.meetups = this.Helper.Data.ReadSaveData<List<Meetup>>(SaveKey) ?? new();
    }

    private void Reset()
    {
        this.meetups = new();
        this.warpBack.Clear();
        this.pendingQuestion = null;
    }

    private void Save()
    {
        if (Context.IsMainPlayer)
            this.Helper.Data.WriteSaveData(SaveKey, this.meetups);
    }

    // Day flow

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.warpBack.Clear();
        if (!Context.IsMainPlayer)
            return;

        this.meetups.RemoveAll(m => m.Completed || m.Day < Today);
        foreach (Meetup m in this.meetups.Where(m => m.Day == Today).ToList())
        {
            if (this.Apply(m, isToday: false))
                Game1.addHUDMessage(new HUDMessage(this.T("hud.reminder", new { npc = NpcName(m.Npc), place = this.PlaceName(m), time = Game1.getTimeOfDayString(m.Time) }), HUDMessage.newQuest_type));
        }
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;
        foreach (Meetup m in this.meetups.Where(m => m.Day == Today && !m.Completed).ToList())
            this.Miss(m);
    }

    private void OnTimeChanged(object? sender, TimeChangedEventArgs e)
    {
        if (!Context.IsMainPlayer)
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
                this.EnsureAtPlace(m);
        }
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
        Game1.warpCharacter(npc, place.Location, new Point(place.X, place.Y));
        npc.faceDirection(place.Facing);
        this.Monitor.Log($"Moved {m.Npc} to {place.Location} {place.X},{place.Y} for the meetup.", LogLevel.Trace);
    }

    private bool IsAtPlace(NPC npc, MeetingPlace place) =>
        npc.currentLocation?.Name == place.Location
        && Vector2.Distance(npc.Tile, new Vector2(place.X, place.Y)) <= 4f;

    private void Miss(Meetup m)
    {
        this.meetups.Remove(m);
        this.SendBack(m);
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        if (npc != null && this.config.MissedPenalty > 0)
            Game1.player.changeFriendship(-this.config.MissedPenalty, npc);
        Game1.addHUDMessage(new HUDMessage(this.T("hud.missed", new { npc = NpcName(m.Npc), place = this.PlaceName(m) }), HUDMessage.error_type));
        this.Monitor.Log($"Missed meetup with {m.Npc} at {m.PlaceId} {m.Time}.", LogLevel.Info);
    }

    private void Cancel(Meetup m, string reasonKey)
    {
        this.meetups.Remove(m);
        Game1.addHUDMessage(new HUDMessage(this.T(reasonKey, new { npc = NpcName(m.Npc), place = this.PlaceName(m) }), HUDMessage.error_type));
        this.Monitor.Log($"Cancelled meetup with {m.Npc}: {reasonKey}.", LogLevel.Info);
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
        NPC? npc = Game1.getCharacterFromName(m.Npc);
        MeetingPlace? place = this.Place(m.PlaceId);
        if (place == null)
        {
            this.Cancel(m, "hud.cancelled");
            return false;
        }
        if (npc?.currentLocation == null || npc.IsInvisible || !string.IsNullOrEmpty(npc.islandScheduleName.Value) || Utility.isFestivalDay())
        {
            this.Cancel(m, "hud.cancelled");
            return false;
        }

        Dictionary<int, SchedulePathDescription> schedule = npc.Schedule ?? new();
        List<ScheduleStop> stops = schedule.Select(kv => new ScheduleStop(kv.Key, kv.Value.targetLocationName, kv.Value.targetTile.X, kv.Value.targetTile.Y)).ToList();
        var start = new ScheduleStop(0, npc.currentLocation.Name, npc.TilePoint.X, npc.TilePoint.Y);
        var spot = new ScheduleStop(0, place.Location, place.X, place.Y);
        int meetEnd = MeetupRules.EndTime(m.Time, this.config.WaitMinutes);
        int earliest = MeetupRules.EarliestDepart(isToday, Game1.timeOfDay);

        int depart = MeetupRules.DepartTime(m.Time, 60, earliest);
        SchedulePlan plan = MeetupRules.Plan(stops, start, depart, meetEnd);
        SchedulePathDescription? go = this.TryPath(npc, plan.DepartFrom, spot, place.Facing, null, null);
        for (int i = 0; go != null && i < 3; i++)
        {
            int needed = MeetupRules.DepartTime(m.Time, MeetupRules.TravelMinutes(go.route.Count), earliest);
            if (needed >= depart)
                break;
            depart = needed;
            plan = MeetupRules.Plan(stops, start, depart, meetEnd);
            go = this.TryPath(npc, plan.DepartFrom, spot, place.Facing, null, null);
        }

        if (go == null)
        {
            // No walking route (for example a modded map): move them at the meeting time and back afterwards.
            this.warpBack[m] = MeetupRules.PositionAt(stops, start, meetEnd);
            this.Monitor.Log($"{m.Npc} has no route to {place.Location}; they will be moved there at {m.Time}.", LogLevel.Trace);
            return true;
        }

        SchedulePathDescription? original = plan.ReturnTo.Time > 0 && schedule.TryGetValue(plan.ReturnTo.Time, out SchedulePathDescription? o) ? o : null;
        SchedulePathDescription? back = this.TryPath(npc, spot, plan.ReturnTo, original?.facingDirection ?? 2, original?.endOfRouteBehavior, original?.endOfRouteMessage);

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

        if (npc.Schedule == null)
            npc.TryLoadSchedule(ScheduleKey, schedule);
        npc.followSchedule = true;
        npc.ignoreScheduleToday = false;

        this.Monitor.Log($"{m.Npc} leaves {plan.DepartFrom.Location} at {depart} ({go.route.Count} tiles) to meet at {place.Location} {place.X},{place.Y} at {m.Time}, then heads to {plan.ReturnTo.Location} at {meetEnd}.", LogLevel.Trace);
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
        if (!Context.IsPlayerFree)
            return;

        if (e.Button.IsActionButton() && this.TryMeet(e))
            return;

        if (this.askKey.JustPressed())
        {
            NPC? npc = this.NearbyVillager();
            if (npc == null)
                return;
            this.Helper.Input.SuppressActiveKeybinds(this.askKey);
            if (!Context.IsMainPlayer)
            {
                Game1.addHUDMessage(new HUDMessage(this.T("hud.host-only"), HUDMessage.error_type));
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
        foreach (Meetup m in this.meetups.Where(m => MeetupRules.InMeetingWindow(m, Today, Game1.timeOfDay, this.config.WaitMinutes)).ToList())
        {
            NPC? npc = Game1.getCharacterFromName(m.Npc);
            MeetingPlace? place = this.Place(m.PlaceId);
            if (npc == null || place == null || npc.currentLocation != Game1.currentLocation || !this.IsAtPlace(npc, place))
                continue;
            bool clicked = Vector2.Distance(npc.Tile, grab) <= 1f || npc.GetBoundingBox().Contains((int)e.Cursor.AbsolutePixels.X, (int)e.Cursor.AbsolutePixels.Y);
            bool near = Vector2.Distance(npc.Tile, Game1.player.Tile) <= 2f;
            if (!near || !(clicked || Vector2.Distance(npc.Tile, Game1.player.GetGrabTile()) <= 1f))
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
        npc.facePlayer(Game1.player);
        if (this.config.FriendshipReward > 0)
            Game1.player.changeFriendship(this.config.FriendshipReward, npc);
        if (Game1.player.friendshipData.TryGetValue(npc.Name, out Friendship? friendship))
            friendship.TalkedToToday = true;

        bool late = Game1.timeOfDay > MeetupRules.AddMinutes(m.Time, 30);
        string line = this.T(late ? "meet.late" : "meet.ontime", new { place = this.PlaceName(m), player = Game1.player.Name });
        Game1.DrawDialogue(new Dialogue(npc, null, line));
        this.Monitor.Log($"Met {m.Npc} at {m.PlaceId} at {Game1.timeOfDay} (planned {m.Time}).", LogLevel.Info);
    }

    // Asking

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.pendingQuestion != null && Game1.activeClickableMenu == null && Context.IsWorldReady)
        {
            Action next = this.pendingQuestion;
            this.pendingQuestion = null;
            next();
        }
    }

    private void AskWhere(NPC npc)
    {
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
        for (int offset = 0; offset <= this.config.MaxDaysAhead; offset++)
        {
            if (MeetupRules.AvailableTimes(this.config, place, offset, Game1.timeOfDay).Count == 0)
                continue;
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
                this.pendingQuestion = () => this.Request(npc, place.Id, offset, time, showDialogue: true);
        });
    }

    /// <summary>Ask the villager, record the meetup if they agree, and return the outcome.</summary>
    private AskResult Request(NPC npc, string placeId, int offset, int time, bool showDialogue)
    {
        int hearts = Game1.player.friendshipData.TryGetValue(npc.Name, out Friendship? f) ? f.Points / NPC.friendshipPointsPerHeartLevel : 0;
        int day = Today + offset;
        AskResult result = MeetupRules.Evaluate(this.config, npc.Name, hearts, this.meetups, placeId, Today, day, time, Game1.timeOfDay, IsFestival);

        var meetup = new Meetup { Npc = npc.Name, PlaceId = placeId, Day = day, Time = time };
        if (result == AskResult.Accepted)
        {
            this.meetups.Add(meetup);
            if (offset == 0)
                this.Apply(meetup, isToday: true);
            this.Monitor.Log($"{npc.Name} agreed to meet at {placeId} on day {day} at {time}.", LogLevel.Info);
        }

        if (showDialogue)
        {
            string key = result == AskResult.Accepted ? "reply.accepted" : "reply." + result.ToString().ToLowerInvariant();
            npc.facePlayer(Game1.player);
            Game1.DrawDialogue(new Dialogue(npc, null, this.T(key, new { place = this.Place(placeId)?.Name ?? placeId, when = this.When(meetup), player = Game1.player.Name, hearts = this.config.MinHearts })));
        }
        return result;
    }

    private static bool IsFestival(int day)
    {
        SDate date = SDate.FromDaysSinceStart(day);
        return Utility.isFestivalDay(date.Day, date.Season);
    }

    // Console commands

    private void ListCommand()
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Info);
            return;
        }
        if (this.meetups.Count == 0)
            this.Monitor.Log("No meetups planned.", LogLevel.Info);
        foreach (Meetup m in this.meetups.OrderBy(m => m.Day).ThenBy(m => m.Time))
            this.Monitor.Log($"{m.Npc} at {this.PlaceName(m)} ({m.PlaceId}), day {m.Day} at {m.Time}{(m.Completed ? ", met" : "")}", LogLevel.Info);
    }

    private void AskCommand(string name, string[] args)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
        {
            this.Monitor.Log("Load a save as the host first.", LogLevel.Info);
            return;
        }
        if (args.Length != 4 || !int.TryParse(args[2], out int offset) || !int.TryParse(args[3], out int time))
        {
            this.Monitor.Log("Usage: meetup_ask <npc> <place id> <days ahead> <time>. Place ids: " + string.Join(", ", this.config.Places.Select(p => p.Id)), LogLevel.Info);
            return;
        }
        NPC? npc = Game1.getCharacterFromName(args[0]);
        if (npc == null)
        {
            this.Monitor.Log($"No villager named {args[0]}.", LogLevel.Info);
            return;
        }
        AskResult result = this.Request(npc, args[1], offset, time, showDialogue: false);
        this.Monitor.Log($"{npc.Name}: {result}", LogLevel.Info);
    }

    private void CancelCommand(string name, string[] args)
    {
        Meetup? m = args.Length == 1 ? this.meetups.FirstOrDefault(x => string.Equals(x.Npc, args[0], StringComparison.OrdinalIgnoreCase)) : null;
        if (m == null)
        {
            this.Monitor.Log("Usage: meetup_cancel <npc> (see meetup_list).", LogLevel.Info);
            return;
        }
        this.meetups.Remove(m);
        this.warpBack.Remove(m);
        this.Monitor.Log($"Cancelled the meetup with {m.Npc}. Their schedule returns to normal tomorrow.", LogLevel.Info);
    }
}
