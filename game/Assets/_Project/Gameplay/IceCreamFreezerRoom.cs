using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamFreezerRoom
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Drawer
        {
            public readonly string Id;
            public readonly string Flavor;
            public readonly int Capacity;
            public readonly int Stock;

            public Drawer(string id, string flavor, int capacity, int stock)
            {
                Id = id;
                Flavor = flavor;
                Capacity = capacity;
                Stock = stock;
            }
        }

        // Remaining is defined only for a valid delivery. Partial acceptance is a success.
        public static (Status Outcome, IReadOnlyList<(string DrawerId, int Units)> Allocations,
            int? Remaining) Allocate(CargoFit.Feature? declared, string flavor, int units,
                IReadOnlyList<Drawer> drawers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            var empty = Array.Empty<(string, int)>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty, null);

            if (drawers == null || string.IsNullOrWhiteSpace(flavor) || units < 0)
                return (Status.InvalidInput, empty, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<(string Id, int Free)>();
            foreach (var drawer in drawers)
            {
                if (string.IsNullOrWhiteSpace(drawer.Id) || !ids.Add(drawer.Id) ||
                    string.IsNullOrWhiteSpace(drawer.Flavor) ||
                    drawer.Stock < 0 || drawer.Stock > drawer.Capacity)
                    return (Status.InvalidInput, empty, null);

                if (drawer.Flavor == flavor && drawer.Stock < drawer.Capacity)
                    candidates.Add((drawer.Id, drawer.Capacity - drawer.Stock));
            }

            candidates.Sort((a, b) =>
            {
                int order = a.Free.CompareTo(b.Free);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Subtract bounded amounts instead of summing capacities across drawers.
            var allocations = new List<(string, int)>();
            int remaining = units;
            foreach (var candidate in candidates)
            {
                if (remaining == 0) break;
                int accepted = Math.Min(remaining, candidate.Free);
                allocations.Add((candidate.Id, accepted));
                remaining -= accepted;
            }

            return (remaining > 0 && allocations.Count == 0 ? Status.NoSolution : Status.Success,
                allocations.AsReadOnly(), remaining);
        }
    }
}
