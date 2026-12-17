using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibrarySeriesKit
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Success }

        // Only evaluated inventories have a count and remainders.
        public static (Outcome Status, long? Kits, IReadOnlyDictionary<string, long> Remaining) Calculate(
            CargoFit.Feature? declared, IReadOnlyDictionary<string, long> stock,
            IReadOnlyDictionary<string, long> perKit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (stock == null || perKit == null || perKit.Count == 0)
                return (Outcome.InvalidData, null, null);

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var volume in stock)
            {
                if (string.IsNullOrWhiteSpace(volume.Key) || volume.Value < 0 ||
                    remaining.ContainsKey(volume.Key))
                    return (Outcome.InvalidData, null, null);
                remaining.Add(volume.Key, volume.Value);
            }

            var requirements = new Dictionary<string, long>(StringComparer.Ordinal);
            long kits = long.MaxValue;
            foreach (var volume in perKit)
            {
                if (string.IsNullOrWhiteSpace(volume.Key) || volume.Value <= 0 ||
                    requirements.ContainsKey(volume.Key))
                    return (Outcome.InvalidData, null, null);
                requirements.Add(volume.Key, volume.Value);
                if (!remaining.TryGetValue(volume.Key, out long available))
                    remaining.Add(volume.Key, 0);
                kits = Math.Min(kits, available / volume.Value);
            }

            if (kits == 0)
                return (Outcome.NoSolution, 0L, remaining);

            // The quotient bound keeps each product within the available stock.
            foreach (var volume in requirements)
                checked { remaining[volume.Key] -= kits * volume.Value; }

            return (Outcome.Success, kits, remaining);
        }
    }
}
