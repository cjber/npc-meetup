using System;
using System.Collections.Generic;

namespace NpcMeetup;

/// <summary>A HUD note the host sends to farmhands.</summary>
public sealed class MeetupNotice
{
    public string Key { get; set; } = "";
    public Meetup? Meeting { get; set; }
    public MeetingPlace? Place { get; set; }
    public int Bonus { get; set; }
    public bool Error { get; set; }

    /// <summary>Host-formatted values for peers that send or read only Key, Tokens and Error.</summary>
    public Dictionary<string, string> Tokens { get; set; } = new();

    public Dictionary<string, string> GetTokens(Func<string, string> npcName, Func<MeetingPlace, string> placeName,
        Func<int, string> time, Func<Meetup, string> when)
    {
        if (this.Meeting is not { } meeting)
            return this.Tokens;

        return new()
        {
            ["npc"] = npcName(meeting.Npc),
            ["place"] = this.Place is { } place ? placeName(place) : meeting.PlaceId,
            ["time"] = time(meeting.Time),
            ["when"] = when(meeting),
            ["weeks"] = meeting.Streak.ToString(),
            ["bonus"] = this.Bonus.ToString(),
        };
    }
}
