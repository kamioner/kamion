using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainPit
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSlot, Found }

        public readonly struct Station
        {
            public readonly string Id;
            public readonly string Direction;
            public readonly IReadOnlyList<(long Start, long End)> Reservations;

            public Station(string id, string direction, params (long Start, long End)[] reservations)
            {
                Id = id;
                Direction = direction;
                Reservations = reservations;
            }
        }

        // All times are non-negative simulation minutes. Intervals are [start, end).
        // Direction codes come from the caller. Only Found carries a slot.
        public static (Outcome Status, string StationId, long? Start, long? End, long? WaitMinutes) Find(
            CargoFit.Feature? declared, string direction, long arrival, long closing,
            long duration, IReadOnlyList<Station> stations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null, null);

            var invalid = (Outcome.InvalidInput, (string)null, (long?)null, (long?)null, (long?)null);
            if (stations == null || string.IsNullOrWhiteSpace(direction) ||
                arrival < 0 || closing < arrival || duration <= 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestStart = closing;
            foreach (var station in stations)
            {
                if (string.IsNullOrWhiteSpace(station.Id) || !ids.Add(station.Id) ||
                    string.IsNullOrWhiteSpace(station.Direction) || station.Reservations == null)
                    return invalid;
                foreach (var interval in station.Reservations)
                    if (interval.Start < 0 || interval.End <= interval.Start)
                        return invalid;

                if (station.Direction != direction) continue;
                var busy = new List<(long Start, long End)>(station.Reservations);
                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = arrival;
                foreach (var interval in busy)
                {
                    if (interval.Start - start >= duration) break;
                    start = Math.Max(start, interval.End);
                }

                // Compare by subtraction before adding duration, even near long.MaxValue.
                if (closing - start < duration) continue;
                if (start < bestStart || (start == bestStart && string.CompareOrdinal(station.Id, bestId) < 0))
                {
                    bestId = station.Id;
                    bestStart = start;
                }
            }

            if (bestId == null) return (Outcome.NoSlot, null, null, null, null);
            return (Outcome.Found, bestId, bestStart, checked(bestStart + duration), bestStart - arrival);
        }
    }
}
