using System.Collections.Generic;
using System.Linq;
using NpcMeetup;
using Xunit;

public class SaveDataTests
{
    private static readonly ModConfig Config = new();

    [Fact]
    public void ValidMeetupsAreKeptAndSortedByDayAndTime()
    {
        var loaded = new List<Meetup>
        {
            new() { Npc = "Abigail", PlaceId = "beach", Day = 12, Time = 1200 },
            new() { Npc = "Clint", PlaceId = "saloon", Day = 10, Time = 1500 },
            new() { Npc = "Emily", PlaceId = "museum", Day = 11, Time = 900 },
        };

        List<Meetup> cleaned = MeetupRules.CleanLoaded(loaded, 10, Config);

        Assert.Equal(new[] { "Clint", "Emily", "Abigail" }, cleaned.Select(m => m.Npc));
        Assert.All(cleaned, m => Assert.False(m.Completed));
    }

    [Fact]
    public void StaleCompletedMalformedAndUnknownPlaceMeetupsAreDropped()
    {
        var loaded = new List<Meetup>
        {
            null!,
            new() { Npc = "Clint", PlaceId = "saloon", Day = 10, Time = 1500, Completed = true },
            new() { Npc = "Emily", PlaceId = "saloon", Day = 9, Time = 1500 },
            new() { Npc = " ", PlaceId = "saloon", Day = 11, Time = 1500 },
            new() { Npc = "Leah", PlaceId = "", Day = 11, Time = 1500 },
            new() { Npc = "Abigail", PlaceId = "moon", Day = 11, Time = 1500 },
            new() { Npc = "Penny", PlaceId = "saloon", Day = 11, Time = 1560 },
            new() { Npc = "Maru", PlaceId = "saloon", Day = 11, Time = 900 },
            new() { Npc = "Harvey", PlaceId = "saloon", Day = 10, Time = 1500 },
        };

        List<Meetup> cleaned = MeetupRules.CleanLoaded(loaded, 10, Config);

        Meetup kept = Assert.Single(cleaned);
        Assert.Equal("Harvey", kept.Npc);
    }

    [Fact]
    public void DuplicatePlansForOneVillagerKeepTheEarliest()
    {
        var loaded = new List<Meetup>
        {
            new() { Npc = "Clint", PlaceId = "beach", Day = 12, Time = 1500 },
            new() { Npc = "clint", PlaceId = "saloon", Day = 11, Time = 1800 },
            new() { Npc = "CLINT", PlaceId = "saloon", Day = 11, Time = 1200 },
        };

        Meetup kept = Assert.Single(MeetupRules.CleanLoaded(loaded, 10, Config));
        Assert.Equal("CLINT", kept.Npc);
        Assert.Equal(11, kept.Day);
        Assert.Equal(1200, kept.Time);
        Assert.Equal("saloon", kept.PlaceId);
    }

    [Fact]
    public void NamesAndPlaceIdsAreTrimmedAndPlacesMatchedIgnoringCase()
    {
        var loaded = new List<Meetup>
        {
            new() { Npc = " Clint ", PlaceId = " SALOON ", Day = 11, Time = 1500 },
        };

        Meetup kept = Assert.Single(MeetupRules.CleanLoaded(loaded, 10, Config));
        Assert.Equal("Clint", kept.Npc);
        Assert.Equal("saloon", kept.PlaceId);
    }

    [Fact]
    public void NullSaveDataReturnsAnEmptyList()
    {
        Assert.Empty(MeetupRules.CleanLoaded(null, 10, Config));
    }
}
