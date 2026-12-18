using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakRecovery
    {
        public enum Kind { Issue, Return }

        public readonly struct Entry
        {
            public readonly long Minute;
            public readonly Kind Action;
            public readonly string HullId;
            public readonly string GroupId;

            public Entry(long minute, Kind action, string hullId, string groupId)
            {
                Minute = minute;
                Action = action;
                HullId = hullId;
                GroupId = groupId;
            }
        }

        public sealed class Plan
        {
            // Original issue entries, ordered by hull ID.
            public IReadOnlyList<Entry> Active { get; }
            public IReadOnlyList<int> RejectedIndices { get; }

            internal Plan(List<Entry> active, List<int> rejected)
            {
                Active = active.AsReadOnly();
                RejectedIndices = rejected.AsReadOnly();
            }
        }

        // Entries must be chronological. Invalid definitions or references invalidate
        // the scenario. Operational conflicts reject only the offending entry.
        public static (CargoFit.Verdict Status, Plan Plan) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> hullIds,
            IReadOnlyList<string> groupIds, IReadOnlyList<Entry> entries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var hulls = Definitions(hullIds, nameof(hullIds));
            var groups = Definitions(groupIds, nameof(groupIds));
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var active = new SortedDictionary<string, Entry>(StringComparer.Ordinal);
            var rejected = new List<int>();
            int start = 0;
            while (start < entries.Count)
            {
                long minute = entries[start].Minute;
                if (minute < 0 || (start > 0 && minute < entries[start - 1].Minute))
                    throw new ArgumentException("Expected nonnegative chronological minutes.", nameof(entries));

                int end = start;
                while (end < entries.Count && entries[end].Minute == minute)
                {
                    Entry entry = entries[end];
                    if (!hulls.Contains(entry.HullId) || !groups.Contains(entry.GroupId) ||
                        (entry.Action != Kind.Issue && entry.Action != Kind.Return))
                        throw new ArgumentException($"Invalid event at index {end}.", nameof(entries));
                    end++;
                }

                // Occupancy is [issue, return). Preserve input order within each phase.
                Apply(Kind.Return);
                Apply(Kind.Issue);
                start = end;

                void Apply(Kind phase)
                {
                    for (int i = start; i < end; i++)
                    {
                        Entry entry = entries[i];
                        if (entry.Action != phase) continue;
                        bool occupied = active.TryGetValue(entry.HullId, out Entry rental);
                        if (phase == Kind.Issue && !occupied)
                            active.Add(entry.HullId, entry);
                        else if (phase == Kind.Return && occupied && rental.GroupId == entry.GroupId)
                            active.Remove(entry.HullId);
                        else
                            rejected.Add(i);
                    }
                }
            }

            rejected.Sort();
            return (status, new Plan(new List<Entry>(active.Values), rejected));
        }

        private static HashSet<string> Definitions(IReadOnlyList<string> ids, string parameter)
        {
            if (ids == null) throw new ArgumentNullException(parameter);
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    throw new ArgumentException("Expected distinct nonblank IDs.", parameter);
            return known;
        }
    }
}
