using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NpcMeetup;
using Xunit;

public class ConfigSanitizeTests
{
    private static Dictionary<string, string> Read(string locale) => JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "i18n", locale + ".json")))!;

    [Theory]
    [InlineData("de", "Schön hier: Stadtplatz.")]
    [InlineData("fr", "rendez-vous : Place centrale.")]
    [InlineData("it", "incontro: Piazza del paese.")]
    [InlineData("pt", "encontro: Praça da Cidade.")]
    public void OnTimeGreetingUsesThePlaceAsAStandaloneName(string locale, string expected)
    {
        var translations = Read(locale);
        var square = ModConfig.DefaultPlaces().Single(place => place.Id == "square");
        string name = square.DisplayName(key => translations[key]);
        Assert.Contains(expected, translations["meet.ontime"].Replace("{{place}}", name));
    }

    [Fact]
    public void NewConfigStoresEnglishPlaceNamesAndDisplaysTheSelectedLanguage()
    {
        var english = Read("default");
        var spanish = Read("es");
        var config = JsonSerializer.Deserialize<ModConfig>(JsonSerializer.Serialize(new ModConfig()))!;
        Assert.Equal(6, config.Places.Count);
        foreach (MeetingPlace place in config.Places)
        {
            string key = "place." + place.Id;
            Assert.Equal(english[key], place.Name);
            Assert.Equal(spanish[key], place.DisplayName(k => spanish[k]));
            place.Name = key;
            Assert.Equal(spanish[key], place.DisplayName(k => spanish[k]));
            place.Name = "My spot";
            Assert.Equal("My spot", place.DisplayName(k => spanish[k]));
        }
    }

    [Fact]
    public void DefaultConfigIsLeftUnchanged()
    {
        var config = new ModConfig();
        Assert.False(config.Sanitize());
        Assert.Equal(ModConfig.DefaultTimeOptions(), config.TimeOptions);
        Assert.Equal(ModConfig.DefaultExcludedNpcs(), config.ExcludedNpcs);
        Assert.Equal(ModConfig.DefaultPlaces().Select(p => p.Id), config.Places.Select(p => p.Id));
    }

    [Fact]
    public void OutOfRangeNumbersAreClamped()
    {
        var config = new ModConfig
        {
            MinHearts = -4,
            MaxActiveMeetups = 0,
            MaxDaysAhead = 99,
            MinLeadMinutes = 5000,
            WaitMinutes = 9999,
            FriendshipReward = -10,
            MissedPenalty = 100000,
        };

        Assert.True(config.Sanitize());
        Assert.Equal(0, config.MinHearts);
        Assert.Equal(ModConfig.MinActiveMeetups, config.MaxActiveMeetups);
        Assert.Equal(ModConfig.MaxDaysAheadLimit, config.MaxDaysAhead);
        Assert.Equal(ModConfig.MaxLeadMinutesLimit, config.MinLeadMinutes);
        Assert.Equal(ModConfig.MaxWaitMinutes, config.WaitMinutes);
        Assert.Equal(0, config.FriendshipReward);
        Assert.Equal(ModConfig.MaxFriendshipChange, config.MissedPenalty);
    }

    [Fact]
    public void UpperLimitsAreKept()
    {
        var config = new ModConfig
        {
            MinHearts = ModConfig.MaxHeartsLimit,
            MaxActiveMeetups = ModConfig.MaxActiveMeetupsLimit,
            MaxDaysAhead = ModConfig.MaxDaysAheadLimit,
            MinLeadMinutes = ModConfig.MaxLeadMinutesLimit,
            WaitMinutes = ModConfig.MaxWaitMinutes,
            FriendshipReward = ModConfig.MaxFriendshipChange,
            MissedPenalty = ModConfig.MaxFriendshipChange,
        };

        Assert.False(config.Sanitize());
    }

    [Fact]
    public void AskKeyIsTrimmedAndBlankFallsBackToN()
    {
        var config = new ModConfig { AskKey = "  K  " };
        Assert.True(config.Sanitize());
        Assert.Equal("K", config.AskKey);

        config.AskKey = "   ";
        Assert.True(config.Sanitize());
        Assert.Equal("N", config.AskKey);

        Assert.False(config.Sanitize());
    }

    [Fact]
    public void TimeOptionsDropInvalidAndDuplicateValuesAndAreSorted()
    {
        var config = new ModConfig { TimeOptions = new List<int> { 2000, 1560, 900, 1500, 900, 2400, 1555 } };
        Assert.True(config.Sanitize());
        Assert.Equal(new[] { 900, 1500, 2000 }, config.TimeOptions);
    }

    [Fact]
    public void EmptyTimeOptionsFallBackToTheDefaults()
    {
        var config = new ModConfig { TimeOptions = new List<int> { 1560, 5 } };
        Assert.True(config.Sanitize());
        Assert.Equal(ModConfig.DefaultTimeOptions(), config.TimeOptions);
    }

    [Fact]
    public void ExcludedNpcsAreTrimmedAndDeduplicated()
    {
        var config = new ModConfig { ExcludedNpcs = new List<string> { " Krobus ", "", "krobus", "Dwarf" } };
        Assert.True(config.Sanitize());
        Assert.Equal(new[] { "Krobus", "Dwarf" }, config.ExcludedNpcs);
    }

    [Fact]
    public void BadPlacesAreDroppedAndGoodPlacesAreRepaired()
    {
        var config = new ModConfig
        {
            Places = new List<MeetingPlace>
            {
                null!,
                new() { Id = " ", Name = "nowhere", Location = "Town", X = 1, Y = 1 },
                new() { Id = "cancel", Name = "cancel", Location = "Town", X = 1, Y = 1 },
                new() { Id = "dup", Name = "", Location = " Town ", X = 2, Y = 2, Facing = 9, OpenFrom = 1500, OpenTo = 1200 },
                new() { Id = "DUP", Name = "other", Location = "Town", X = 2, Y = 2 },
                new() { Id = "negative", Name = "bad", Location = "Town", X = -1, Y = 2 },
            },
        };

        Assert.True(config.Sanitize());
        MeetingPlace place = Assert.Single(config.Places);
        Assert.Equal("dup", place.Id);
        Assert.Equal("dup", place.Name);
        Assert.Equal("Town", place.Location);
        Assert.Equal(3, place.Facing);
        Assert.Equal((600, 2400), (place.OpenFrom, place.OpenTo));
    }

    [Fact]
    public void ValidCustomPlaceIsKeptAsIs()
    {
        var place = new MeetingPlace { Id = "pier", Name = "the pier", Location = "Beach", X = 12, Y = 4, Facing = 1, OpenFrom = 900, OpenTo = 2000 };
        var config = new ModConfig { Places = new List<MeetingPlace> { place } };
        Assert.False(config.Sanitize());
        Assert.Same(place, Assert.Single(config.Places));
        Assert.Equal((900, 2000), (place.OpenFrom, place.OpenTo));
    }

    [Fact]
    public void EmptyPlacesFallBackToTheDefaults()
    {
        var config = new ModConfig { Places = new List<MeetingPlace>() };
        Assert.True(config.Sanitize());
        Assert.Equal(ModConfig.DefaultPlaces().Select(p => p.Id), config.Places.Select(p => p.Id));
    }

    [Fact]
    public void NullListsAreReplacedWithDefaults()
    {
        var config = new ModConfig { TimeOptions = null!, ExcludedNpcs = null!, Places = null! };
        Assert.True(config.Sanitize());
        Assert.Equal(ModConfig.DefaultTimeOptions(), config.TimeOptions);
        Assert.Equal(ModConfig.DefaultExcludedNpcs(), config.ExcludedNpcs);
        Assert.Equal(ModConfig.DefaultPlaces().Select(p => p.Id), config.Places.Select(p => p.Id));
    }
}
