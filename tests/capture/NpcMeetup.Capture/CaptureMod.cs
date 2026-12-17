using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace NpcMeetup.Capture;

/// <summary>Test-only SMAPI mod that loads a fixed save, drives the meetup scenes and saves real frames on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private readonly string? saveSlot = Environment.GetEnvironmentVariable("NM_CAPTURE_SAVE");
    private readonly string? outputDir = Environment.GetEnvironmentVariable("NM_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool loadRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private object? modEntry;
    private bool raiseAcceptedView;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.modEntry = this.FindModEntry();
            this.Monitor.Log($"save loaded; mod={this.modEntry?.GetType().FullName ?? "missing"} location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} time={Game1.timeOfDay}", LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
        helper.Events.Display.Rendering += (_, _) =>
        {
            if (this.raiseAcceptedView)
                Game1.viewport.Y += 56;
        };
        helper.Events.Display.Rendered += (_, _) =>
        {
            if (this.raiseAcceptedView)
                Game1.viewport.Y -= 56;
        };
    }

    private void OnUpdateTicked()
    {
        if (!this.loadRequested && this.saveSlot is not null && Game1.activeClickableMenu is TitleMenu)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(3))
                return;
            this.loadRequested = true;
            this.Monitor.Log($"loading save {this.saveSlot}", LogLevel.Info);
            Game1.exitActiveMenu();
            SaveGame.Load(this.saveSlot);
            return;
        }

        if (!this.saveLoaded || DateTime.UtcNow < this.stepAt)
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
                this.PositionAcceptedScene();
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
                this.raiseAcceptedView = false;
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 6:
                this.CloseDialogue();
                this.PlanAbigail();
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
                this.PrepareMorningReminder();
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 8:
                this.AddReminderHud();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromMilliseconds(700);
                break;
            case 9:
                this.TakeScreenshot("morning-reminder");
                this.step = 10;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(6);
                break;
            case 10:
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
                this.TakeScreenshot("meetup-saloon");
                this.step = 13;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 13:
                this.CloseDialogue();
                this.PrepareSquareMeeting();
                this.step = 14;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 14:
                this.TakeScreenshot("meetup-town-square");
                this.step = 15;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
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
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 18;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 18:
                Environment.Exit(0);
                break;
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
        clint.faceDirection(2);
        Game1.warpFarmer("Town", 41, 73, 0);
        Game1.player.FacingDirection = 0;

        this.Monitor.Log($"prepared world at Town 41,73 time={Game1.timeOfDay} clint={clint.currentLocation?.NameOrUniqueName} {clint.TilePoint.X},{clint.TilePoint.Y}", LogLevel.Info);
    }

    private void SetHearts(string name, int points)
    {
        if (!Game1.player.friendshipData.ContainsKey(name))
            Game1.player.friendshipData[name] = new Friendship();
        Game1.player.friendshipData[name].Points = points;
    }

    private void OpenAskMenu()
    {
        NPC clint = this.RequireNpc("Clint");
        this.CallMod("AskWhere", clint);
        this.Monitor.Log($"opened ask menu; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

    private void PositionAcceptedScene()
    {
        Game1.warpFarmer("Town", 40, 72, 1);
        Game1.player.FacingDirection = 1;
        this.raiseAcceptedView = true;
        this.Monitor.Log("positioned player left of Clint at Town 40,72", LogLevel.Info);
    }

    private void ShowAccepted()
    {
        NPC clint = this.RequireNpc("Clint");
        object? result = this.CallMod("Request", clint, "saloon", 0, 1200, true);
        this.Monitor.Log($"requested saloon meetup with Clint: {result}; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
    }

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

    private void PrepareMorningReminder()
    {
        ClearHud();
        Game1.timeOfDay = 900;
        Game1.warpFarmer("Forest", 30, 17, 2);
        Game1.player.FacingDirection = 2;
        this.Monitor.Log($"prepared morning reminder at Forest 30,17 time={Game1.timeOfDay}", LogLevel.Info);
    }

    private void AddReminderHud()
    {
        this.CallMod("ShowHud", "hud.missed", new Dictionary<string, string>
        {
            ["npc"] = "Emily",
            ["place"] = "the beach",
        }, true);
        this.CallMod("ShowHud", "hud.reminder", new Dictionary<string, string>
        {
            ["npc"] = "Abigail",
            ["place"] = "the town square",
            ["time"] = Game1.getTimeOfDayString(1500),
        }, false);
        this.Monitor.Log("added missed and reminder HUD notes", LogLevel.Info);
    }

    private void PrepareSaloonMeeting()
    {
        ClearHud();
        Game1.timeOfDay = 1200;
        object meetup = this.RequireMeetup("Clint");
        this.CallMod("EnsureAtPlace", meetup);
        Game1.warpFarmer("Saloon", 15, 22, 0);
        Game1.player.FacingDirection = 0;
        NPC clint = this.RequireNpc("Clint");
        this.Monitor.Log($"prepared saloon scene; clint={clint.currentLocation?.NameOrUniqueName} {clint.TilePoint.X},{clint.TilePoint.Y} player={Game1.currentLocation?.NameOrUniqueName} {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} map={Game1.currentLocation?.map?.Layers[0].LayerWidth}x{Game1.currentLocation?.map?.Layers[0].LayerHeight}", LogLevel.Info);
    }

    private void ShowSaloonDialogue()
    {
        object meetup = this.RequireMeetup("Clint");
        NPC clint = this.RequireNpc("Clint");
        this.CallMod("Meet", meetup, clint);
        this.Monitor.Log($"opened saloon meeting dialogue; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} dialogueUp={Game1.dialogueUp}", LogLevel.Info);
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

    private void OpenConfigMenu()
    {
        ClearHud();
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
        return method.Invoke(this.modEntry, args);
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

    private static void ClearHud()
    {
        FieldInfo? field = typeof(Game1).GetField("hudMessages", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field?.GetValue(null) is IList messages)
            messages.Clear();
    }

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
