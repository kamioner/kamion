using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeBatchPick
    {
        public readonly struct Stock
        {
            public readonly string Id, Pattern, Shade, Calibre, Batch;
            public readonly int Free;

            public Stock(string id, string pattern, string shade, string calibre, string batch, int free)
            {
                Id = id;
                Pattern = pattern;
                Shade = shade;
                Calibre = calibre;
                Batch = batch;
                Free = free;
            }
        }

        public enum Outcome { InvalidData, Shortage, Ready }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly (string Shade, string Calibre, string Batch)? Group;
            public readonly int Remainder, Shortfall;

            internal Result(Outcome status, (string, string, string)? group, int remainder, int shortfall)
            {
                Status = status;
                Group = group;
                Remainder = remainder;
                Shortfall = shortfall;
            }
        }

        // One call covers one room. Null result means the vehicle check blocked the pick.
        public static (CargoFit.Verdict Fit, Result? Pick) Check(
            CargoFit.Feature? declared, string pattern, int required, IReadOnlyList<Stock> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            var invalid = new Result(Outcome.InvalidData, null, 0, 0);
            if (string.IsNullOrWhiteSpace(pattern) || required <= 0 || stock == null)
                return (fit, invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(string Shade, string Calibre, string Batch), int>();
            foreach (var row in stock)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) ||
                    string.IsNullOrWhiteSpace(row.Pattern) || string.IsNullOrWhiteSpace(row.Shade) ||
                    string.IsNullOrWhiteSpace(row.Calibre) || string.IsNullOrWhiteSpace(row.Batch) ||
                    row.Free < 0)
                    return (fit, invalid);

                if (row.Pattern != pattern || row.Free == 0) continue;
                var key = (row.Shade, row.Calibre, row.Batch);
                totals.TryGetValue(key, out int count);
                if (row.Free > int.MaxValue - count) return (fit, invalid);
                totals[key] = count + row.Free;
            }

            var best = new Result(Outcome.Shortage, null, 0, required);
            foreach (var pair in totals)
            {
                int delta = pair.Value - required;
                if (delta < 0 && best.Status == Outcome.Ready) continue;
                int gap = Math.Abs(delta);
                int current = best.Remainder + best.Shortfall;
                bool firstFit = delta >= 0 && best.Status == Outcome.Shortage;
                if (!firstFit && (gap > current ||
                    (gap == current && best.Group.HasValue && Compare(pair.Key, best.Group.Value) >= 0)))
                    continue;

                best = delta >= 0
                    ? new Result(Outcome.Ready, pair.Key, delta, 0)
                    : new Result(Outcome.Shortage, pair.Key, 0, -delta);
            }
            return (fit, best);
        }

        private static int Compare((string Shade, string Calibre, string Batch) a,
            (string Shade, string Calibre, string Batch) b)
        {
            int order = string.CompareOrdinal(a.Shade, b.Shade);
            if (order != 0) return order;
            order = string.CompareOrdinal(a.Calibre, b.Calibre);
            return order != 0 ? order : string.CompareOrdinal(a.Batch, b.Batch);
        }
    }
}
