using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkCrew
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Shift
        {
            public readonly string Id, PersonId;
            public readonly long From, To;

            public Shift(string id, string personId, long from, long to)
            {
                Id = id;
                PersonId = personId;
                From = from;
                To = to;
            }
        }

        public readonly struct Plan
        {
            public readonly long Start, End, WaitMinutes;

            internal Plan(long start, long duration, long arrival)
            {
                Start = start;
                End = checked(start + duration);
                WaitMinutes = start - arrival;
            }
        }

        // All times are absolute simulation minutes. Shifts cover [From, To).
        public static (Status Status, Plan? Plan) Find(CargoFit.Feature? declared,
            long arrival, long duration, int requiredPeople, IReadOnlyList<Shift> shifts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration ||
                requiredPeople <= 0 || shifts == null)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new SortedDictionary<long, List<(string Person, int Delta)>>();
            foreach (var shift in shifts)
            {
                if (string.IsNullOrWhiteSpace(shift.Id) || !ids.Add(shift.Id) ||
                    string.IsNullOrWhiteSpace(shift.PersonId) ||
                    shift.From < 0 || shift.To <= shift.From)
                    return (Status.InvalidData, null);

                if (shift.To <= arrival) continue;
                Add(Math.Max(shift.From, arrival), shift.PersonId, 1);
                Add(shift.To, shift.PersonId, -1);
            }

            var active = new Dictionary<string, int>(StringComparer.Ordinal);
            long? start = null;
            foreach (var boundary in events)
            {
                // Coverage up to this boundary suffices even if everyone leaves now.
                if (start.HasValue && boundary.Key - start.Value >= duration)
                    return (Status.Planned, new Plan(start.Value, duration, arrival));

                foreach (var change in boundary.Value)
                {
                    active.TryGetValue(change.Person, out int count);
                    count += change.Delta;
                    if (count == 0) active.Remove(change.Person);
                    else active[change.Person] = count;
                }

                // Only the net staffing after all simultaneous handovers matters.
                if (active.Count < requiredPeople) start = null;
                else if (!start.HasValue) start = boundary.Key;
            }
            return (Status.Infeasible, null);

            void Add(long minute, string person, int delta)
            {
                if (!events.TryGetValue(minute, out var changes))
                    events.Add(minute, changes = new List<(string, int)>());
                changes.Add((person, delta));
            }
        }
    }
}
