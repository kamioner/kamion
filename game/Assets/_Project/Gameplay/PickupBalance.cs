using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupBalance
    {
        public enum Status { Unknown, Incompatible, MissingData, InvalidInput, Overflow, Calculated }

        public readonly struct Line
        {
            public readonly string WarehouseId, ProductId;
            public readonly long? Pallets;

            public Line(string warehouseId, string productId, long? pallets)
            {
                WarehouseId = warehouseId;
                ProductId = productId;
                Pallets = pallets;
            }
        }

        public readonly struct Balance
        {
            public readonly string WarehouseId, ProductId;
            // Null preserves absence from a complete list, distinct from an explicit zero.
            public readonly long? Ordered, Confirmed;
            public long Shortage => Math.Max(0L, Ordered.GetValueOrDefault() - Confirmed.GetValueOrDefault());
            public long Surplus => Math.Max(0L, Confirmed.GetValueOrDefault() - Ordered.GetValueOrDefault());

            internal Balance(string warehouse, string product, long? ordered, long? confirmed)
            {
                WarehouseId = warehouse;
                ProductId = product;
                Ordered = ordered;
                Confirmed = confirmed;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Balance> Rows { get; }
            public long? TotalShortage { get; }
            public long? TotalSurplus { get; }

            internal Result(Status state)
            {
                State = state;
                Rows = Array.Empty<Balance>();
            }

            internal Result(List<Balance> rows, long shortage, long surplus)
            {
                State = Status.Calculated;
                Rows = rows.AsReadOnly();
                TotalShortage = shortage;
                TotalSurplus = surplus;
            }
        }

        // Each list is a complete snapshot for one trip. Repeated lines are additive.
        public static Result Calculate(CargoFit.Feature? declared,
            IReadOnlyList<Line> ordered, IReadOnlyList<Line> confirmed)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);
            if (ordered == null || confirmed == null) return new Result(Status.MissingData);

            var pairs = new Dictionary<(string Warehouse, string Product), (long? Ordered, long? Confirmed)>();
            Status? Add(IReadOnlyList<Line> lines, bool isOrder)
            {
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line.WarehouseId) || string.IsNullOrWhiteSpace(line.ProductId))
                        return Status.InvalidInput;
                    if (!line.Pallets.HasValue) return Status.MissingData;
                    if (line.Pallets.Value < 0) return Status.InvalidInput;

                    var key = (line.WarehouseId, line.ProductId);
                    pairs.TryGetValue(key, out var counts);
                    checked
                    {
                        if (isOrder) counts.Ordered = counts.Ordered.GetValueOrDefault() + line.Pallets.Value;
                        else counts.Confirmed = counts.Confirmed.GetValueOrDefault() + line.Pallets.Value;
                    }
                    pairs[key] = counts;
                }
                return null;
            }

            try
            {
                var error = Add(ordered, true) ?? Add(confirmed, false);
                if (error.HasValue) return new Result(error.Value);

                var rows = new List<Balance>(pairs.Count);
                long shortage = 0, surplus = 0;
                foreach (var pair in pairs)
                {
                    var row = new Balance(pair.Key.Warehouse, pair.Key.Product,
                        pair.Value.Ordered, pair.Value.Confirmed);
                    rows.Add(row);
                    shortage = checked(shortage + row.Shortage);
                    surplus = checked(surplus + row.Surplus);
                }
                rows.Sort((a, b) =>
                {
                    int order = string.CompareOrdinal(a.WarehouseId, b.WarehouseId);
                    return order != 0 ? order : string.CompareOrdinal(a.ProductId, b.ProductId);
                });
                return new Result(rows, shortage, surplus);
            }
            catch (OverflowException)
            {
                return new Result(Status.Overflow);
            }
        }
    }
}
