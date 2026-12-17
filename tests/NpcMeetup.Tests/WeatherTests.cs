using System.Collections.Generic;
using System.Linq;
using NpcMeetup;
using Xunit;

public class WeatherTests
{
    private static MeetingPlace Place(ModConfig config, string id) => config.Places.Single(p => p.Id == id);

    [Fact]
    public void OnlyTheOutdoorDefaultPlacesAreMarkedOutdoors()
    {
        var config = new ModConfig();
        Assert.Equal(new[] { "beach", "forest", "lake", "square" }, config.Places.Where(p => p.Outdoors == true).Select(p => p.Id).OrderBy(i => i));
    }

    [Fact]
    public void ConfigWrittenBeforeTheSettingKeepsDefaultPlacesOutdoor()
    {
        var config = new ModConfig();
        foreach (MeetingPlace place in config.Places)
            place.Outdoors = null;
        config.Places.Add(new MeetingPlace { Id = "porch", Name = "the porch", Location = "Farm", X = 1, Y = 1 });

        config.Sanitize();
        Assert.Equal(new[] { "beach", "forest", "lake", "square" }, config.Places.Where(p => p.Outdoors == true).Select(p => p.Id).OrderBy(i => i));
        Assert.False(config.Places.Single(p => p.Id == "porch").Outdoors);
    }

    [Fact]
    public void BadWeatherTurnsDownAnOutdoorPlace() =>
        Assert.Equal(AskResult.BadWeather, MeetupRules.Evaluate(new ModConfig(), "Clint", 4, new List<Meetup>(), "beach", 10, 11, 1500, 900, _ => false, true, badWeather: true));

    [Fact]
    public void BadWeatherDoesNotAffectAnIndoorPlace() =>
        Assert.Equal(AskResult.Accepted, MeetupRules.Evaluate(new ModConfig(), "Clint", 4, new List<Meetup>(), "saloon", 10, 11, 1500, 900, _ => false, true, badWeather: true));

    [Fact]
    public void TurningTheSettingOffAllowsOutdoorMeetupsInBadWeather()
    {
        var config = new ModConfig { AvoidBadWeather = false };
        Assert.Equal(AskResult.Accepted, MeetupRules.Evaluate(config, "Clint", 4, new List<Meetup>(), "beach", 10, 11, 1500, 900, _ => false, true, badWeather: true));
    }

    [Fact]
    public void DayMenuLeavesOutBadWeatherDaysForOutdoorPlacesOnly()
    {
        var config = new ModConfig();
        Assert.Equal(new[] { 0, 2, 3 }, MeetupRules.AvailableDays(config, Place(config, "beach"), 10, 900, _ => false, d => d == 11));
        Assert.Equal(new[] { 0, 1, 2, 3 }, MeetupRules.AvailableDays(config, Place(config, "saloon"), 10, 900, _ => false, d => d == 11));
    }

    [Fact]
    public void BadWeatherCancelsAnOutdoorMeetupButRanksBelowAFestival()
    {
        Assert.Equal(CancelReason.BadWeather, MeetupRules.CancelReasonFor(true, true, false, false, weatherBlocks: true));
        Assert.Equal(CancelReason.FestivalDay, MeetupRules.CancelReasonFor(true, true, true, false, weatherBlocks: true));
    }
}
