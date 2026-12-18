using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class IceCreamMixBoxes
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Only Success and NoSolution return balances, including unused and missing flavours.
        public static (Outcome Status, long Boxes, IReadOnlyDictionary<string, long> Remaining) Calculate(
            IReadOnlyDictionary<string, long> stock, IReadOnlyDictionary<string, long> recipe,
            CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, null);

            if (stock == null || recipe == null || recipe.Count == 0)
                return (Outcome.InvalidInput, 0, null);

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value < 0)
                    return (Outcome.InvalidInput, 0, null);
                remaining.Add(item.Key, item.Value);
            }

            long boxes = long.MaxValue;
            foreach (var part in recipe)
            {
                if (string.IsNullOrWhiteSpace(part.Key) || part.Value <= 0)
                    return (Outcome.InvalidInput, 0, null);
                remaining.TryGetValue(part.Key, out long available);
                boxes = Math.Min(boxes, available / part.Value);
            }

            // The minimum quotient bounds each product by the corresponding stock.
            foreach (var part in recipe)
            {
                remaining.TryGetValue(part.Key, out long available);
                remaining[part.Key] = checked(available - boxes * part.Value);
            }

            return (boxes == 0 ? Outcome.NoSolution : Outcome.Success, boxes,
                new ReadOnlyDictionary<string, long>(remaining));
        }
    }
}
