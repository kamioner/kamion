using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleGlass
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly string CartonId;

            public Item(string id, string cartonId)
            {
                Id = id;
                CartonId = cartonId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> Released { get; }
            public IReadOnlyList<string> Held { get; }
            public IReadOnlyList<string> Rejected { get; }

            internal Result(List<string> released, List<string> held, List<string> rejected)
            {
                Released = released.AsReadOnly();
                Held = held.AsReadOnly();
                Rejected = rejected.AsReadOnly();
            }
        }

        // A compatible load always has a partition, even if nothing can be released.
        // Invalid inspection data raises ArgumentException only after the fit check.
        public static (CargoFit.Verdict Status, Result Inspection) Inspect(
            CargoFit.Feature? declared, IReadOnlyList<Item> items,
            IReadOnlyList<string> crackReports, int holdThreshold)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (holdThreshold <= 0) throw new ArgumentOutOfRangeException(nameof(holdThreshold));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (crackReports == null) throw new ArgumentNullException(nameof(crackReports));

            var cartons = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.CartonId))
                    throw new ArgumentException("Missing item or carton ID.", nameof(items));
                if (cartons.ContainsKey(item.Id))
                    throw new ArgumentException("Duplicate item ID.", nameof(items));
                cartons.Add(item.Id, item.CartonId);
            }

            var damaged = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string id in crackReports)
            {
                if (string.IsNullOrWhiteSpace(id) || !cartons.TryGetValue(id, out string carton))
                    throw new ArgumentException("Missing or unknown item ID.", nameof(crackReports));
                if (!damaged.Add(id)) continue;
                counts.TryGetValue(carton, out int count);
                counts[carton] = checked(count + 1);
            }

            var released = new List<string>();
            var held = new List<string>();
            var rejected = new List<string>();
            foreach (var item in cartons)
            {
                counts.TryGetValue(item.Value, out int count);
                if (count >= holdThreshold) held.Add(item.Key);
                else if (damaged.Contains(item.Key)) rejected.Add(item.Key);
                else released.Add(item.Key);
            }
            return (fit.Status, new Result(released, held, rejected));
        }
    }
}
