using System.Collections.Generic;

namespace NpcMeetup;

/// <summary>A spot a villager can be asked to meet at.</summary>
public sealed class MeetingPlace
{
    /// <summary>Stable id used in saves and console commands.</summary>
    public string Id { get; set; } = "";

    /// <summary>Name shown in menus and dialogue.</summary>
    public string Name { get; set; } = "";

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
}

public sealed class ModConfig
{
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

    /// <summary>Friendship points lost when you never show up.</summary>
    public int MissedPenalty { get; set; } = 50;

    /// <summary>Meeting times offered in the menu (24h game time).</summary>
    public List<int> TimeOptions { get; set; } = new() { 900, 1200, 1500, 1800, 2000 };

    /// <summary>Villagers who never leave their home area and so cannot be asked.</summary>
    public List<string> ExcludedNpcs { get; set; } = new() { "Krobus", "Dwarf", "Sandy", "Leo" };

    public List<MeetingPlace> Places { get; set; } = DefaultPlaces();

    public static List<MeetingPlace> DefaultPlaces() => new()
    {
        new() { Id = "saloon", Name = "the Stardrop Saloon", Location = "Saloon", X = 15, Y = 21, Facing = 2, OpenFrom = 1200, OpenTo = 2400 },
        new() { Id = "square", Name = "the town square", Location = "Town", X = 41, Y = 72, Facing = 2 },
        new() { Id = "beach", Name = "the beach", Location = "Beach", X = 30, Y = 20, Facing = 2 },
        new() { Id = "lake", Name = "the mountain lake", Location = "Mountain", X = 47, Y = 26, Facing = 2 },
        new() { Id = "forest", Name = "Cindersap Forest", Location = "Forest", X = 70, Y = 50, Facing = 2 },
        new() { Id = "museum", Name = "the museum", Location = "ArchaeologyHouse", X = 20, Y = 11, Facing = 2, OpenFrom = 800, OpenTo = 1800 },
    };
}
