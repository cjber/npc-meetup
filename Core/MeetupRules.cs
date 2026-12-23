using System;
using System.Collections.Generic;
using System.Linq;

namespace NpcMeetup;

/// <summary>Why a villager agreed to or turned down a meetup.</summary>
public enum AskResult
{
    Accepted,
    Excluded,
    NotEnoughHearts,
    AlreadyPlanned,
    TooManyMeetups,
    FestivalDay,
    TooFarAhead,
    TooSoon,
    PlaceClosed,
    UnknownPlace,
    Unavailable,
    BadWeather,
}

/// <summary>Why a meetup could not go ahead on its day.</summary>
public enum CancelReason
{
    None,
    PlaceMissing,
    NpcMissing,
    FestivalDay,
    NpcAway,
    BadWeather,
}

/// <summary>A stop in a villager's day: from <see cref="Time"/> they head to the tile.</summary>
public readonly record struct ScheduleStop(int Time, string Location, int X, int Y);

/// <summary>How to fit a meetup into a villager's day.</summary>
/// <param name="RemoveTimes">Original schedule entries to drop: they fall inside the meetup.</param>
/// <param name="DepartFrom">Where the villager is when they set off for the meetup.</param>
/// <param name="ReturnTo">Where they head after the meetup, with the original entry time it came from (0 for their start position).</param>
public sealed record SchedulePlan(IReadOnlyList<int> RemoveTimes, ScheduleStop DepartFrom, ScheduleStop ReturnTo);

/// <summary>Game-independent meetup rules. Times use the game's 24h clock (600 to 2600).</summary>
public static class MeetupRules
{
    public const int DayStart = 600;
    public const int LatestEnd = 2400;

    /// <summary>Days between the meetups of a weekly series.</summary>
    public const int WeekDays = 7;

    /// <summary>Extra friendship for keeping a weekly meetup <paramref name="streak"/> weeks in a row, capped.</summary>
    public static int StreakReward(ModConfig config, int streak) =>
        Math.Min(Math.Max(0, streak) * config.StreakBonus, config.MaxStreakBonus);

    /// <summary>The next meetup of a weekly series: same villager, place and time, seven days on.</summary>
    public static Meetup NextWeekly(Meetup meetup, int streak) => new()
    {
        Npc = meetup.Npc,
        PlaceId = meetup.PlaceId,
        Day = meetup.Day + WeekDays,
        Time = meetup.Time,
        Weekly = true,
        Streak = Math.Max(0, streak),
    };

    /// <summary>Whether a meetup that could not go ahead still leaves its weekly series standing: a bad day passes, a missing villager or place ends it.</summary>
    public static bool SeriesSurvives(CancelReason reason) =>
        reason is CancelReason.FestivalDay or CancelReason.BadWeather or CancelReason.NpcAway;

    /// <summary>Tiles a villager walks in ten game minutes, rounded down for a safe margin.</summary>
    public const int TilesPerTenMinutes = 12;

    /// <summary>Add minutes to a game time, for example 1550 + 20 = 1610.</summary>
    public static int AddMinutes(int time, int minutes)
    {
        int total = ToMinutes(time) + minutes;
        return total / 60 * 100 + total % 60;
    }

    public static int ToMinutes(int time) => time / 100 * 60 + time % 100;

    /// <summary>Whether a time is on the game's ten-minute clock between <paramref name="min"/> and <paramref name="max"/> inclusive.</summary>
    public static bool IsValidClock(int time, int min, int max) =>
        time >= min && time <= max && time % 100 < 60 && time % 10 == 0;

    public static bool IsValidMeetingTime(int time) =>
        IsValidClock(time, ModConfig.FirstMeetingTime, ModConfig.LastMeetingTime);

    /// <summary>Minutes from <paramref name="from"/> until <paramref name="to"/> (negative if earlier).</summary>
    public static int MinutesBetween(int from, int to) => ToMinutes(to) - ToMinutes(from);

    /// <summary>When the villager stops waiting.</summary>
    public static int EndTime(int meetTime, int waitMinutes) =>
        Math.Min(AddMinutes(meetTime, Math.Max(10, waitMinutes)), LatestEnd);

    /// <summary>Game minutes needed to walk a route, rounded up to the ten-minute clock plus one tick of slack.</summary>
    public static int TravelMinutes(int routeTiles)
    {
        int ticks = (Math.Max(0, routeTiles) + TilesPerTenMinutes - 1) / TilesPerTenMinutes;
        return (ticks + 1) * 10;
    }

