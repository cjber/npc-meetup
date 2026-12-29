namespace NpcMeetup;

/// <summary>A HUD note the host sends to farmhands.</summary>
public sealed class MeetupNotice
{
    public string Key { get; set; } = "";
    public Meetup Meeting { get; set; } = new();
    public MeetingPlace? Place { get; set; }
    public int Bonus { get; set; }
    public bool Error { get; set; }
}
