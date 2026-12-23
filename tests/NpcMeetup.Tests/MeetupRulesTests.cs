using System.Collections.Generic;
using System.Linq;
using NpcMeetup;
using Xunit;

public class MeetupRulesTests
{
    private static readonly ModConfig Config = new();

    private static AskResult Ask(
        string npc = "Clint",
        int hearts = 4,
        IEnumerable<Meetup>? planned = null,
        string place = "saloon",
        int today = 10,
        int day = 11,
        int time = 1500,
        int now = 900,
        int festivalDay = -1,
        bool npcAvailable = true) =>
        MeetupRules.Evaluate(Config, npc, hearts, planned ?? new List<Meetup>(), place, today, day, time, now, d => d == festivalDay, npcAvailable);

    [Theory]
    [InlineData(1550, 20, 1610)]
    [InlineData(900, 60, 1000)]
    [InlineData(1500, -60, 1400)]
    [InlineData(1510, -20, 1450)]
    [InlineData(2350, 30, 2420)]
    public void AddMinutesFollowsTheGameClock(int time, int minutes, int expected) =>
        Assert.Equal(expected, MeetupRules.AddMinutes(time, minutes));

    [Fact]
    public void MinutesBetweenHandlesHourBoundaries() => Assert.Equal(70, MeetupRules.MinutesBetween(1350, 1500));

    [Fact]
    public void EndTimeAddsTheWaitAndCapsAtMidnight()
    {
        Assert.Equal(1700, MeetupRules.EndTime(1500, 120));
        Assert.Equal(2400, MeetupRules.EndTime(2300, 120));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(12, 20)]
    [InlineData(13, 30)]
    [InlineData(120, 110)]
    public void TravelMinutesRoundsUpWithSlack(int tiles, int expected) =>
        Assert.Equal(expected, MeetupRules.TravelMinutes(tiles));

    [Fact]
    public void DepartTimeLeavesEnoughTimeToWalk() => Assert.Equal(1350, MeetupRules.DepartTime(1500, 70, 610));

    [Fact]
    public void DepartTimeNeverPrecedesTheEarliestSlot() => Assert.Equal(1310, MeetupRules.DepartTime(1400, 120, 1310));

    [Fact]
    public void EarliestDepartIsTheNextTickTodayOrMorningLater()
    {
        Assert.Equal(1310, MeetupRules.EarliestDepart(true, 1300));
        Assert.Equal(610, MeetupRules.EarliestDepart(false, 1300));
    }

    [Fact]
    public void AcceptsAValidRequest() => Assert.Equal(AskResult.Accepted, Ask());

    [Fact]
    public void ExcludedVillagersDecline() => Assert.Equal(AskResult.Excluded, Ask(npc: "krobus"));

    [Fact]
    public void TooFewHeartsDecline() => Assert.Equal(AskResult.NotEnoughHearts, Ask(hearts: 1));

    [Fact]
    public void OneMeetupPerVillager() =>
        Assert.Equal(AskResult.AlreadyPlanned, Ask(planned: new[] { new Meetup { Npc = "Clint", Day = 12, Time = 900, PlaceId = "beach" } }));

    [Fact]
    public void CompletedOrPastMeetupsDoNotBlock()
    {
        var planned = new[]
        {
            new Meetup { Npc = "Clint", Day = 10, Time = 900, PlaceId = "beach", Completed = true },
            new Meetup { Npc = "Clint", Day = 8, Time = 900, PlaceId = "beach" },
        };
        Assert.Equal(AskResult.Accepted, Ask(planned: planned));
    }

    [Fact]
    public void CapsActiveMeetups()
    {
        var planned = new[] { "Abigail", "Emily", "Leah" }.Select(n => new Meetup { Npc = n, Day = 11, Time = 1200, PlaceId = "beach" });
        Assert.Equal(AskResult.TooManyMeetups, Ask(planned: planned));
    }

    [Fact]
    public void WillingnessNeedsNoPlaceDayOrTime()
    {
        List<Meetup> planned = new() { new Meetup { Npc = "Clint", PlaceId = "saloon", Day = 11, Time = 1500 } };
        Assert.Equal(AskResult.Excluded, MeetupRules.Willingness(Config, "Krobus", 4, planned, 10));
        Assert.Equal(AskResult.NotEnoughHearts, MeetupRules.Willingness(Config, "Emily", 1, planned, 10));
        Assert.Equal(AskResult.AlreadyPlanned, MeetupRules.Willingness(Config, "Clint", 4, planned, 10));
        Assert.Equal(AskResult.Accepted, MeetupRules.Willingness(Config, "Emily", 4, planned, 10));
    }

