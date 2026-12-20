using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingLanePairs
    {
        public readonly struct Part
        {
            public readonly string Id;
            public readonly long SharedPerPair;
            public readonly long PerLane;

            public Part(string id, long sharedPerPair, long perLane)
            {
                Id = id;
                SharedPerPair = sharedPerPair;
                PerLane = perLane;
            }
        }

        public sealed class Result
        {
            public long FullPairs { get; }
            public IReadOnlyList<string> LimitingIds { get; }

            internal Result(long pairs, List<string> ids)
            {
                FullPairs = pairs;
                LimitingIds = ids.AsReadOnly();
            }
        }

        // A missing stock entry means zero. A missing result means the course failed CargoFit.
        public static (CargoFit.Verdict Status, Result Operation) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Part> recipe,
            IReadOnlyDictionary<string, long> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (recipe.Count == 0) throw new ArgumentException("Empty recipe.", nameof(recipe));

            // Keep ID matching ordinal even if the caller uses a different comparer.
            var available = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Key))
                    throw new ArgumentException("Missing stock ID.", nameof(stock));
                if (item.Value < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                available.Add(item.Key, item.Value);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var limits = new List<string>();
            long pairs = long.MaxValue;
            foreach (var part in recipe)
            {
                if (string.IsNullOrWhiteSpace(part.Id) || !seen.Add(part.Id))
                    throw new ArgumentException("Missing or duplicate part ID.", nameof(recipe));
                if (part.SharedPerPair < 0 || part.PerLane < 0 ||
                    (part.SharedPerPair == 0 && part.PerLane == 0))
                    throw new ArgumentOutOfRangeException(nameof(recipe));

                long required = checked(part.SharedPerPair + 2 * part.PerLane);
                available.TryGetValue(part.Id, out long units);
                long capacity = units / required;
                if (capacity < pairs)
                {
                    pairs = capacity;
                    limits.Clear();
                }
                if (capacity == pairs) limits.Add(part.Id);
            }

            limits.Sort(StringComparer.Ordinal);
            return (fit.Status, new Result(pairs, limits));
        }
    }
}
