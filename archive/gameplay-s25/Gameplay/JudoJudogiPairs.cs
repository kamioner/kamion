using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class JudoJudogiPairs
    {
        public readonly struct Stock
        {
            public readonly string SizeId, ColorId;
            public readonly long Jackets, Trousers;

            public Stock(string sizeId, string colorId, long jackets, long trousers)
            {
                SizeId = sizeId;
                ColorId = colorId;
                Jackets = jackets;
                Trousers = trousers;
            }
        }

        public sealed class Result
        {
            public long TotalPairs { get; }
            public IReadOnlyList<(Stock Remaining, long Pairs)> Groups { get; }

            internal Result(long total, List<(Stock, long)> groups)
            {
                TotalPairs = total;
                Groups = groups.AsReadOnly();
            }
        }

        // Repeated rows are separate batches of the same size and color.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IEnumerable<Stock> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);
            if (batches == null) throw new ArgumentNullException(nameof(batches));

            var counts = new Dictionary<(string Size, string Color), (long Jackets, long Trousers)>();
            checked
            {
                foreach (var row in batches)
                {
                    if (string.IsNullOrWhiteSpace(row.SizeId) || string.IsNullOrWhiteSpace(row.ColorId))
                        throw new ArgumentException("Size and color IDs are required.", nameof(batches));
                    if (row.Jackets < 0 || row.Trousers < 0)
                        throw new ArgumentOutOfRangeException(nameof(batches));

                    var key = (row.SizeId, row.ColorId);
                    counts.TryGetValue(key, out var previous);
                    counts[key] = (previous.Jackets + row.Jackets, previous.Trousers + row.Trousers);
                }

                long total = 0;
                var groups = new List<(Stock, long)>(counts.Count);
                foreach (var key in counts.Keys.OrderBy(k => k.Size, StringComparer.Ordinal)
                    .ThenBy(k => k.Color, StringComparer.Ordinal))
                {
                    var count = counts[key];
                    long pairs = Math.Min(count.Jackets, count.Trousers);
                    total += pairs;
                    groups.Add((new Stock(key.Size, key.Color,
                        count.Jackets - pairs, count.Trousers - pairs), pairs));
                }
                return (fit.Status, new Result(total, groups));
            }
        }
    }
}