    [Fact]
    public void UnknownPlaceIsRejected() => Assert.Equal(AskResult.UnknownPlace, Ask(place: "moon"));

    [Fact]
    public void TooFarAheadIsRejected()
    {
        Assert.Equal(AskResult.TooFarAhead, Ask(day: 14));
        Assert.Equal(AskResult.TooFarAhead, Ask(day: 9));
    }

    [Fact]
    public void FestivalDaysAreDeclined() => Assert.Equal(AskResult.FestivalDay, Ask(festivalDay: 11));

    [Fact]
    public void SameDayNeedsLeadTime()
    {
        Assert.Equal(AskResult.TooSoon, Ask(day: 10, time: 1500, now: 1430));
        Assert.Equal(AskResult.Accepted, Ask(day: 10, time: 1500, now: 1400));
    }

    [Fact]
    public void ClosedPlacesAreRejected() => Assert.Equal(AskResult.PlaceClosed, Ask(place: "saloon", time: 900));

    [Fact]
    public void AvailableTimesRespectOpeningHoursAndLeadTime()
    {
        MeetingPlace saloon = Config.Places.Single(p => p.Id == "saloon");
        Assert.Equal(new[] { 1200, 1500, 1800, 2000 }, MeetupRules.AvailableTimes(Config, saloon, 1, 600));
        Assert.Equal(new[] { 1800, 2000 }, MeetupRules.AvailableTimes(Config, saloon, 0, 1410));
    }

    [Fact]
    public void DefaultConfigMatchesTheDocumentedValues()
    {
        Assert.True(Config.Enabled);
        Assert.Equal("N", Config.AskKey);
        Assert.Equal(2, Config.MinHearts);
        Assert.Equal(3, Config.MaxActiveMeetups);
        Assert.Equal(3, Config.MaxDaysAhead);
        Assert.Equal(60, Config.MinLeadMinutes);
        Assert.Equal(120, Config.WaitMinutes);
        Assert.Equal(80, Config.FriendshipReward);
        Assert.Equal(50, Config.MissedPenalty);
        Assert.Equal(new[] { 900, 1200, 1500, 1800, 2000 }, Config.TimeOptions);
        Assert.Equal(new[] { "Krobus", "Dwarf", "Sandy", "Leo" }, Config.ExcludedNpcs);
    }

    [Fact]
    public void DefaultPlacesHaveUniqueIdsAndNames()
    {
        List<MeetingPlace> places = ModConfig.DefaultPlaces();
        Assert.Equal(places.Count, places.Select(p => p.Id).Distinct().Count());
        Assert.All(places, p => Assert.False(string.IsNullOrWhiteSpace(p.Name)));
        Assert.All(places, p => Assert.True(p.X > 0 && p.Y > 0));
        Assert.Equal(new[] { "saloon", "square", "beach", "lake", "forest", "museum" }, places.Select(p => p.Id));
    }

    [Fact]
    public void DefaultPlacesUseTheDocumentedOpeningHours()
    {
        MeetingPlace saloon = Config.Places.Single(p => p.Id == "saloon");
        MeetingPlace museum = Config.Places.Single(p => p.Id == "museum");
        Assert.Equal((1200, 2400), (saloon.OpenFrom, saloon.OpenTo));
        Assert.Equal((800, 1800), (museum.OpenFrom, museum.OpenTo));
        Assert.Equal(new[] { 900, 1200, 1500 }, MeetupRules.AvailableTimes(Config, museum, 1, 600));
    }

    [Fact]
    public void MaxDaysAheadZeroOnlyAllowsToday()
    {
        var config = new ModConfig { MaxDaysAhead = 0 };
        Assert.Equal(AskResult.Accepted, MeetupRules.Evaluate(config, "Clint", 4, new List<Meetup>(), "saloon", 10, 10, 1500, 900, _ => false));
        Assert.Equal(AskResult.TooFarAhead, MeetupRules.Evaluate(config, "Clint", 4, new List<Meetup>(), "saloon", 10, 11, 1500, 900, _ => false));
    }

    [Fact]
    public void ThirdDayAheadIsAccepted()
    {
        Assert.Equal(AskResult.Accepted, Ask(day: 13));
        Assert.Equal(AskResult.TooFarAhead, Ask(day: 14));
    }

    [Fact]
    public void MeetingWindowOpensAnHourEarlyAndClosesAfterTheWait()
    {
        var m = new Meetup { Npc = "Clint", Day = 10, Time = 1500 };
        Assert.False(MeetupRules.InMeetingWindow(m, 10, 1350, 120));
        Assert.True(MeetupRules.InMeetingWindow(m, 10, 1400, 120));
        Assert.True(MeetupRules.InMeetingWindow(m, 10, 1650, 120));
        Assert.False(MeetupRules.InMeetingWindow(m, 10, 1700, 120));
        Assert.False(MeetupRules.InMeetingWindow(m, 11, 1500, 120));
    }

