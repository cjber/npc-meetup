using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NpcMeetup;
using Xunit;

public class MultiplayerStateTests
{
    [Fact]
    public void NoticeIncludesHostTokensAndCanBeTranslatedByTheFarmhand()
    {
        var notice = new MeetupNotice
        {
            Key = "hud.reminder",
            Meeting = new Meetup { Npc = "Leah", PlaceId = "beach", Time = 1200, Streak = 3 },
            Place = ModConfig.DefaultPlaces().Single(p => p.Id == "beach"),
            Bonus = 20,
        };
        notice.Tokens = notice.GetTokens(n => n, p => p.Name, _ => "12 PM", _ => "today at 12 PM");
        string json = JsonSerializer.Serialize(notice);
        using var message = JsonDocument.Parse(json);
        var tokens = message.RootElement.GetProperty("Tokens");
        Assert.Equal("Leah", tokens.GetProperty("npc").GetString());
        Assert.Equal("the beach", tokens.GetProperty("place").GetString());
        Assert.Equal("12 PM", tokens.GetProperty("time").GetString());
        Assert.Equal("today at 12 PM", tokens.GetProperty("when").GetString());
        Assert.Equal("3", tokens.GetProperty("weeks").GetString());
        Assert.Equal("20", tokens.GetProperty("bonus").GetString());

        var received = JsonSerializer.Deserialize<MeetupNotice>(json)!;
        var local = received.GetTokens(n => n, _ => "la Playa Pelícano", _ => "12:00", _ => "hoy a las 12:00");
        Assert.Equal("la Playa Pelícano", local["place"]);
        Assert.Equal("12:00", local["time"]);
        Assert.Equal("hoy a las 12:00", local["when"]);
    }

    [Fact]
    public void NoticeFromHostWithoutMeetingDataUsesItsTokens()
    {
        string json = JsonSerializer.Serialize(new { Key = "hud.waiting", Tokens = new { npc = "Leah", place = "the beach" }, Error = false });
        var received = JsonSerializer.Deserialize<MeetupNotice>(json)!;
        var tokens = received.GetTokens(n => n, p => p.Name, t => t.ToString(), m => m.Day.ToString());
        Assert.Equal("Leah", tokens["npc"]);
        Assert.Equal("the beach", tokens["place"]);
    }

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
