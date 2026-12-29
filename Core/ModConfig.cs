using System;
using System.Collections.Generic;
using System.Linq;

namespace NpcMeetup;

/// <summary>A spot a villager can be asked to meet at.</summary>
public sealed class MeetingPlace
{
    private static readonly Dictionary<string, string> DefaultNames = ModConfig.DefaultPlaces().ToDictionary(p => p.Id, p => p.Name);

    /// <summary>Stable id used in saves and console commands.</summary>
    public string Id { get; set; } = "";

    /// <summary>Name shown in menus and dialogue.</summary>
    public string Name { get; set; } = "";

    /// <summary>Translate built-in names and their stored keys, preserving player edits.</summary>
    public string DisplayName(Func<string, string> translate)
    {
        string key = "place." + this.Id;
        return DefaultNames.TryGetValue(this.Id, out string? name) && (this.Name == name || this.Name == key)
            ? translate(key)
            : this.Name;
    }

    /// <summary>Game location name, for example <c>Saloon</c> or <c>Town</c>.</summary>
    public string Location { get; set; } = "";

    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Direction the villager faces while waiting: 0 up, 1 right, 2 down, 3 left.</summary>
    public int Facing { get; set; } = 2;

    /// <summary>Earliest meeting time (24h game time, for example 1200 for noon).</summary>
    public int OpenFrom { get; set; } = 600;

    /// <summary>Meetings must start before this time.</summary>
    public int OpenTo { get; set; } = 2400;

    /// <summary>Whether the spot is outside, so rain, storms and snow can cancel a meetup there.</summary>
    public bool? Outdoors { get; set; }
}

public sealed class ModConfig
{
    public const int MinWaitMinutes = 10;
    public const int MaxWaitMinutes = 600;
    public const int MaxHeartsLimit = 10;
    public const int MinActiveMeetups = 1;
    public const int MaxActiveMeetupsLimit = 20;
    public const int MaxDaysAheadLimit = 28;
    public const int MaxLeadMinutesLimit = 1080;
    public const int MaxFriendshipChange = 1000;
    public const int FirstMeetingTime = 600;
    public const int LastMeetingTime = 2350;
    public const int FirstOpenTime = 600;
    public const int LastOpenTime = 2600;

    public bool Enabled { get; set; } = true;

    /// <summary>Key to press while facing a villager to ask for a meetup.</summary>
    public string AskKey { get; set; } = "N";

    /// <summary>Hearts a villager needs before they agree to meet.</summary>
    public int MinHearts { get; set; } = 2;

    /// <summary>Most meetups that can be planned at once.</summary>
    public int MaxActiveMeetups { get; set; } = 3;

    /// <summary>How many days ahead a meetup can be planned (0 means today only).</summary>
    public int MaxDaysAhead { get; set; } = 3;

    /// <summary>A same-day meetup must be at least this many minutes from now.</summary>
    public int MinLeadMinutes { get; set; } = 60;

    /// <summary>How long the villager waits at the spot.</summary>
    public int WaitMinutes { get; set; } = 120;

    /// <summary>Friendship points for showing up and talking to them.</summary>
    public int FriendshipReward { get; set; } = 80;

    /// <summary>Extra friendship for each week in a row a weekly meetup was kept.</summary>
    public int StreakBonus { get; set; } = 10;

    /// <summary>The most extra friendship a streak can add to one meetup.</summary>
    public int MaxStreakBonus { get; set; } = 50;

    /// <summary>Friendship points lost when you never show up.</summary>
    public int MissedPenalty { get; set; } = 50;

    /// <summary>Rain, storms and snow turn down or cancel meetups at outdoor places.</summary>
    public bool AvoidBadWeather { get; set; } = true;

    /// <summary>Meeting times offered in the menu (24h game time).</summary>
    public List<int> TimeOptions { get; set; } = DefaultTimeOptions();

    /// <summary>Villagers who never leave their home area and so cannot be asked.</summary>
    public List<string> ExcludedNpcs { get; set; } = DefaultExcludedNpcs();

    public List<MeetingPlace> Places { get; set; } = DefaultPlaces();

