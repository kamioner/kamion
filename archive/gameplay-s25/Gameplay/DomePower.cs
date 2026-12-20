using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomePower
    {
        // Each ID identifies one scheduled run, in continuous simulation minutes.
        public readonly struct Run
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute, Watts;

            public Run(string id, long fromMinute, long toMinute, long watts)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Watts = watts;
            }
        }

        public readonly struct Result
        {
            public readonly long PeakWatts;
            public readonly (long FromMinute, long ToMinute)? FirstOverload;
            public bool WithinLimit => !FirstOverload.HasValue;

            internal Result(long peak, (long, long)? first)
            {
                PeakWatts = peak;
                FirstOverload = first;
            }
        }

        // Cargo is checked first. Invalid schedules throw, overload is a valid result.
        public static (CargoFit.Verdict Status, Result? Power) Check(
            CargoFit.Feature? declared, long limitWatts, IReadOnlyList<Run> runs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (limitWatts < 0) throw new ArgumentOutOfRangeException(nameof(limitWatts));
            if (runs == null) throw new ArgumentNullException(nameof(runs));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, long Delta, string Id)>();
            foreach (var run in runs)
            {
                if (string.IsNullOrWhiteSpace(run.Id) || run.Id.Trim() != run.Id || !ids.Add(run.Id))
                    throw new ArgumentException("Expected a unique, trimmed run ID.", nameof(runs));
                if (run.FromMinute < 0 || run.ToMinute <= run.FromMinute || run.Watts <= 0)
                    throw new ArgumentOutOfRangeException(nameof(runs), run.Id, "Invalid interval or power.");

                events.Add((run.FromMinute, run.Watts, run.Id));
                events.Add((run.ToMinute, -run.Watts, run.Id));
            }

            // Ends precede starts to avoid transient overflow at a shared boundary.
            events.Sort((a, b) =>
            {
                int order = a.Minute.CompareTo(b.Minute);
                if (order != 0) return order;
                order = (a.Delta > 0).CompareTo(b.Delta > 0);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long load = 0, peak = 0;
            long? start = null;
            (long, long)? first = null;
            int i = 0;
            while (i < events.Count)
            {
                long minute = events[i].Minute;
                do
                {
                    load = checked(load + events[i++].Delta);
                } while (i < events.Count && events[i].Minute == minute);

                peak = Math.Max(peak, load);
                if (first.HasValue) continue;
                if (load > limitWatts)
                    start ??= minute;
                else if (start.HasValue)
                    first = (start.Value, minute);
            }

            return (fit.Status, new Result(peak, first));
        }
    }
}
