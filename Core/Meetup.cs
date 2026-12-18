namespace NpcMeetup;

/// <summary>A planned meeting with a villager, stored in the save.</summary>
public sealed class Meetup
{
    /// <summary>Internal NPC name, for example <c>Clint</c>.</summary>
    public string Npc { get; set; } = "";

    public string PlaceId { get; set; } = "";

    /// <summary>Absolute day number (days since the start of the save).</summary>
    public int Day { get; set; }

    /// <summary>Meeting time in 24h game time, for example 1500.</summary>
    public int Time { get; set; }

    /// <summary>Whether this meetup repeats every week: keeping it plans the same one for next week.</summary>
    public bool Weekly { get; set; }

    /// <summary>Weeks in a row the player has kept this weekly meetup before this one.</summary>
    public int Streak { get; set; }

    /// <summary>Whether the player has met them.</summary>
    public bool Completed { get; set; }
}