    /// <summary>When to set off so a walk of <paramref name="travelMinutes"/> arrives by the meeting time, never before <paramref name="earliest"/>.</summary>
    public static int DepartTime(int meetTime, int travelMinutes, int earliest)
    {
        int depart = AddMinutes(meetTime, -travelMinutes);
        depart -= depart % 10;
        return Math.Max(depart, earliest);
    }

    /// <summary>The first schedule slot the game can still run: the next ten-minute tick today, or the start of a later day.</summary>
    public static int EarliestDepart(bool isToday, int now) => isToday ? AddMinutes(now, 10) : DayStart + 10;

    /// <summary>Whether two villagers meeting at these times could be at the spot together; one can arrive up to an hour early.</summary>
    public static bool Overlaps(int first, int second, int waitMinutes) =>
        AddMinutes(first, -60) < EndTime(second, waitMinutes) && AddMinutes(second, -60) < EndTime(first, waitMinutes);

    private static readonly (int X, int Y)[] SpotOffsets = { (0, 0), (1, 0), (-1, 0), (2, 0), (-2, 0), (0, 1), (1, 1), (-1, 1) };

    /// <summary>The first free tile at or beside a meeting spot, or the spot itself when none is.</summary>
    public static (int X, int Y) FreeSpot(int x, int y, Func<(int X, int Y), bool> isFree) =>
        SpotOffsets.Select(o => (X: x + o.X, Y: y + o.Y)).Where(isFree).DefaultIfEmpty((x, y)).First();

    public static bool IsOpen(MeetingPlace place, int time) => time >= place.OpenFrom && time < place.OpenTo;

    /// <summary>Meeting times the player can pick for a place on a day.</summary>
    public static List<int> AvailableTimes(ModConfig config, MeetingPlace place, int daysAhead, int now) =>
        config.TimeOptions
            .Where(t => IsOpen(place, t))
            .Where(t => daysAhead > 0 || MinutesBetween(now, t) >= config.MinLeadMinutes)
            .Distinct()
            .OrderBy(t => t)
            .ToList();

    /// <summary>Day offsets from today that have a meeting time and are not festival days.</summary>
    public static List<int> AvailableDays(ModConfig config, MeetingPlace place, int today, int now, Func<int, bool> isFestivalDay, Func<int, bool>? isBadWeatherDay = null)
    {
        List<int> days = new();
        for (int offset = 0; offset <= config.MaxDaysAhead; offset++)
        {
            if (isFestivalDay(today + offset))
                continue;
            if (BlockedByWeather(config, place, isBadWeatherDay?.Invoke(today + offset) ?? false))
                continue;
            if (AvailableTimes(config, place, offset, now).Count == 0)
                continue;
            days.Add(offset);
        }
        return days;
    }

    /// <summary>Whether bad weather rules out this place: only outdoor places, and only when the setting is on.</summary>
    public static bool BlockedByWeather(ModConfig config, MeetingPlace place, bool badWeather) =>
        config.AvoidBadWeather && place.Outdoors == true && badWeather;

    /// <summary>Why a planned meetup cannot go ahead on its day.</summary>
    public static CancelReason CancelReasonFor(bool placeExists, bool npcExists, bool festivalDay, bool npcAway, bool weatherBlocks = false)
    {
        if (!placeExists)
            return CancelReason.PlaceMissing;
        if (!npcExists)
            return CancelReason.NpcMissing;
        if (festivalDay)
            return CancelReason.FestivalDay;
        if (weatherBlocks)
            return CancelReason.BadWeather;
        if (npcAway)
            return CancelReason.NpcAway;
        return CancelReason.None;
    }

    /// <summary>Why a villager turns down any meetup right now, or <see cref="AskResult.Accepted"/> when the place, day and time decide it.</summary>
    public static AskResult Willingness(ModConfig config, string npc, int hearts, IEnumerable<Meetup> planned, int today)
    {
        if (config.ExcludedNpcs.Any(n => string.Equals(n, npc, StringComparison.OrdinalIgnoreCase)))
            return AskResult.Excluded;
        if (hearts < config.MinHearts)
            return AskResult.NotEnoughHearts;

        List<Meetup> upcoming = Upcoming(planned, today);
        if (upcoming.Any(m => string.Equals(m.Npc, npc, StringComparison.OrdinalIgnoreCase)))
            return AskResult.AlreadyPlanned;
        return upcoming.Count >= config.MaxActiveMeetups ? AskResult.TooManyMeetups : AskResult.Accepted;
    }

