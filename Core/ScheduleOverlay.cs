using System.Collections.Generic;
using System.Linq;

namespace NpcMeetup;

/// <summary>Remembers the schedule entries a change replaced so cancelling can put the day back.</summary>
public sealed class ScheduleOverlay<T>
{
    private readonly Dictionary<int, T> original = new();
    private readonly HashSet<int> added = new();

    /// <summary>Record the entries a change removes at <paramref name="removedTimes"/> and adds at <paramref name="addedTimes"/>.</summary>
    public void Record(IReadOnlyDictionary<int, T> schedule, IEnumerable<int> removedTimes, IEnumerable<int> addedTimes)
    {
        foreach (int time in removedTimes.Distinct())
        {
            if (this.original.ContainsKey(time))
                continue;
            if (schedule.TryGetValue(time, out T? value) && value is not null)
                this.original[time] = value;
        }
        foreach (int time in addedTimes)
        {
            if (!this.original.ContainsKey(time))
                this.added.Add(time);
        }
    }

    /// <summary>Put the original entries back and remove the added ones. Returns false if nothing was recorded.</summary>
    public bool Restore(IDictionary<int, T> schedule)
    {
        if (this.original.Count == 0 && this.added.Count == 0)
            return false;
        foreach (int time in this.added)
            schedule.Remove(time);
        foreach (KeyValuePair<int, T> entry in this.original)
            schedule[entry.Key] = entry.Value;
        this.original.Clear();
        this.added.Clear();
        return true;
    }
}
