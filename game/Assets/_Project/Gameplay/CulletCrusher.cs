using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletCrusher
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Stop(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Completed }

        // Continuous simulation clock in whole minutes. Infeasible means the
        // finish would lie beyond the last representable simulation minute.
        public static (CargoFit.Verdict Fit, Outcome Status, long? EndMinute) Calculate(
            CargoFit.Feature? declared, long startMinute, long massGrams,
            long gramsPerMinute, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (startMinute < 0 || massGrams <= 0 || gramsPerMinute <= 0 || stops == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Stop>(stops.Count);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Id != stop.Id.Trim() ||
                    !ids.Add(stop.Id) || stop.FromMinute < 0 || stop.ToMinute <= stop.FromMinute)
                    return (fit, Outcome.InvalidData, null);
                ordered.Add(stop);
            }

            ordered.Sort((a, b) =>
            {
                int time = a.FromMinute.CompareTo(b.FromMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long remaining = 1 + (massGrams - 1) / gramsPerMinute;
            long cursor = startMinute;
            foreach (var stop in ordered)
            {
                // Only the uncovered tail of an overlapping stop advances the clock.
                if (stop.ToMinute <= cursor)
                    continue;
                long available = Math.Max(0L, stop.FromMinute - cursor);
                if (remaining <= available)
                    break;
                remaining -= available;
                cursor = stop.ToMinute;
            }

            if (remaining > long.MaxValue - cursor)
                return (fit, Outcome.Infeasible, null);
            return (fit, Outcome.Completed, cursor + remaining);
        }
    }
}
