using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessTrophies
    {
        public readonly struct Requirement
        {
            public readonly string CategoryId;
            public readonly int Place;
            public readonly int Quantity;

            public Requirement(string categoryId, int place, int quantity)
            {
                CategoryId = categoryId;
                Place = place;
                Quantity = quantity;
            }
        }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly string CategoryId;
            public readonly int Place;

            public Scan(string id, string categoryId, int place)
            {
                Id = id;
                CategoryId = categoryId;
                Place = place;
            }
        }

        public sealed class Packing
        {
            public IReadOnlyList<Scan> Packed { get; }
            public IReadOnlyList<Requirement> Missing { get; }
            public IReadOnlyList<Scan> WrongCategory { get; }
            public IReadOnlyList<Scan> Surplus { get; }
            public bool Complete => Missing.Count == 0;

            internal Packing(List<Scan> packed, List<Requirement> missing,
                List<Scan> wrongCategory, List<Scan> surplus)
            {
                Packed = packed.AsReadOnly();
                Missing = missing.AsReadOnly();
                WrongCategory = wrongCategory.AsReadOnly();
                Surplus = surplus.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Packing Result) Pack(CargoFit.Feature? declared,
            IReadOnlyList<Requirement> plan, IReadOnlyList<Scan> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (plan.Count == 0) throw new ArgumentException("Pusty plan.", nameof(plan));

            // String tuple keys use ordinal equality. Never expand quantities into individual slots.
            var remaining = new Dictionary<(string, int), int>();
            var places = new HashSet<int>();
            foreach (var item in plan)
            {
                if (string.IsNullOrWhiteSpace(item.CategoryId) || item.Place <= 0 || item.Quantity <= 0)
                    throw new ArgumentException("Niepoprawna pozycja planu.", nameof(plan));
                remaining.Add((item.CategoryId, item.Place), item.Quantity);
                places.Add(item.Place);
            }

            var seen = new Dictionary<string, (string, int)>(StringComparer.Ordinal);
            var packed = new List<Scan>();
            var wrong = new List<Scan>();
            var surplus = new List<Scan>();
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.Id) || string.IsNullOrWhiteSpace(scan.CategoryId)
                    || scan.Place <= 0)
                    throw new ArgumentException("Niepoprawny skan.", nameof(scans));
                var key = (scan.CategoryId, scan.Place);
                if (seen.TryGetValue(scan.Id, out var previous))
                {
                    if (previous != key)
                        throw new ArgumentException("Sprzeczne dane pucharu.", nameof(scans));
                    continue;
                }
                seen.Add(scan.Id, key);

                if (!remaining.TryGetValue(key, out int left))
                {
                    (places.Contains(scan.Place) ? wrong : surplus).Add(scan);
                }
                else if (left == 0) surplus.Add(scan);
                else
                {
                    packed.Add(scan);
                    remaining[key] = left - 1;
                }
            }

            var missing = new List<Requirement>();
            foreach (var item in plan)
            {
                int left = remaining[(item.CategoryId, item.Place)];
                if (left > 0) missing.Add(new Requirement(item.CategoryId, item.Place, left));
            }
            return (status, new Packing(packed, missing, wrong, surplus));
        }
    }
}
