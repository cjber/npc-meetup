using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace NpcMeetup.Capture;

/// <summary>Test-only SMAPI mod that starts a fresh new game, drives the meetup scenes and saves real frames on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private readonly string? outputDir = Environment.GetEnvironmentVariable("NM_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool worldRequested;
    private bool worldReady;
    private int step;
    private DateTime stepAt;
    private object? modEntry;
    private int? aimY;

    private int viewShift;
    private int viewShiftX;
    private bool clampToMap;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
        helper.Events.Display.Rendering += (_, _) => this.PrepareFrame();
        helper.Events.Display.Rendered += (_, _) =>
        {
            Game1.viewport.Y -= this.viewShift;
            Game1.viewport.X -= this.viewShiftX;
            this.viewShift = 0;
            this.viewShiftX = 0;
        };
    }

    /// <summary>Hides the pointer, the quest ping and any hover, and slides the camera so the player stands at the aimed screen height, above the dialogue or menu that covers the lower screen.</summary>
    private void PrepareFrame()
    {
        Game1.mouseCursorTransparency = 0f;
        Game1.setMousePositionRaw(400, 2);
        if (Game1.dayTimeMoneyBox is not null)
            Game1.dayTimeMoneyBox.questPingTimer = 0;
        if (this.aimY is int aim && Game1.player is not null)
        {
            this.viewShift = (int)(Game1.player.Position.Y - Game1.viewport.Y - aim / Game1.options.baseZoomLevel);
            Game1.viewport.Y += this.viewShift;
        }
        if (this.clampToMap && Game1.currentLocation?.map is { } map)
        {
            // The game leaves the camera past the edge of a small room; keep the frame inside the map so no black shows.
            // The farmhouse's right wall ends at 730 px, short of the 768 px map; the strip beyond it is black.
            int x = Math.Clamp(Game1.viewport.X, 0, Math.Max(0, Math.Min(map.DisplayWidth, 730) - Game1.viewport.Width));
            int y = Math.Clamp(Game1.viewport.Y, 0, Math.Max(0, map.DisplayHeight - Game1.viewport.Height));
            this.viewShiftX = x - Game1.viewport.X;
            this.viewShift += y - Game1.viewport.Y;
            Game1.viewport.X = x;
            Game1.viewport.Y = y;
        }
    }

    private void OnWorldReady()
    {
        // On a busy machine the capture script's window resize can land before the game is ready, which keeps a 1280px back buffer.
        Game1.options.setWindowedOption("Windowed");
        Game1.game1.SetWindowSize(1600, 900);
        Game1.game1.Window.Position = Point.Zero;
        this.step = 0;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        this.modEntry = this.FindModEntry();
        this.Monitor.Log($"world ready; mod={this.modEntry?.GetType().FullName ?? "missing"} location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} time={Game1.timeOfDay} day={Game1.dayOfMonth} {Game1.season}", LogLevel.Info);
    }

    private Options? titleOptions;

    /// <summary>Starts a fresh single-player game with an invented farmer, the way the title menu does after character creation, and never writes a save.</summary>
    private void CreateWorld(TitleMenu title)
    {
        this.Monitor.Log("creating a new world", LogLevel.Info);
        this.titleOptions = Game1.options;
        Game1.player.Name = Game1.player.displayName = "Ada";
        Game1.player.farmName.Value = "Juniper";
        Game1.player.favoriteThing.Value = "Tea";
        Game1.player.isCustomized.Value = true;
        // The game shows its new-player button hints once per player, tracked by these mail flags.
        Game1.player.mailReceived.Add("button_tut_1");
        Game1.player.mailReceived.Add("button_tut_2");
        Game1.whichFarm = 0;
        Game1.startingGameSeed = 424242UL;
        title.createdNewCharacter(skipIntro: true);
        Game1.saveOnNewDay = false;
    }

    private void OnUpdateTicked()
    {
        if (!this.worldRequested && Game1.activeClickableMenu is TitleMenu title)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(3))
                return;
            this.worldRequested = true;
            this.CreateWorld(title);
            return;
        }

        if (this.worldRequested && !this.worldReady && Context.IsWorldReady && Game1.activeClickableMenu is null && !Game1.fadeToBlack && Game1.fadeToBlackAlpha <= 0f)
        {
            this.worldReady = true;
            Game1.options = this.titleOptions!;
            this.OnWorldReady();
        }

        if (!this.worldReady || DateTime.UtcNow < this.stepAt)
            return;

        try
        {
            this.RunStep();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"capture step {this.step} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void RunStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareWorld();
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 1:
                this.aimY = 200;
                this.OpenAskMenu();
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 2:
                this.TakeScreenshot("ask-menu");
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 3:
                this.CloseDialogue();
                this.aimY = 300;
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 4:
                this.ShowAccepted();
                this.step = 5;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
                break;
            case 5:
                this.TakeScreenshot("accepted");
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 6:
                this.CloseDialogue();
                this.PlanAbigail();
                this.SetStreak("Clint", 3);
                Game1.warpFarmer("Town", 30, 72, 1);
                this.step = 40;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 40:
                this.aimY = 200;
                this.OpenRepeatMenu();
                this.step = 41;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 41:
                this.TakeScreenshot("weekly-menu");
                this.step = 42;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 42:
                this.CloseDialogue();
                this.aimY = 300;
                this.step = 20;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 20:
                this.CallMod("ShowPlans");
                this.step = 21;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 21:
                this.TakeScreenshot("plans-menu");
                this.step = 22;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 22:
                this.CloseDialogue();
                this.SmokeCancelRestoresSchedule();
                this.SmokeBadWeather();
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                this.aimY = null;
                this.PrepareMorningReminder();
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 8:
                if (Game1.currentLocation?.NameOrUniqueName != "FarmHouse" || Game1.isWarping)
                {
                    this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                    break;
                }
                Game1.player.Position = new Vector2(7 * 64, 5 * 64);
                Game1.forceSnapOnNextViewportUpdate = true;
                this.FireDayStarted();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromMilliseconds(700);
                break;
            case 9:
                this.TakeScreenshot("morning-reminder");
                Game1.options.desiredBaseZoomLevel = 1f;
                this.step = 10;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(6);
                break;
            case 10:
                this.clampToMap = false;
                this.aimY = 380;
                this.PrepareSaloonMeeting();
                this.step = 11;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 11:
                this.ShowSaloonDialogue();
                this.step = 12;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
                break;
            case 12:
                this.RequireAdjacent("Clint");
                this.TakeScreenshot("meetup-saloon");
                this.step = 43;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 43:
                // The streak note the real meeting raised, shown again with the box closed so it can be read.
                this.CloseDialogue();
                Game1.options.desiredBaseZoomLevel = 2f;
                this.aimY = 520;
                this.ShowStreakNote();
                this.step = 44;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 44:
                this.TakeScreenshot("weekly-streak");
                this.SmokeWeeklyRenews(this.keptSaloon!);
                this.step = 13;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 13:
                this.CloseDialogue();
                this.aimY = null;
                Game1.options.desiredBaseZoomLevel = 1f;
                this.PrepareSquareMeeting();
                this.step = 14;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 14:
                this.TakeScreenshot("meetup-town-square");
                this.step = 45;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 45:
                this.PrepareMissedMeetup();
                this.fadeWaits = 0;
                this.step = 46;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 46:
                if (Game1.isWarping || Game1.fadeToBlack || Game1.fadeToBlackAlpha > 0f || Game1.globalFade || Game1.currentLocation?.NameOrUniqueName != "Farm")
                {
                    if (++this.fadeWaits > 20)
                        throw new InvalidOperationException($"the warp fade never finished (alpha={Game1.fadeToBlackAlpha})");
                    this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                    break;
                }
                this.TriggerMissedMeetup();
                this.step = 47;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromMilliseconds(700);
                break;
            case 47:
                this.AssertMissedMeetup();
                this.RequireClearFrame();
                this.TakeScreenshot("missed-meetup");
                Game1.options.desiredBaseZoomLevel = 1f;
                this.step = 23;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 23:
                this.PrepareRefusal();
                this.step = 24;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 24:
                this.ShowRefusal();
                this.step = 25;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 25:
                this.TakeScreenshot("refused");
                this.step = 26;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 26:
                this.CloseDialogue();
                this.aimY = null;
                this.step = 15;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 15:
                this.OpenConfigMenu();
                this.step = 16;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 16:
                this.TakeScreenshot("gmcm-settings");
                this.step = 17;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 17:
                this.SmokeSaveRoundTrip();
                Game1.exitActiveMenu();
                this.step = 30;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 30:
                this.PrepareEveningScene();
                this.fadeWaits = 0;
                this.step = 31;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 31:
                // Wait out the warp fade: a shot taken mid-fade is black.
                if (Game1.isWarping || Game1.fadeToBlack || Game1.fadeToBlackAlpha > 0f || Game1.globalFade || Game1.currentLocation?.NameOrUniqueName != this.RequireNpc(EveningNpc).currentLocation?.NameOrUniqueName)
                {
                    if (++this.fadeWaits > 20)
                        throw new InvalidOperationException($"the warp fade never finished (alpha={Game1.fadeToBlackAlpha})");
                    this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                    break;
                }
                this.step = 32;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 32:
                this.RequireClearFrame();
                this.TakeScreenshot("meetup-saloon-evening");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 18;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 18:
                Environment.Exit(0);
                break;
        }
    }

    private const string EveningNpc = "Abigail";

    private int fadeWaits;

    private void RequireClearFrame()
    {
        this.Monitor.Log($"frame state: fade={Game1.fadeToBlack} alpha={Game1.fadeToBlackAlpha} global={Game1.globalFade} warping={Game1.isWarping} loc={Game1.currentLocation?.NameOrUniqueName} viewport={Game1.viewport.X},{Game1.viewport.Y} lighting={Game1.drawLighting} time={Game1.timeOfDay}", LogLevel.Info);
        if (Game1.fadeToBlack || Game1.fadeToBlackAlpha > 0f || Game1.globalFade)
            throw new InvalidOperationException("the screen is still fading at shot time");
    }

    /// <summary>An evening meetup as the mod makes it: the villager at the meeting spot, the player beside them, the real greeting up.</summary>
    private void PrepareEveningScene()
    {
        ClearHud();
        Game1.displayHUD = false;
        Game1.options.desiredUIScale = 1f;
        Game1.options.desiredBaseZoomLevel = 2f;
        Game1.isRaining = false;
        Game1.timeOfDay = 600;
        this.SetHearts(EveningNpc, 500);
        NPC npc = this.RequireNpc(EveningNpc);
        object? result = this.CallMod("Request", npc, "saloon", 0, 1900, false);
        Game1.timeOfDay = 1910;
        object meetup = this.RequireMeetup(EveningNpc);
        this.CallMod("EnsureAtPlace", meetup);
        Point spot = npc.TilePoint;
        Game1.warpFarmer(npc.currentLocation.NameOrUniqueName, spot.X - 1, spot.Y, 1);
        Game1.player.FacingDirection = 1;
        npc.facePlayer(Game1.player);
        this.AddCrowd(npc.currentLocation, spot);
        // Feet at about this height keeps the room's bottom edge out of frame.
        this.aimY = 600;
        this.Monitor.Log($"evening scene: request={result} npc={npc.currentLocation?.NameOrUniqueName} {spot.X},{spot.Y}", LogLevel.Info);
    }

    /// <summary>Other villagers at the same hour, standing around the pair.</summary>
    private void AddCrowd(GameLocation where, Point spot)
    {
        (string Name, int Dx, int Dy, int Face)[] others =
        {
            ("Gus", -3, -3, 2), ("Emily", 2, -3, 2), ("Shane", -4, 2, 1), ("Willy", 4, 1, 3), ("Pam", 1, 3, 0)
        };
        foreach ((string name, int dx, int dy, int face) in others)
        {
            NPC? other = Game1.getCharacterFromName(name);
            if (other is null)
                continue;
            Game1.warpCharacter(other, where.NameOrUniqueName, new Point(spot.X + dx, spot.Y + dy));
            other.faceDirection(face);
        }
    }

    private void PrepareWorld()
    {
        Game1.timeOfDay = 900;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isDebrisWeather = false;
        Game1.isLightning = false;
        this.SetHearts("Clint", 500);
        this.SetHearts("Abigail", 500);

        NPC clint = this.RequireNpc("Clint");
        Game1.warpCharacter(clint, "Town", new Point(41, 72));
        clint.faceDirection(3);
        Game1.warpFarmer("Town", 40, 72, 1);
        Game1.player.FacingDirection = 1;

        this.Monitor.Log($"prepared world at Town 40,72 time={Game1.timeOfDay} clint={clint.currentLocation?.NameOrUniqueName} {clint.TilePoint.X},{clint.TilePoint.Y}", LogLevel.Info);
    }

    private void SetHearts(string name, int points)
    {
        if (!Game1.player.friendshipData.ContainsKey(name))
            Game1.player.friendshipData[name] = new Friendship();
        Game1.player.friendshipData[name].Points = points;
    }

    private int FriendshipPoints(string name) =>
        Game1.player.friendshipData.TryGetValue(name, out Friendship? friendship) ? friendship.Points : 0;

    private void OpenAskMenu()
    {
        NPC clint = this.RequireNpc("Clint");
        this.CallMod("AskWhere", clint);
        this.Monitor.Log($"opened ask menu; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private void ShowAccepted()
    {
        NPC clint = this.RequireNpc("Clint");
        object? result = this.CallMod("Request", clint, "saloon", 0, 1200, true, true);
        this.Monitor.Log($"requested saloon meetup with Clint: {result}; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private object? keptSaloon;

    private void ShowStreakNote()
    {
        object next = this.RequireMeetup("Clint");
        int weeks = (int)next.GetType().GetProperty("Streak")!.GetValue(next)!;
        this.CallMod("Notify", "hud.streak", next, false, (weeks - 1) * 10);
    }

    private void SetStreak(string npcName, int streak)
    {
        object meetup = this.RequireMeetup(npcName);
        meetup.GetType().GetProperty("Streak")!.SetValue(meetup, streak);
    }

    /// <summary>The weekly question for Abigail at the town square, with her beside the player.</summary>
    private void OpenRepeatMenu()
    {
        NPC abigail = this.RequireNpc("Abigail");
        Game1.warpCharacter(abigail, "Town", new Point(31, 72));
        abigail.faceDirection(3);
        Game1.player.FacingDirection = 1;
        object place = this.RequirePlace("square");
        this.CallMod("AskRepeat", abigail, place, 0, 1500);
        this.Monitor.Log($"opened weekly question; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private object RequirePlace(string id) =>
        this.CallMod("Place", id) ?? throw new InvalidOperationException($"missing place {id}");

    private int[] abigailScheduleBefore = Array.Empty<int>();

    private void PlanAbigail()
    {
        NPC abigail = this.RequireNpc("Abigail");
        this.abigailScheduleBefore = ScheduleTimes(abigail);
        object? result = this.CallMod("Request", abigail, "square", 0, 1500, false);
        this.Monitor.Log($"requested town square meetup with Abigail: {result}", LogLevel.Info);
    }

    private static int[] ScheduleTimes(NPC npc) => npc.Schedule?.Keys.OrderBy(k => k).ToArray() ?? Array.Empty<int>();

    /// <summary>Smoke: cancelling today's meetup puts the villager's schedule back, then plans it again for the later shots.</summary>
    private void SmokeCancelRestoresSchedule()
    {
        NPC abigail = this.RequireNpc("Abigail");
        int[] planned = ScheduleTimes(abigail);
        this.CallMod("CancelPlanned", this.RequireMeetup("Abigail"));
        int[] restored = ScheduleTimes(abigail);
        bool changedByPlan = !planned.SequenceEqual(this.abigailScheduleBefore);
        bool ok = restored.SequenceEqual(this.abigailScheduleBefore);
        this.Monitor.Log($"smoke cancel-restore: before=[{string.Join(",", this.abigailScheduleBefore)}] planned=[{string.Join(",", planned)}] restored=[{string.Join(",", restored)}] planChangedSchedule={changedByPlan} ok={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException("smoke failed: cancel did not restore the schedule");
        this.CallMod("Request", abigail, "square", 0, 1500, false);
    }

    /// <summary>Smoke: an outdoor place is turned down in the rain and an indoor one is not.</summary>
    private void SmokeBadWeather()
    {
        NPC emily = this.RequireNpc("Emily");
        this.SetHearts("Emily", 500);
        Game1.isRaining = true;
        object? outdoors = this.CallMod("Request", emily, "beach", 0, 1800, false);
        object? indoors = this.CallMod("Request", emily, "museum", 0, 1700, false);
        Game1.isRaining = false;
        this.CallMod("CancelPlanned", this.RequireMeetup("Emily"));
        bool ok = outdoors?.ToString() == "BadWeather" && indoors?.ToString() == "Accepted";
        this.Monitor.Log($"smoke bad-weather: beach={outdoors} museum={indoors} ok={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException("smoke failed: bad weather handling");
    }

    /// <summary>Smoke: the planned meetups survive a save and load through the mod's own save data.</summary>
    private void SmokeSaveRoundTrip()
    {
        string[] before = this.PlannedNpcs();
        this.CallMod("Save");
        this.CallMod("Load");
        string[] after = this.PlannedNpcs();
        bool ok = before.Length > 0 && before.SequenceEqual(after);
        this.Monitor.Log($"smoke save-round-trip: before=[{string.Join(",", before)}] after=[{string.Join(",", after)}] ok={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException("smoke failed: saved meetups changed on reload");
    }

    private string[] PlannedNpcs()
    {
        FieldInfo field = this.modEntry!.GetType().GetField("meetups", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var names = new List<string>();
        foreach (object meetup in (IEnumerable)field.GetValue(this.modEntry)!)
        {
            if (meetup.GetType().GetProperty("Completed")!.GetValue(meetup) is false)
                names.Add((string)meetup.GetType().GetProperty("Npc")!.GetValue(meetup)!);
        }
        return names.OrderBy(n => n).ToArray();
    }

    /// <summary>The real day-start reminders for the meetups planned today, in the farmhouse as the day begins.</summary>
    private void PrepareMorningReminder()
    {
        ClearHud();
        Game1.timeOfDay = 610;
        Game1.options.desiredUIScale = 1f;
        // Zoomed so most of the room fills the frame, the player in the upper middle above the notes.
        Game1.options.desiredBaseZoomLevel = 2.4f;
        Game1.warpFarmer("FarmHouse", 7, 5, 2);
        this.clampToMap = true;
        Game1.player.FacingDirection = 2;
        this.Monitor.Log("prepared morning reminder in the farmhouse", LogLevel.Info);
    }

    private void FireDayStarted()
    {
        object args = Activator.CreateInstance(typeof(DayStartedEventArgs), nonPublic: true)!;
        this.CallMod("OnDayStarted", null, args);
        this.Monitor.Log("ran the day-start handler", LogLevel.Info);
    }

    private void PrepareSaloonMeeting()
    {
        ClearHud();
        Game1.timeOfDay = 1200;
        object meetup = this.RequireMeetup("Clint");
        this.CallMod("EnsureAtPlace", meetup);
        NPC clint = this.RequireNpc("Clint");
        // Side by side next to the meeting spot (15,21), well inside the room; the zoom keeps the map filling the frame behind the box.
        Game1.options.desiredUIScale = 1f;
        Game1.options.desiredBaseZoomLevel = 3f;
        Game1.warpCharacter(clint, "Saloon", new Point(17, 20));
        clint.faceDirection(3);
        Game1.warpFarmer("Saloon", 16, 20, 1);
        Game1.player.FacingDirection = 1;
        this.Monitor.Log($"prepared saloon scene; clint={clint.currentLocation?.NameOrUniqueName} {clint.TilePoint.X},{clint.TilePoint.Y} player={Game1.currentLocation?.NameOrUniqueName} {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} map={Game1.currentLocation?.map?.Layers[0].LayerWidth}x{Game1.currentLocation?.map?.Layers[0].LayerHeight}", LogLevel.Info);
    }

    private void RequireAdjacent(string name)
    {
        NPC npc = this.RequireNpc(name);
        bool ok = npc.currentLocation == Game1.currentLocation && Math.Abs(npc.TilePoint.X - Game1.player.TilePoint.X) + Math.Abs(npc.TilePoint.Y - Game1.player.TilePoint.Y) == 1;
        this.Monitor.Log($"{name} at {npc.TilePoint.X},{npc.TilePoint.Y} in {npc.currentLocation?.Name}; player {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}; adjacent={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException($"smoke failed: {name} is not beside the player");
    }

    private void ShowSaloonDialogue()
    {
        object meetup = this.RequireMeetup("Clint");
        NPC clint = this.RequireNpc("Clint");
        this.keptSaloon = meetup;
        this.CallMod("Meet", meetup, clint);
        // Its streak note would sit half behind the box; step 43 shows it with the box closed.
        ClearHud();
        this.Monitor.Log($"opened saloon meeting dialogue; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    /// <summary>Smoke: keeping a weekly meetup plans the same one for next week with a longer streak, and a rained-off day skips a week without ending the series.</summary>
    private void SmokeWeeklyRenews(object kept)
    {
        int day = (int)kept.GetType().GetProperty("Day")!.GetValue(kept)!;
        int streak = (int)kept.GetType().GetProperty("Streak")!.GetValue(kept)!;
        object next = this.RequireMeetup("Clint");
        bool renewed = !ReferenceEquals(next, kept)
            && (int)next.GetType().GetProperty("Day")!.GetValue(next)! == day + 7
            && (int)next.GetType().GetProperty("Streak")!.GetValue(next)! == streak + 1
            && (bool)next.GetType().GetProperty("Weekly")!.GetValue(next)!;
        this.Monitor.Log($"smoke weekly-renew: kept day {day} streak {streak}, renewed={renewed}", renewed ? LogLevel.Info : LogLevel.Error);
        if (!renewed)
            throw new InvalidOperationException("smoke failed: a kept weekly meetup did not plan the next week");

        NPC emily = this.RequireNpc("Emily");
        this.SetHearts("Emily", 500);
        this.CallMod("Request", emily, "beach", 0, 1800, false, true);
        object plan = this.RequireMeetup("Emily");
        int planDay = (int)plan.GetType().GetProperty("Day")!.GetValue(plan)!;
        Game1.isRaining = true;
        this.CallMod("Apply", plan, false);
        Game1.isRaining = false;
        object after = this.RequireMeetup("Emily");
        bool skipped = (int)after.GetType().GetProperty("Day")!.GetValue(after)! == planDay + 7 && (bool)after.GetType().GetProperty("Weekly")!.GetValue(after)!;
        this.CallMod("CancelPlanned", after);
        this.Monitor.Log($"smoke weekly-weather: skipped to next week={skipped}", skipped ? LogLevel.Info : LogLevel.Error);
        if (!skipped)
            throw new InvalidOperationException("smoke failed: a rained-off weekly meetup did not carry on next week");
    }

    private void PrepareSquareMeeting()
    {
        ClearHud();
        Game1.timeOfDay = 1500;
        object meetup = this.RequireMeetup("Abigail");
        this.CallMod("EnsureAtPlace", meetup);
        Game1.warpFarmer("Town", 29, 67, 3);
        Game1.player.FacingDirection = 3;
        NPC abigail = this.RequireNpc("Abigail");
        abigail.facePlayer(Game1.player);
        this.Monitor.Log($"prepared square meeting; abigail={abigail.currentLocation?.NameOrUniqueName} {abigail.TilePoint.X},{abigail.TilePoint.Y} player={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private int missedPointsBefore;

    /// <summary>Move the player back to the farm before Abigail's 3:00 pm wait window ends at 5:00 pm.</summary>
    private void PrepareMissedMeetup()
    {
        ClearHud();
        this.aimY = null;
        this.clampToMap = false;
        Game1.options.desiredUIScale = 1f;
        Game1.options.desiredBaseZoomLevel = 2f;
        Game1.warpFarmer("Farm", 64, 15, 2);
        Game1.player.FacingDirection = 2;
        this.Monitor.Log("prepared missed meetup scene on the farm", LogLevel.Info);
    }

    /// <summary>Advance past Abigail's wait window so the mod's time-change handler runs its missed-meetup outcome.</summary>
    private void TriggerMissedMeetup()
    {
        ClearHud();
        Game1.player.FacingDirection = 2;
        Game1.forceSnapOnNextViewportUpdate = true;
        this.RequireMeetup("Abigail");
        this.missedPointsBefore = this.FriendshipPoints("Abigail");
        Game1.timeOfDay = 1700;
        this.Monitor.Log($"advanced clock to {Game1.timeOfDay} to miss Abigail's meetup (points before={this.missedPointsBefore})", LogLevel.Info);
    }

    /// <summary>Smoke: missing a meetup deducts friendship, clears the plan and posts the missed note.</summary>
    private void AssertMissedMeetup()
    {
        int after = this.FriendshipPoints("Abigail");
        int loss = this.missedPointsBefore - after;
        bool stillPlanned = this.PlannedNpcs().Contains("Abigail");
        bool noted = HudMessages is { Count: > 0 };
        bool ok = loss == 50 && !stillPlanned && noted;
        this.Monitor.Log($"smoke missed-meetup: before={this.missedPointsBefore} after={after} loss={loss} stillPlanned={stillPlanned} noted={noted} ok={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException($"smoke failed: missed meetup did not apply expected outcome (before={this.missedPointsBefore}, after={after}, stillPlanned={stillPlanned}, noted={noted})");
    }

    /// <summary>A villager the player barely knows, on the beach, ready to turn down a request.</summary>
    private void PrepareRefusal()
    {
        ClearHud();
        Game1.timeOfDay = 1100;
        this.SetHearts("Sam", 0);
        NPC sam = this.RequireNpc("Sam");
        Game1.warpCharacter(sam, "Beach", new Point(31, 20));
        sam.faceDirection(3);
        Game1.warpFarmer("Beach", 30, 20, 1);
        Game1.player.FacingDirection = 1;
        this.aimY = 300;
        this.Monitor.Log($"prepared refusal on the beach; sam={sam.currentLocation?.NameOrUniqueName} {sam.TilePoint.X},{sam.TilePoint.Y}", LogLevel.Info);
    }

    private void ShowRefusal()
    {
        NPC sam = this.RequireNpc("Sam");
        object? result = this.CallMod("Request", sam, "square", 1, 1500, true);
        bool ok = result?.ToString() == "NotEnoughHearts";
        this.Monitor.Log($"asked Sam for a meetup with no friendship: {result} ok={ok}", ok ? LogLevel.Info : LogLevel.Error);
        if (!ok)
            throw new InvalidOperationException("smoke failed: a villager with too few hearts did not refuse");
    }

    private void OpenConfigMenu()
    {
        ClearHud();
        Game1.displayHUD = false;
        Game1.options.showClearBackgrounds = true;
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        IManifest? mod = this.Helper.ModRegistry.Get("cjber.NpcMeetup")?.Manifest;
        if (configMenu is null || mod is null)
        {
            this.Monitor.Log($"cannot open config menu (gmcm={configMenu is not null}, mod={mod is not null})", LogLevel.Error);
            return;
        }
        configMenu.OpenModMenu(mod);
        this.Monitor.Log($"opened config menu; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    private NPC RequireNpc(string name)
    {
        NPC? npc = Game1.getCharacterFromName(name);
        if (npc is null)
            throw new InvalidOperationException($"missing NPC {name}");
        return npc;
    }

    private object RequireMeetup(string npcName)
    {
        if (this.modEntry is null)
            throw new InvalidOperationException("mod entry not found");
        FieldInfo field = this.modEntry.GetType().GetField("meetups", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new InvalidOperationException("meetups field not found");
        if (field.GetValue(this.modEntry) is not IEnumerable meetups)
            throw new InvalidOperationException("meetups is not a list");
        object? found = null;
        foreach (object meetup in meetups)
        {
            object? npc = meetup.GetType().GetProperty("Npc")?.GetValue(meetup);
            if (string.Equals(npc as string, npcName, StringComparison.OrdinalIgnoreCase))
                found = meetup;
        }
        return found ?? throw new InvalidOperationException($"no planned meetup for {npcName}");
    }

    private object? CallMod(string name, params object?[] args)
    {
        if (this.modEntry is null)
            throw new InvalidOperationException("mod entry not found");
        MethodInfo method = this.modEntry.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new InvalidOperationException($"method {name} not found");
        // Optional parameters the caller leaves out take their defaults.
        object?[] full = Enumerable.Range(0, method.GetParameters().Length).Select(i => i < args.Length ? args[i] : Type.Missing).ToArray();
        return method.Invoke(this.modEntry, BindingFlags.OptionalParamBinding, null, full, null);
    }

    private object? FindModEntry()
    {
        Assembly smapi = typeof(IModHelper).Assembly;
        Type? coreType = smapi.GetType("StardewModdingAPI.Framework.SCore");
        object? core = coreType?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
        object? registry = coreType?.GetField("ModRegistry", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(core);
        if (registry is null)
            return null;
        Type registryType = registry.GetType();
        object? mods = registryType.GetField("Mods", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(registry);
        if (mods is IEnumerable list)
        {
            foreach (object meta in list)
            {
                object? mod = meta.GetType().GetProperty("Mod", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(meta);
                if (mod?.GetType().FullName == "NpcMeetup.ModEntry")
                    return mod;
            }
        }
        object? byId = registryType.GetField("ModsById", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(registry);
        if (byId is IEnumerable values)
        {
            foreach (object entry in values)
            {
                object? meta = entry.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(entry);
                object? mod = meta?.GetType().GetProperty("Mod", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(meta);
                if (mod?.GetType().FullName == "NpcMeetup.ModEntry")
                    return mod;
            }
        }
        return null;
    }

    private static IList? HudMessages =>
        typeof(Game1).GetField("hudMessages", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as IList;

    private static void ClearHud() => HudMessages?.Clear();

    private void CloseDialogue()
    {
        if (Game1.activeClickableMenu is DialogueBox box)
        {
            MethodInfo? close = box.GetType().GetMethod("closeDialogue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            close?.Invoke(box, null);
        }
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        this.Monitor.Log($"closed dialogue; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private void TakeScreenshot(string name)
    {
        try
        {
            PresentationParameters display = Game1.graphics.GraphicsDevice.PresentationParameters;
            if (display.BackBufferWidth != 1600 || display.BackBufferHeight != 900)
                throw new InvalidOperationException($"back buffer is {display.BackBufferWidth}x{display.BackBufferHeight}, expected 1600x900");
            string dir = !string.IsNullOrEmpty(this.outputDir) ? this.outputDir : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "import",
                ArgumentList = { "-window", "root", path },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            });
            if (process is null)
            {
                this.Monitor.Log("failed to start import", LogLevel.Error);
                return;
            }
            process.WaitForExit(10000);
            if (process.ExitCode == 0)
                this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
            else
                this.Monitor.Log($"import failed: {process.StandardError.ReadToEnd()}", LogLevel.Error);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot {name} failed: {ex}", LogLevel.Error);
        }
    }

}
