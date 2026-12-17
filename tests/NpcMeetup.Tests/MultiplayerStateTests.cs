using System.Collections.Generic;
using System.Linq;
using NpcMeetup;
using Xunit;

public class MultiplayerStateTests
{
    [Fact]
    public void SyncedStateKeepsActiveMeetupsInDayAndTimeOrder()
    {
        var planned = new List<Meetup>
        {
            new() { Npc = "Abigail", PlaceId = "beach", Day = 12, Time = 1200 },
            new() { Npc = "Clint", PlaceId = "saloon", Day = 10, Time = 1500, Completed = true },
            new() { Npc = "Emily", PlaceId = "museum", Day = 9, Time = 900 },
            new() { Npc = "Leah", PlaceId = "saloon", Day = 11, Time = 1800 },
            new() { Npc = "Penny", PlaceId = "saloon", Day = 11, Time = 1200 },
        };

        List<Meetup> state = MeetupRules.Upcoming(planned, 10);

        Assert.Equal(new[] { "Penny", "Leah", "Abigail" }, state.Select(m => m.Npc));
        Assert.All(state, m => Assert.False(m.Completed));
    }

    [Fact]
    public void SyncedStateHandlesNoPlans()
    {
        Assert.Empty(MeetupRules.Upcoming(null, 10));
        Assert.Empty(MeetupRules.Upcoming(new List<Meetup>(), 10));
    }
}
