using System.Collections.Generic;

namespace NpcMeetup;

/// <summary>A HUD note the host sends to farmhands.</summary>
public sealed class MeetupNotice
{
    public string Key { get; set; } = "";
    public Dictionary<string, string> Tokens { get; set; } = new();
    public bool Error { get; set; }
}