    [Fact]
    public void UnavailableVillagerIsTurnedDown() => Assert.Equal(AskResult.Unavailable, Ask(npcAvailable: false));

    [Fact]
    public void AvailableDaysSkipFestivalDaysAndDaysWithNoTimes()
    {
        MeetingPlace saloon = Config.Places.Single(p => p.Id == "saloon");
        Assert.Equal(new[] { 0, 2, 3 }, MeetupRules.AvailableDays(Config, saloon, 10, 900, d => d == 11));
        Assert.Equal(new[] { 1, 2, 3 }, MeetupRules.AvailableDays(Config, saloon, 10, 2100, d => false));
    }

    [Fact]
    public void AvailableDaysRespectMaxDaysAhead()
    {
        var config = new ModConfig { MaxDaysAhead = 1 };
        MeetingPlace saloon = config.Places.Single(p => p.Id == "saloon");
        Assert.Equal(new[] { 1 }, MeetupRules.AvailableDays(config, saloon, 10, 900, d => d == 10));
    }

    [Theory]
    [InlineData(false, true, false, false, CancelReason.PlaceMissing)]
    [InlineData(true, false, false, false, CancelReason.NpcMissing)]
    [InlineData(true, true, true, false, CancelReason.FestivalDay)]
    [InlineData(true, true, false, true, CancelReason.NpcAway)]
    [InlineData(true, true, false, false, CancelReason.None)]
    public void CancelReasonCoversTheReasonsAMeetupCannotGoAhead(bool placeExists, bool npcExists, bool festival, bool away, CancelReason expected) =>
        Assert.Equal(expected, MeetupRules.CancelReasonFor(placeExists, npcExists, festival, away));

    [Fact]
    public void CancelReasonPrefersAMissingPlaceOverOtherProblems() =>
        Assert.Equal(CancelReason.PlaceMissing, MeetupRules.CancelReasonFor(false, false, true, true));

    private static readonly ScheduleStop Home = new(0, "Blacksmith", 3, 15);
    private static readonly List<ScheduleStop> ClintDay = new()
    {
        new(900, "Blacksmith", 3, 13),
        new(1300, "Town", 20, 80),
        new(1600, "Saloon", 40, 18),
        new(2100, "Blacksmith", 10, 5),
    };

    [Fact]
    public void PositionAtUsesTheLatestStartedStop()
    {
        Assert.Equal(Home, MeetupRules.PositionAt(ClintDay, Home, 800));
        Assert.Equal(ClintDay[1], MeetupRules.PositionAt(ClintDay, Home, 1300));
        Assert.Equal(ClintDay[1], MeetupRules.PositionAt(ClintDay, Home, 1559));
    }

    [Fact]
    public void PlanDropsCoveredStopsAndResumesTheDay()
    {
        SchedulePlan plan = MeetupRules.Plan(ClintDay, Home, 1300, 1700);
        Assert.Equal(new[] { 1300, 1600 }, plan.RemoveTimes);
        Assert.Equal(ClintDay[0], plan.DepartFrom);
        Assert.Equal(ClintDay[2], plan.ReturnTo);
    }

    [Fact]
    public void PlanReplacesAStopAtTheEndTime()
    {
        SchedulePlan plan = MeetupRules.Plan(ClintDay, Home, 1400, 1600);
        Assert.Equal(new[] { 1600 }, plan.RemoveTimes);
        Assert.Equal(ClintDay[1], plan.DepartFrom);
        Assert.Equal(ClintDay[2], plan.ReturnTo);
    }

    [Fact]
    public void PlanWithNoScheduleStartsAndEndsAtHome()
    {
        SchedulePlan plan = MeetupRules.Plan(new List<ScheduleStop>(), Home, 900, 1100);
        Assert.Empty(plan.RemoveTimes);
        Assert.Equal(Home, plan.DepartFrom);
        Assert.Equal(Home, plan.ReturnTo);
    }

    [Fact]
    public void OverlappingMeetupsAtOnePlaceGetSeparateTiles()
    {
        HashSet<(int, int)> taken = new();
        for (int i = 0; i < 3; i++)
            Assert.True(taken.Add(MeetupRules.FreeSpot(28, 67, t => !taken.Contains(t))));

        Assert.True(MeetupRules.Overlaps(1200, 1400, 120));
        Assert.False(MeetupRules.Overlaps(1200, 1500, 120));
        // The later villager is at the spot before the earlier one has left.
        Assert.True(MeetupRules.Overlaps(1800, 2000, 90));
    }
}
