using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingLighting
    {
        public readonly struct Stock
        {
            public readonly int Posts, Fixtures, Brackets;

            public Stock(int posts, int fixtures, int brackets)
            {
                Posts = posts;
                Fixtures = fixtures;
                Brackets = brackets;
            }
        }

        public readonly struct Zone
        {
            public readonly string Id;
            public readonly int Required;

            public Zone(string id, int required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Allocation
        {
            public readonly string Id;
            public readonly int Assigned, Missing;

            internal Allocation(Zone zone, int assigned)
            {
                Id = zone.Id;
                Assigned = assigned;
                Missing = zone.Required - assigned;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<Allocation> Zones;
            public readonly Stock Remaining;
            public readonly long Missing;

            internal Result(Allocation[] zones, Stock remaining, long missing)
            {
                Zones = Array.AsReadOnly(zones);
                Remaining = remaining;
                Missing = missing;
            }
        }

        // Brak kompletu to poprawny wynik z niedoborem. Błędne dane zgłaszamy po kontroli palet.
        public static (CargoFit.Verdict Status, Result Plan) Allocate(
            CargoFit.Feature? declared, Stock stock, IReadOnlyList<Zone> zones)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (zones == null) throw new ArgumentNullException(nameof(zones));
            if (stock.Posts < 0 || stock.Fixtures < 0 || stock.Brackets < 0)
                throw new ArgumentOutOfRangeException(nameof(stock));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var allocations = new Allocation[zones.Count];
            int available = Math.Min(stock.Posts, Math.Min(stock.Fixtures, stock.Brackets / 2));
            int used = 0;
            long missing = 0;
            for (int i = 0; i < allocations.Length; i++)
            {
                Zone zone = zones[i];
                if (string.IsNullOrWhiteSpace(zone.Id) || !ids.Add(zone.Id))
                    throw new ArgumentException("Strefy wymagają niepustych, unikalnych ID.", nameof(zones));
                if (zone.Required < 0) throw new ArgumentOutOfRangeException(nameof(zones));

                int assigned = Math.Min(zone.Required, available - used);
                allocations[i] = new Allocation(zone, assigned);
                used += assigned;
                missing += allocations[i].Missing;
            }

            // used <= Brackets / 2, a suma braków mieści się w long (Count i Required są int).
            var remaining = new Stock(stock.Posts - used, stock.Fixtures - used, stock.Brackets - 2 * used);
            return (fit.Status, new Result(allocations, remaining, missing));
        }
    }
}
