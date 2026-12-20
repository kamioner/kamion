using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishHoleRelease
    {
        public readonly struct Item
        {
            public readonly string Category;
            public readonly long Units;

            public Item(string category, long units)
            {
                Category = category;
                Units = units;
            }
        }

        public readonly struct Hole
        {
            public readonly string Id;
            public readonly IReadOnlyList<Item> Required;

            public Hole(string id, params Item[] required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string HoleId;
            public readonly long Minute;
            public readonly IReadOnlyList<Item> Items;

            public Receipt(string id, string holeId, long minute, params Item[] items)
            {
                Id = id;
                HoleId = holeId;
                Minute = minute;
                Items = items;
            }
        }

        public readonly struct Release
        {
            public readonly string HoleId;
            public readonly long? ReadyMinute;
            public readonly IReadOnlyList<Item> Missing;

            internal Release(string holeId, long? readyMinute, List<Item> missing)
            {
                HoleId = holeId;
                ReadyMinute = readyMinute;
                Missing = missing.AsReadOnly();
            }
        }

        private sealed class Stock
        {
            public readonly SortedDictionary<string, long> Required =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            public readonly Dictionary<string, long> Received =
                new Dictionary<string, long>(StringComparer.Ordinal);
            public int Complete;
            public long? ReadyMinute;
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Invalid input throws. A valid but incomplete hole has no ready minute.
        // Each receipt is atomic and lists each category once. Surplus stays at its hole.
        public static (CargoFit.Verdict Status, IReadOnlyList<Release> Releases) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Hole> holes, IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (holes == null) throw new ArgumentNullException(nameof(holes));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));
            if (holes.Count == 0) throw new ArgumentException("No holes.", nameof(holes));

            var stocks = new SortedDictionary<string, Stock>(StringComparer.Ordinal);
            foreach (var hole in holes)
            {
                if (!ValidId(hole.Id) || hole.Required == null || hole.Required.Count == 0)
                    throw new ArgumentException("Invalid hole.", nameof(holes));

                var stock = new Stock();
                stocks.Add(hole.Id, stock);
                foreach (var item in hole.Required)
                {
                    if (!ValidId(item.Category) || item.Units <= 0)
                        throw new ArgumentException("Invalid requirement.", nameof(holes));
                    stock.Required.Add(item.Category, item.Units);
                    stock.Received.Add(item.Category, 0);
                }
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var categories = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                if (!ValidId(receipt.Id) || !ids.Add(receipt.Id) || receipt.Minute < previous ||
                    !ValidId(receipt.HoleId) || !stocks.TryGetValue(receipt.HoleId, out var stock) ||
                    receipt.Items == null || receipt.Items.Count == 0)
                    throw new ArgumentException("Invalid receipt or event order.", nameof(receipts));

                previous = receipt.Minute;
                categories.Clear();
                foreach (var item in receipt.Items)
                {
                    if (!ValidId(item.Category) || item.Units <= 0 || !categories.Add(item.Category) ||
                        !stock.Required.TryGetValue(item.Category, out long target))
                        throw new ArgumentException("Invalid receipt item.", nameof(receipts));

                    long before = stock.Received[item.Category];
                    long after = checked(before + item.Units);
                    stock.Received[item.Category] = after;
                    if (before < target && after >= target) stock.Complete++;
                }
                if (stock.Complete == stock.Required.Count && !stock.ReadyMinute.HasValue)
                    stock.ReadyMinute = receipt.Minute;
            }

            var result = new List<Release>(stocks.Count);
            foreach (var pair in stocks)
            {
                var stock = pair.Value;
                var missing = new List<Item>();
                foreach (var need in stock.Required)
                {
                    long deficit = need.Value - stock.Received[need.Key];
                    if (deficit > 0) missing.Add(new Item(need.Key, deficit));
                }
                result.Add(new Release(pair.Key, stock.ReadyMinute, missing));
            }
            return (fit.Status, result.AsReadOnly());
        }
    }
}
