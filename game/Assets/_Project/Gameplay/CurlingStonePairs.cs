using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CurlingStonePairs
    {
        public readonly struct Stone
        {
            public readonly string Id;
            public readonly string Color;
            public readonly string Handle;
            public readonly long MassG;

            public Stone(string id, string color, string handle, long massG)
            {
                Id = id;
                Color = color;
                Handle = handle;
                MassG = massG;
            }
        }

        public sealed class ColorResult
        {
            public string Color { get; }
            public IReadOnlyList<(Stone First, Stone Second)> Pairs { get; }
            public IReadOnlyList<Stone> Leftovers { get; }

            internal ColorResult(string color, List<(Stone, Stone)> pairs, List<Stone> leftovers)
            {
                Color = color;
                Pairs = pairs.AsReadOnly();
                Leftovers = leftovers.AsReadOnly();
            }
        }

        // Invalid input throws. A valid batch with no possible pair retains all stones.
        public static (CargoFit.Verdict Status, IReadOnlyList<ColorResult> Colors) Match(
            IReadOnlyList<Stone> stones, long limitG, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stones == null) throw new ArgumentNullException(nameof(stones));
            if (limitG < 0) throw new ArgumentOutOfRangeException(nameof(limitG));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stone in stones)
            {
                if (string.IsNullOrWhiteSpace(stone.Id) || !ids.Add(stone.Id) ||
                    string.IsNullOrWhiteSpace(stone.Color) || string.IsNullOrWhiteSpace(stone.Handle))
                    throw new ArgumentException("Expected unique IDs and nonblank stone fields.", nameof(stones));
                if (stone.MassG <= 0) throw new ArgumentOutOfRangeException(nameof(stones));
            }

            var results = new List<ColorResult>();
            var ordered = stones.OrderBy(s => s.Color, StringComparer.Ordinal)
                .ThenBy(s => s.Handle, StringComparer.Ordinal)
                .ThenBy(s => s.MassG)
                .ThenBy(s => s.Id, StringComparer.Ordinal);
            foreach (var color in ordered.GroupBy(s => s.Color, StringComparer.Ordinal))
            {
                var pairs = new List<(Stone, Stone)>();
                var leftovers = new List<Stone>();
                Stone? pending = null;
                foreach (var stone in color)
                {
                    if (pending.HasValue)
                    {
                        var first = pending.Value;
                        // Adjacent lightest stones can replace their partners in a maximum
                        // matching. If too far apart, the lighter one has no later partner.
                        if (first.Handle == stone.Handle && stone.MassG - first.MassG <= limitG)
                        {
                            pairs.Add((first, stone));
                            pending = null;
                            continue;
                        }
                        leftovers.Add(first);
                    }
                    pending = stone;
                }
                if (pending.HasValue) leftovers.Add(pending.Value);
                results.Add(new ColorResult(color.Key, pairs, leftovers));
            }
            return (fit.Status, results.AsReadOnly());
        }
    }
}
