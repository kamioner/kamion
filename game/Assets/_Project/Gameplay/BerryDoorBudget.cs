using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Continuous simulation minutes, half-open intervals. Budgets are gameplay data.</summary>
    public static class BerryDoorBudget
    {
        public enum Door { Left, Right }
        public enum Plan { InvalidData, Feasible, Infeasible }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly Door Side;
            public readonly long From, To;

            public Opening(string id, Door side, long from, long to)
            {
                Id = id;
                Side = side;
                From = from;
                To = to;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Loaded, Unloaded, Budget;

            public Batch(string id, long loaded, long unloaded, long budget)
            {
                Id = id;
                Loaded = loaded;
                Unloaded = unloaded;
                Budget = budget;
            }
        }

        public readonly struct Exposure
        {
            public readonly string Id;
            public readonly long Minutes;
            public readonly long? ExhaustedAt;
            public readonly bool Exceeded;

            internal Exposure(Batch batch, long minutes, long? exhaustedAt)
            {
                Id = batch.Id;
                Minutes = minutes;
                ExhaustedAt = exhaustedAt;
                Exceeded = minutes > batch.Budget;
            }
        }

        // Results follow loading time, then ordinal batch ID. No operation on failed fit.
        public static (CargoFit.Verdict Fit, Plan? Status, IReadOnlyList<Exposure> Results) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Opening> openings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            (CargoFit.Verdict, Plan?, IReadOnlyList<Exposure>) invalid = (fit.Status, Plan.InvalidData, null);
            if (batches == null || openings == null || batches.Count == 0) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var loads = new List<Batch>();
            foreach (var b in batches)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id) ||
                    b.Loaded < 0 || b.Unloaded <= b.Loaded || b.Budget < 0) return invalid;
                loads.Add(b);
            }

            ids.Clear();
            var events = new List<Opening>();
            foreach (var o in openings)
            {
                if (string.IsNullOrWhiteSpace(o.Id) || !ids.Add(o.Id) ||
                    (o.Side != Door.Left && o.Side != Door.Right) ||
                    o.From < 0 || o.To <= o.From) return invalid;
                events.Add(o);
            }

            loads.Sort((a, b) => a.Loaded == b.Loaded
                ? string.CompareOrdinal(a.Id, b.Id) : a.Loaded.CompareTo(b.Loaded));
            events.Sort((a, b) => a.From == b.From
                ? string.CompareOrdinal(a.Id, b.Id) : a.From.CompareTo(b.From));

            var windows = new List<(long From, long To)>();
            foreach (var o in events)
            {
                int last = windows.Count - 1;
                if (last < 0 || o.From > windows[last].To)
                    windows.Add((o.From, o.To));
                else if (o.To > windows[last].To)
                    windows[last] = (windows[last].From, o.To);
            }

            var results = new List<Exposure>();
            var status = Plan.Feasible;
            int first = 0;
            foreach (var b in loads)
            {
                while (first < windows.Count && windows[first].To <= b.Loaded) first++;
                long minutes = 0;
                long? exhausted = b.Budget == 0 ? b.Loaded : (long?)null;
                for (int i = first; i < windows.Count && windows[i].From < b.Unloaded; i++)
                {
                    long start = Math.Max(b.Loaded, windows[i].From);
                    long end = Math.Min(b.Unloaded, windows[i].To);
                    // Disjoint intersections bound the sum by the stay and the instant by end.
                    checked
                    {
                        long duration = end - start;
                        if (!exhausted.HasValue && b.Budget - minutes <= duration)
                            exhausted = start + (b.Budget - minutes);
                        minutes += duration;
                    }
                }
                var exposure = new Exposure(b, minutes, exhausted);
                if (exposure.Exceeded) status = Plan.Infeasible;
                results.Add(exposure);
            }
            return (fit.Status, status, results.AsReadOnly());
        }
    }
}