    /// <summary>Put invalid or out-of-range values back into working shape. Returns true if anything changed.</summary>
    public bool Sanitize()
    {
        bool changed = false;

        string askKey = (this.AskKey ?? "").Trim();
        if (askKey.Length == 0)
            askKey = "N";
        if (!string.Equals(askKey, this.AskKey, StringComparison.Ordinal))
        {
            this.AskKey = askKey;
            changed = true;
        }

        this.MinHearts = Clamp(this.MinHearts, 0, MaxHeartsLimit, ref changed);
        this.MaxActiveMeetups = Clamp(this.MaxActiveMeetups, MinActiveMeetups, MaxActiveMeetupsLimit, ref changed);
        this.MaxDaysAhead = Clamp(this.MaxDaysAhead, 0, MaxDaysAheadLimit, ref changed);
        this.MinLeadMinutes = Clamp(this.MinLeadMinutes, 0, MaxLeadMinutesLimit, ref changed);
        this.WaitMinutes = Clamp(this.WaitMinutes, MinWaitMinutes, MaxWaitMinutes, ref changed);
        this.FriendshipReward = Clamp(this.FriendshipReward, 0, MaxFriendshipChange, ref changed);
        this.MissedPenalty = Clamp(this.MissedPenalty, 0, MaxFriendshipChange, ref changed);
        this.StreakBonus = Clamp(this.StreakBonus, 0, MaxFriendshipChange, ref changed);
        this.MaxStreakBonus = Clamp(this.MaxStreakBonus, 0, MaxFriendshipChange, ref changed);

        List<int> times = (this.TimeOptions ?? new())
            .Where(MeetupRules.IsValidMeetingTime)
            .Distinct()
            .OrderBy(t => t)
            .ToList();
        if (times.Count == 0)
            times = DefaultTimeOptions();
        if (this.TimeOptions == null || !times.SequenceEqual(this.TimeOptions))
        {
            this.TimeOptions = times;
            changed = true;
        }

        if (this.ExcludedNpcs == null)
        {
            this.ExcludedNpcs = DefaultExcludedNpcs();
            changed = true;
        }
        else
        {
            List<string> excluded = this.ExcludedNpcs
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (!excluded.SequenceEqual(this.ExcludedNpcs, StringComparer.Ordinal))
            {
                this.ExcludedNpcs = excluded;
                changed = true;
            }
        }

        List<MeetingPlace> places = new();
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
        foreach (MeetingPlace? place in this.Places ?? new())
        {
            if (place == null)
            {
                changed = true;
                continue;
            }
            string id = (place.Id ?? "").Trim();
            string location = (place.Location ?? "").Trim();
            string name = string.IsNullOrWhiteSpace(place.Name) ? id : place.Name.Trim();
            if (id.Length == 0
                || location.Length == 0
                || id.Equals("cancel", StringComparison.OrdinalIgnoreCase)
                || !ids.Add(id)
                || place.X < 0
                || place.Y < 0)
            {
                changed = true;
                continue;
            }
            if (!string.Equals(place.Id, id, StringComparison.Ordinal)
                || !string.Equals(place.Name, name, StringComparison.Ordinal)
                || !string.Equals(place.Location, location, StringComparison.Ordinal))
            {
                place.Id = id;
                place.Name = name;
                place.Location = location;
                changed = true;
            }
            place.Facing = Clamp(place.Facing, 0, 3, ref changed);
            if (place.Outdoors == null)
            {
                // Configs written before the weather setting have no value: default places keep their outdoor flag.
                place.Outdoors = DefaultPlaces().Any(d => d.Id == id && d.Outdoors == true);
            }
            bool openHours = MeetupRules.IsValidClock(place.OpenFrom, FirstOpenTime, LastOpenTime)
                && MeetupRules.IsValidClock(place.OpenTo, FirstOpenTime, LastOpenTime)
                && MeetupRules.MinutesBetween(place.OpenFrom, place.OpenTo) > 0;
            if (!openHours)
            {
                place.OpenFrom = FirstOpenTime;
                place.OpenTo = 2400;
                changed = true;
            }
            places.Add(place);
        }
        if (places.Count == 0)
        {
            places = DefaultPlaces();
            changed = true;
        }
        if (this.Places == null
            || this.Places.Count != places.Count
            || places.Where((place, index) => !ReferenceEquals(place, this.Places[index])).Any())
        {
            this.Places = places;
            changed = true;
        }

        return changed;
    }

    private static int Clamp(int value, int min, int max, ref bool changed)
    {
        int clamped = Math.Clamp(value, min, max);
        if (clamped != value)
            changed = true;
        return clamped;
    }

    public static List<int> DefaultTimeOptions() => new() { 900, 1200, 1500, 1800, 2000 };

    public static List<string> DefaultExcludedNpcs() => new() { "Krobus", "Dwarf", "Sandy", "Leo" };

    public static List<MeetingPlace> DefaultPlaces() => new()
    {
        new() { Id = "saloon", Name = "the Stardrop Saloon", Location = "Saloon", X = 15, Y = 21, Facing = 2, OpenFrom = 1200, OpenTo = 2400 },
        new() { Id = "square", Name = "the town square", Location = "Town", X = 28, Y = 67, Facing = 2, Outdoors = true },
        new() { Id = "beach", Name = "the beach", Location = "Beach", X = 30, Y = 20, Facing = 2, Outdoors = true },
        new() { Id = "lake", Name = "the mountain lake", Location = "Mountain", X = 47, Y = 26, Facing = 2, Outdoors = true },
        new() { Id = "forest", Name = "Cindersap Forest", Location = "Forest", X = 70, Y = 50, Facing = 2, Outdoors = true },
        new() { Id = "museum", Name = "the museum", Location = "ArchaeologyHouse", X = 20, Y = 11, Facing = 2, OpenFrom = 800, OpenTo = 1800 },
    };
}
