using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingCorners
    {
        public enum Status { Unknown, Incompatible, InvalidData, Shortage, Fulfilled }

        public readonly struct Series
        {
            public readonly string Id;
            public readonly long Left, Right;

            public Series(string id, long left, long right)
            {
                Id = id;
                Left = left;
                Right = right;
            }
        }

        public readonly struct Balance
        {
            public readonly string Id;
            public readonly long Sets, ExtraLeft, ExtraRight;

            internal Balance(Series stock)
            {
                Id = stock.Id;
                Sets = Math.Min(stock.Left, stock.Right);
                ExtraLeft = stock.Left - Sets;
                ExtraRight = stock.Right - Sets;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<Balance> BySeries;
            public readonly long Sets, ExtraLeft, ExtraRight, Missing;

            internal Result(List<Balance> rows, long sets, long left, long right, long requested)
            {
                BySeries = rows.AsReadOnly();
                Sets = sets;
                ExtraLeft = left;
                ExtraRight = right;
                Missing = Math.Max(0L, requested - sets);
            }
        }

        // Count all available sets, including those beyond the order.
        public static (Status Status, Result Result) Count(
            IReadOnlyList<Series> stock, long requested, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (stock == null || requested < 0) return (Status.InvalidData, null);

            var rows = new List<Balance>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long sets = 0, left = 0, right = 0;
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.Left < 0 || item.Right < 0)
                    return (Status.InvalidData, null);

                var row = new Balance(item);
                if (row.Sets > long.MaxValue - sets || row.ExtraLeft > long.MaxValue - left ||
                    row.ExtraRight > long.MaxValue - right)
                    return (Status.InvalidData, null);

                sets += row.Sets;
                left += row.ExtraLeft;
                right += row.ExtraRight;
                rows.Add(row);
            }

            rows.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var result = new Result(rows, sets, left, right, requested);
            return (result.Missing == 0 ? Status.Fulfilled : Status.Shortage, result);
        }
    }
}
