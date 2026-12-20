using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetShelter
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        // Absolute simulation minutes, [Start, End).
        public readonly struct Interval
        {
            public readonly long Start, End;
            public Interval(long start, long end) => (Start, End) = (start, end);
            internal bool Valid => Start >= 0 && Start < End;
        }

        public readonly struct Ramp
        {
            public readonly string Id;
            public readonly bool Covered;
            public readonly Interval Hours;

            public Ramp(string id, bool covered, Interval hours)
                => (Id, Covered, Hours) = (id, covered, hours);
        }

        public readonly struct Plan
        {
            public readonly string RampId;
            public readonly Interval Unloading;
            public readonly long WaitMinutes;

            internal Plan(string id, Interval unloading, long arrival)
                => (RampId, Unloading, WaitMinutes) = (id, unloading, unloading.Start - arrival);
        }

        public static (Status Status, Plan? Plan) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Ramp> ramps, IReadOnlyList<Interval> rain)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                ramps == null || rain == null)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ramp in ramps)
                if (string.IsNullOrWhiteSpace(ramp.Id) || !ids.Add(ramp.Id) || !ramp.Hours.Valid)
                    return (Status.InvalidData, null);

            var showers = new List<Interval>(rain.Count);
            foreach (var interval in rain)
            {
                if (!interval.Valid) return (Status.InvalidData, null);
                showers.Add(interval);
            }
            showers.Sort((a, b) => a.Start.CompareTo(b.Start));

            Plan? best = null;
            foreach (var ramp in ramps)
            {
                long start = Math.Max(arrival, ramp.Hours.Start);
                if (!ramp.Covered)
                {
                    foreach (var shower in showers)
                    {
                        if (shower.End <= start) continue;
                        if (shower.Start - start >= duration) break;
                        // The remaining dry gap is too short. Skip the entire obstruction.
                        start = shower.End;
                    }
                }

                // Check by subtraction before adding, even after a delay near long.MaxValue.
                if (ramp.Hours.End - start < duration) continue;
                if (!best.HasValue || start < best.Value.Unloading.Start ||
                    (start == best.Value.Unloading.Start &&
                     string.CompareOrdinal(ramp.Id, best.Value.RampId) < 0))
                    best = new Plan(ramp.Id, new Interval(start, start + duration), arrival);
            }
            return best.HasValue ? (Status.Planned, best) : (Status.Infeasible, null);
        }
    }
}
