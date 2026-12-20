using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourKits
    {
        public readonly struct Part
        {
            public readonly string Id;
            public readonly int Count;

            public Part(string id, int count)
            {
                Id = id;
                Count = count;
            }
        }

        public sealed class Result
        {
            public int CompleteKits { get; }
            public IReadOnlyDictionary<string, int> Remaining { get; }
            public IReadOnlyDictionary<string, long> Missing { get; }

            internal Result(int kits, SortedDictionary<string, int> remaining,
                SortedDictionary<string, long> missing)
            {
                CompleteKits = kits;
                Remaining = remaining;
                Missing = missing;
            }
        }

        // Check the vehicle first. Invalid inputs throw, insufficient stock yields a partial plan.
        public static (CargoFit.Verdict Status, Result Plan) Calculate(
            CargoFit.Feature? declared, int ordered, IEnumerable<Part> recipe, IEnumerable<Part> stock)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (ordered < 0)
                throw new ArgumentOutOfRangeException(nameof(ordered));

            var perKit = Index(recipe, nameof(recipe), 1);
            if (perKit.Count == 0)
                throw new ArgumentException("A kit requires at least one part.", nameof(recipe));

            var remaining = Index(stock, nameof(stock), 0);
            var missing = new SortedDictionary<string, long>(StringComparer.Ordinal);
            int kits = ordered;
            foreach (var part in perKit)
            {
                remaining.TryGetValue(part.Key, out int available);
                kits = Math.Min(kits, available / part.Value);

                // Demand for the entire order may exceed Int32 even when no kit can be built.
                long deficit = (long)ordered * part.Value - available;
                if (deficit > 0)
                    missing.Add(part.Key, deficit);
            }

            // Only consume parts of complete kits. Keep unrelated stock and zero balances.
            foreach (var part in perKit)
            {
                remaining.TryGetValue(part.Key, out int available);
                remaining[part.Key] = checked(available - kits * part.Value);
            }
            return (status, new Result(kits, remaining, missing));
        }

        private static SortedDictionary<string, int> Index(IEnumerable<Part> parts, string name, int minimum)
        {
            if (parts == null)
                throw new ArgumentNullException(name);

            var index = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part.Id) || part.Id != part.Id.Trim())
                    throw new ArgumentException("Expected a non-empty, trimmed part ID.", name);
                if (part.Count < minimum)
                    throw new ArgumentOutOfRangeException(name);
                if (index.ContainsKey(part.Id))
                    throw new ArgumentException("Duplicate part ID: " + part.Id, name);
                index.Add(part.Id, part.Count);
            }
            return index;
        }
    }
}
