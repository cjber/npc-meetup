using System.Collections.Generic;
using NpcMeetup;
using Xunit;

public class ScheduleOverlayTests
{
    [Fact]
    public void RestoreRemovesAddedEntriesAndPutsOriginalsBack()
    {
        var schedule = new Dictionary<int, string>
        {
            [900] = "home",
            [1300] = "town",
            [1600] = "saloon",
            [2100] = "home",
        };
        var overlay = new ScheduleOverlay<string>();
        overlay.Record(schedule, new[] { 1300, 1600 }, new[] { 1200, 1700 });

        schedule.Remove(1300);
        schedule.Remove(1600);
        schedule[1200] = "meet";
        schedule[1700] = "back";

        Assert.True(overlay.Restore(schedule));
        Assert.Equal(4, schedule.Count);
        Assert.Equal("home", schedule[900]);
        Assert.Equal("town", schedule[1300]);
        Assert.Equal("saloon", schedule[1600]);
        Assert.Equal("home", schedule[2100]);
        Assert.False(schedule.ContainsKey(1200));
        Assert.False(schedule.ContainsKey(1700));
    }

    [Fact]
    public void RestoreKeepsAnOriginalEntryWhenAnAddedTimeReusesItsTime()
    {
        var schedule = new Dictionary<int, string> { [1300] = "town" };
        var overlay = new ScheduleOverlay<string>();
        overlay.Record(schedule, new[] { 1300 }, new[] { 1300, 1600 });

        schedule[1300] = "meet";
        schedule[1600] = "back";

        Assert.True(overlay.Restore(schedule));
        Assert.Equal("town", schedule[1300]);
        Assert.False(schedule.ContainsKey(1600));
    }

    [Fact]
    public void RestoreWithoutRecordedEntriesDoesNothing()
    {
        var schedule = new Dictionary<int, string> { [900] = "home" };
        var overlay = new ScheduleOverlay<string>();
        Assert.False(overlay.Restore(schedule));
        Assert.Equal("home", schedule[900]);
    }

    [Fact]
    public void RestoreOnlyAppliesOnce()
    {
        var schedule = new Dictionary<int, string> { [900] = "home" };
        var overlay = new ScheduleOverlay<string>();
        overlay.Record(schedule, new[] { 900 }, new[] { 1000 });
        schedule[1000] = "meet";

        Assert.True(overlay.Restore(schedule));
        Assert.False(overlay.Restore(schedule));
        Assert.Equal("home", schedule[900]);
    }
}
