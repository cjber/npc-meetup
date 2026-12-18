using System.Collections.Generic;
using NpcMeetup;
using Xunit;

public class WeeklyMeetupTests
{
    private static readonly ModConfig Config = new();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10)]
    [InlineData(3, 30)]
    [InlineData(5, 50)]
    [InlineData(9, 50)]
    [InlineData(-2, 0)]
    public void StreakRewardGrowsThenStopsAtTheCap(int streak, int expected) =>
        Assert.Equal(expected, MeetupRules.StreakReward(Config, streak));

    [Fact]
    public void StreakRewardFollowsTheConfig()
    {
        var config = new ModConfig { StreakBonus = 25, MaxStreakBonus = 60 };
        Assert.Equal(50, MeetupRules.StreakReward(config, 2));
        Assert.Equal(60, MeetupRules.StreakReward(config, 3));
        Assert.Equal(0, MeetupRules.StreakReward(new ModConfig { StreakBonus = 0 }, 4));
    }

    [Fact]
    public void NextWeeklyKeepsVillagerPlaceAndTimeSevenDaysOn()
    {
        var kept = new Meetup { Npc = "Clint", PlaceId = "saloon", Day = 12, Time = 1500, Weekly = true, Streak = 1, Completed = true };

        Meetup next = MeetupRules.NextWeekly(kept, 2);

        Assert.Equal(("Clint", "saloon", 19, 1500), (next.Npc, next.PlaceId, next.Day, next.Time));
        Assert.True(next.Weekly);
        Assert.Equal(2, next.Streak);
        Assert.False(next.Completed);
    }

    [Theory]
    [InlineData(CancelReason.FestivalDay, true)]
    [InlineData(CancelReason.BadWeather, true)]
    [InlineData(CancelReason.NpcAway, true)]
    [InlineData(CancelReason.PlaceMissing, false)]
    [InlineData(CancelReason.NpcMissing, false)]
    public void ABadDayPassesButAMissingVillagerOrPlaceEndsTheSeries(CancelReason reason, bool survives) =>
        Assert.Equal(survives, MeetupRules.SeriesSurvives(reason));

    [Fact]
    public void WeeklyAndStreakSurviveSaveAndLoad()
    {
        var loaded = new List<Meetup>
        {
            new() { Npc = "Clint", PlaceId = "saloon", Day = 20, Time = 1500, Weekly = true, Streak = 3 },
            new() { Npc = "Emily", PlaceId = "beach", Day = 21, Time = 1500, Weekly = false, Streak = 4 },
            new() { Npc = "Leah", PlaceId = "beach", Day = 22, Time = 1500, Weekly = true, Streak = -2 },
        };

        List<Meetup> cleaned = MeetupRules.CleanLoaded(loaded, 10, Config);

        Assert.Equal((true, 3), (cleaned[0].Weekly, cleaned[0].Streak));
        Assert.Equal((false, 0), (cleaned[1].Weekly, cleaned[1].Streak));
        Assert.Equal((true, 0), (cleaned[2].Weekly, cleaned[2].Streak));
    }

    [Fact]
    public void ANextWeekMeetupBlocksAnotherRequestForTheSameVillager()
    {
        var kept = new Meetup { Npc = "Clint", PlaceId = "saloon", Day = 10, Time = 1500, Weekly = true, Completed = true };
        var planned = new[] { kept, MeetupRules.NextWeekly(kept, 1) };

        AskResult result = MeetupRules.Evaluate(Config, "Clint", 4, planned, "beach", 11, 12, 1200, 600, _ => false);

        Assert.Equal(AskResult.AlreadyPlanned, result);
    }

    [Fact]
    public void StreakSettingsAreClamped()
    {
        var config = new ModConfig { StreakBonus = -5, MaxStreakBonus = 99999 };

        Assert.True(config.Sanitize());
        Assert.Equal(0, config.StreakBonus);
        Assert.Equal(ModConfig.MaxFriendshipChange, config.MaxStreakBonus);
    }
}
