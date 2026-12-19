using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileReserve
    {
        public readonly struct Tile
        {
            public readonly string Pattern, Side, Firing;

            public Tile(string pattern, string side, string firing)
            {
                Pattern = pattern;
                Side = side;
                Firing = firing;
            }

            internal (string, string, string) Key =>
                (ValidId(Pattern), ValidId(Side), ValidId(Firing));
        }

        public readonly struct Stock
        {
            public readonly string Id;
            public readonly Tile Tile;
            public readonly long Units;

            public Stock(string id, Tile tile, long units)
            {
                Id = id;
                Tile = tile;
                Units = units;
            }
        }

        public readonly struct Claim
        {
            public readonly string Id;
            public readonly long Minute, Units;
            public readonly Tile Tile;

            public Claim(string id, long minute, Tile tile, long units)
            {
                Id = id;
                Minute = minute;
                Tile = tile;
                Units = units;
            }
        }

        public readonly struct Allocation
        {
            public readonly Claim Request;
            public readonly long Issued;
            public long Shortage => Request.Units - Issued;

            internal Allocation(Claim request, long issued)
            {
                Request = request;
                Issued = issued;
            }
        }

        // Separate stock lots with the same tile share a balance. Invalid input throws;
        // even a completely unfillable claim gets a row in a compatible run.
        public static (CargoFit.Verdict Status, IReadOnlyList<Allocation> Result) Allocate(
            CargoFit.Feature? declared, IEnumerable<Stock> stock, IEnumerable<Claim> claims)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (claims == null) throw new ArgumentNullException(nameof(claims));

            var balances = new Dictionary<(string, string, string), long>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lot in stock)
            {
                if (!ids.Add(ValidId(lot.Id))) throw new ArgumentException("Duplicate stock ID", nameof(stock));
                if (lot.Units < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                var key = lot.Tile.Key;
                balances.TryGetValue(key, out long available);
                balances[key] = checked(available + lot.Units);
            }

            ids.Clear();
            var queue = new List<Claim>();
            foreach (var claim in claims)
            {
                if (!ids.Add(ValidId(claim.Id))) throw new ArgumentException("Duplicate claim ID", nameof(claims));
                if (claim.Minute < 0 || claim.Units <= 0) throw new ArgumentOutOfRangeException(nameof(claims));
                _ = claim.Tile.Key;
                queue.Add(claim);
            }

            queue.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            var rows = new List<Allocation>(queue.Count);
            foreach (var claim in queue)
            {
                var key = claim.Tile.Key;
                balances.TryGetValue(key, out long available);
                long issued = Math.Min(available, claim.Units);
                balances[key] = available - issued;
                rows.Add(new Allocation(claim, issued));
            }
            return (fit.Status, rows.AsReadOnly());
        }

        private static string ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonempty, trimmed ID", nameof(id));
            return id;
        }
    }
}