    /// <summary>Decide whether a villager agrees to meet.</summary>
    public static AskResult Evaluate(
        ModConfig config,
        string npc,
        int hearts,
        IEnumerable<Meetup> planned,
        string placeId,
        int today,
        int day,
        int time,
        int now,
        Func<int, bool> isFestivalDay,
        bool npcAvailable = true,
        bool badWeather = false)
    {
        AskResult willing = Willingness(config, npc, hearts, planned, today);
        if (willing != AskResult.Accepted)
            return willing;

        MeetingPlace? place = config.Places.FirstOrDefault(p => p.Id == placeId);
        if (place == null)
            return AskResult.UnknownPlace;
        if (day < today || day - today > config.MaxDaysAhead)
            return AskResult.TooFarAhead;
        if (isFestivalDay(day))
            return AskResult.FestivalDay;
        if (day == today && MinutesBetween(now, time) < config.MinLeadMinutes)
            return AskResult.TooSoon;
        if (!IsOpen(place, time))
            return AskResult.PlaceClosed;
        if (BlockedByWeather(config, place, badWeather))
            return AskResult.BadWeather;
        if (!npcAvailable)
            return AskResult.Unavailable;
        return AskResult.Accepted;
    }

    /// <summary>Check saved meetups on load: drop stale, malformed or duplicate entries and keep active ones in day order.</summary>
    public static List<Meetup> CleanLoaded(IEnumerable<Meetup>? loaded, int today, ModConfig config)
    {
        if (loaded == null)
            return new();

        List<Meetup> candidates = new();
        foreach (Meetup? item in loaded)
        {
            if (item == null || item.Completed || item.Day < today)
                continue;
            string npc = (item.Npc ?? "").Trim();
            string placeId = (item.PlaceId ?? "").Trim();
            if (npc.Length == 0 || placeId.Length == 0 || !IsValidMeetingTime(item.Time))
                continue;
            MeetingPlace? place = config.Places.FirstOrDefault(p => string.Equals(p.Id, placeId, StringComparison.OrdinalIgnoreCase));
            if (place == null || !IsOpen(place, item.Time))
                continue;
            candidates.Add(new Meetup { Npc = npc, PlaceId = place.Id, Day = item.Day, Time = item.Time, Weekly = item.Weekly, Streak = item.Weekly ? Math.Max(0, item.Streak) : 0 });
        }

        List<Meetup> cleaned = new();
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (Meetup meetup in candidates.OrderBy(m => m.Day).ThenBy(m => m.Time).ThenBy(m => m.Npc, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(meetup.Npc))
                cleaned.Add(meetup);
        }
        return cleaned;
    }

    /// <summary>Active meetups from today onwards, in day and time order.</summary>
    public static List<Meetup> Upcoming(IEnumerable<Meetup>? planned, int today) =>
        (planned ?? Enumerable.Empty<Meetup>())
            .Where(m => m != null && !m.Completed && m.Day >= today)
            .OrderBy(m => m.Day)
            .ThenBy(m => m.Time)
            .ThenBy(m => m.Npc, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Whether talking to the villager now counts as meeting them: from an hour before the meeting until they stop waiting.</summary>
    public static bool InMeetingWindow(Meetup meetup, int today, int now, int waitMinutes) =>
        meetup.Day == today
        && !meetup.Completed
        && now >= AddMinutes(meetup.Time, -60)
        && now < EndTime(meetup.Time, waitMinutes);

    /// <summary>Where the villager is, per their schedule, once every stop that starts at or before <paramref name="time"/> has begun.</summary>
    public static ScheduleStop PositionAt(IReadOnlyList<ScheduleStop> stops, ScheduleStop start, int time)
    {
        ScheduleStop at = start;
        foreach (ScheduleStop stop in stops.OrderBy(s => s.Time))
        {
            if (stop.Time > time)
                break;
            at = stop;
        }
        return at;
    }

    /// <summary>Fit a meetup into a schedule: drop the stops it covers, leave from where they would be, then pick up the day where it would have been.</summary>
    public static SchedulePlan Plan(IReadOnlyList<ScheduleStop> stops, ScheduleStop start, int depart, int meetEnd)
    {
        List<int> remove = stops.Where(s => s.Time >= depart && s.Time <= meetEnd).Select(s => s.Time).OrderBy(t => t).ToList();
        ScheduleStop from = PositionAt(stops, start, AddMinutes(depart, -1));
        ScheduleStop back = PositionAt(stops, start, meetEnd);
        return new SchedulePlan(remove, from, back);
    }
}
