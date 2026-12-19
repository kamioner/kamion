using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressInkTins
    {
        public sealed class Plan
        {
            public long TotalTins { get; }
            public IReadOnlyList<(string ColorId, long Tins, long RemainingG)> ByColor { get; }

            internal Plan(long total, List<(string, long, long)> rows)
            {
                TotalTins = total;
                ByColor = rows.AsReadOnly();
            }
        }

        // Invalid scenario data throws only after the pallet check. No stock limit is assumed.
        public static (CargoFit.Verdict Status, Plan Plan) Calculate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string ColorId, long CapacityG)> colors,
            IReadOnlyList<(string ColorId, long RequiredG)> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (colors == null) throw new ArgumentNullException(nameof(colors));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var stock = new SortedDictionary<string, (long Capacity, long Tins, long Left)>(
                StringComparer.Ordinal);
            foreach (var (id, capacity) in colors)
            {
                if (string.IsNullOrWhiteSpace(id) || capacity <= 0 || stock.ContainsKey(id))
                    throw new ArgumentException("Expected unique color IDs and positive capacities.", nameof(colors));
                stock.Add(id, (capacity, 0, 0));
            }

            long total = 0;
            foreach (var (id, grams) in stops)
            {
                if (id == null || !stock.TryGetValue(id, out var ink) || grams <= 0)
                    throw new ArgumentException("Expected a defined color and positive mass.", nameof(stops));

                long needed = grams - ink.Left;
                if (needed <= 0)
                {
                    ink.Left -= grams;
                }
                else
                {
                    // Only the last tin can be partial. Avoid multiplying count by capacity.
                    long partial = needed % ink.Capacity;
                    long opened = needed / ink.Capacity + (partial == 0 ? 0 : 1);
                    total = checked(total + opened);
                    ink.Tins = checked(ink.Tins + opened);
                    ink.Left = partial == 0 ? 0 : ink.Capacity - partial;
                }
                stock[id] = ink;
            }

            var rows = new List<(string, long, long)>(stock.Count);
            foreach (var entry in stock)
                rows.Add((entry.Key, entry.Value.Tins, entry.Value.Left));
            return (fit.Status, new Plan(total, rows));
        }
    }
}
