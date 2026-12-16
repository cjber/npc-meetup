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

    /// <summary>Tiles a villager walks in ten game minutes, rounded down for a safe margin.</summary>
    public const int TilesPerTenMinutes = 12;

    /// <summary>Add minutes to a game time, for example 1550 + 20 = 1610.</summary>
    public static int AddMinutes(int time, int minutes)
    {
        int total = ToMinutes(time) + minutes;
        return total / 60 * 100 + total % 60;
    }

    public static int ToMinutes(int time) => time / 100 * 60 + time % 100;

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

    public static bool IsOpen(MeetingPlace place, int time) => time >= place.OpenFrom && time < place.OpenTo;

    /// <summary>Meeting times the player can pick for a place on a day.</summary>
    public static List<int> AvailableTimes(ModConfig config, MeetingPlace place, int daysAhead, int now) =>
        config.TimeOptions
            .Where(t => IsOpen(place, t))
            .Where(t => daysAhead > 0 || MinutesBetween(now, t) >= config.MinLeadMinutes)
            .Distinct()
            .OrderBy(t => t)
            .ToList();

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
        Func<int, bool> isFestivalDay)
    {
        if (config.ExcludedNpcs.Any(n => string.Equals(n, npc, StringComparison.OrdinalIgnoreCase)))
            return AskResult.Excluded;
        if (hearts < config.MinHearts)
            return AskResult.NotEnoughHearts;

        List<Meetup> upcoming = planned.Where(m => !m.Completed && m.Day >= today).ToList();
        if (upcoming.Any(m => string.Equals(m.Npc, npc, StringComparison.OrdinalIgnoreCase)))
            return AskResult.AlreadyPlanned;
        if (upcoming.Count >= config.MaxActiveMeetups)
            return AskResult.TooManyMeetups;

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
        return AskResult.Accepted;
    }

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
