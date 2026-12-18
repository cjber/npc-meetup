using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;

namespace NpcMeetup;

/// <summary>The parts of Generic Mod Config Menu's API this mod uses.</summary>
public interface IGenericModConfigMenuApi
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

    void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);

    void AddNumberOption(IManifest mod, Func<int> getValue, Action<int> setValue, Func<string> name, Func<string>? tooltip = null, int? min = null, int? max = null, int? interval = null, Func<int, string>? format = null, string? fieldId = null);

    void AddKeybindList(IManifest mod, Func<KeybindList> getValue, Action<KeybindList> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
}

public sealed partial class ModEntry
{
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        IGenericModConfigMenuApi? api = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (api == null)
            return;

        api.Register(
            this.ModManifest,
            reset: () =>
            {
                this.config = new ModConfig();
                this.askKey = this.ParseAskKey(this.config.AskKey);
            },
            save: () =>
            {
                this.config.Sanitize();
                this.Helper.WriteConfig(this.config);
                this.askKey = this.ParseAskKey(this.config.AskKey);
                if (this.config.Enabled && Context.IsWorldReady)
                {
                    if (Context.IsMainPlayer)
                    {
                        this.meetups = MeetupRules.CleanLoaded(this.meetups, Today, this.config);
                        this.BroadcastState();
                    }
                    else
                        this.RequestState();
                }
            });

        api.AddBoolOption(
            this.ModManifest,
            () => this.config.Enabled,
            value => this.config.Enabled = value,
            () => this.T("config.enabled.name"),
            () => this.T("config.enabled.tooltip"));
        api.AddKeybindList(
            this.ModManifest,
            () => this.ParseAskKey(this.config.AskKey),
            value => this.config.AskKey = value.ToString(),
            () => this.T("config.askkey.name"),
            () => this.T("config.askkey.tooltip"));
        api.AddBoolOption(
            this.ModManifest,
            () => this.config.AvoidBadWeather,
            value => this.config.AvoidBadWeather = value,
            () => this.T("config.badweather.name"),
            () => this.T("config.badweather.tooltip"));
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MinHearts,
            value => this.config.MinHearts = value,
            () => this.T("config.minhearts.name"),
            () => this.T("config.minhearts.tooltip"),
            min: 0,
            max: ModConfig.MaxHeartsLimit);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MaxActiveMeetups,
            value => this.config.MaxActiveMeetups = value,
            () => this.T("config.maxactive.name"),
            () => this.T("config.maxactive.tooltip"),
            min: ModConfig.MinActiveMeetups,
            max: ModConfig.MaxActiveMeetupsLimit);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MaxDaysAhead,
            value => this.config.MaxDaysAhead = value,
            () => this.T("config.maxdays.name"),
            () => this.T("config.maxdays.tooltip"),
            min: 0,
            max: ModConfig.MaxDaysAheadLimit);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MinLeadMinutes,
            value => this.config.MinLeadMinutes = value,
            () => this.T("config.minlead.name"),
            () => this.T("config.minlead.tooltip"),
            min: 0,
            max: ModConfig.MaxLeadMinutesLimit,
            interval: 10);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.WaitMinutes,
            value => this.config.WaitMinutes = value,
            () => this.T("config.wait.name"),
            () => this.T("config.wait.tooltip"),
            min: ModConfig.MinWaitMinutes,
            max: ModConfig.MaxWaitMinutes,
            interval: 10);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.FriendshipReward,
            value => this.config.FriendshipReward = value,
            () => this.T("config.reward.name"),
            () => this.T("config.reward.tooltip"),
            min: 0,
            max: ModConfig.MaxFriendshipChange,
            interval: 10);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.StreakBonus,
            value => this.config.StreakBonus = value,
            () => this.T("config.streak.name"),
            () => this.T("config.streak.tooltip"),
            min: 0,
            max: ModConfig.MaxFriendshipChange,
            interval: 5);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MaxStreakBonus,
            value => this.config.MaxStreakBonus = value,
            () => this.T("config.maxstreak.name"),
            () => this.T("config.maxstreak.tooltip"),
            min: 0,
            max: ModConfig.MaxFriendshipChange,
            interval: 5);
        api.AddNumberOption(
            this.ModManifest,
            () => this.config.MissedPenalty,
            value => this.config.MissedPenalty = value,
            () => this.T("config.penalty.name"),
            () => this.T("config.penalty.tooltip"),
            min: 0,
            max: ModConfig.MaxFriendshipChange,
            interval: 10);
    }
}
