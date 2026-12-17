using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupStock
    {
        public enum Status { Unknown, Incompatible, MissingData, Invalid, Overflow, Insufficient, Found }

        public readonly struct Reservation
        {
            public readonly long FromMinute, UntilMinute, Pallets;

            public Reservation(long fromMinute, long untilMinute, long pallets)
            {
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Pallets = pallets;
            }
        }

        // One row per warehouse and product. Reservations belong to that row only.
        public readonly struct Stock
        {
            public readonly string WarehouseId, ProductId;
            public readonly long? DriveMeters, OnHand;
            public readonly IReadOnlyList<Reservation> Reservations;

            public Stock(string warehouseId, string productId, long? driveMeters, long? onHand,
                IReadOnlyList<Reservation> reservations)
            {
                WarehouseId = warehouseId;
                ProductId = productId;
                DriveMeters = driveMeters;
                OnHand = onHand;
                Reservations = reservations;
            }
        }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly string WarehouseId;
            public readonly long? DriveMeters, Available;

            internal Result(Status outcome, string warehouseId = null, long? driveMeters = null,
                long? available = null)
            {
                Outcome = outcome;
                WarehouseId = warehouseId;
                DriveMeters = driveMeters;
                Available = available;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, string productId, long? pallets,
            long? minute, IReadOnlyList<Stock> stocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);

            if (productId == null || pallets == null || minute == null || stocks == null)
                return new Result(Status.MissingData);
            if (string.IsNullOrWhiteSpace(productId) || pallets <= 0 || minute < 0)
                return new Result(Status.Invalid);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.Insufficient);
            foreach (var row in stocks)
            {
                if (string.IsNullOrWhiteSpace(row.ProductId)) return new Result(Status.Invalid);
                if (row.ProductId != productId) continue;
                if (string.IsNullOrWhiteSpace(row.WarehouseId) || !seen.Add(row.WarehouseId) ||
                    row.DriveMeters < 0 || row.OnHand < 0)
                    return new Result(Status.Invalid);
                if (row.DriveMeters == null || row.OnHand == null || row.Reservations == null)
                    return new Result(Status.MissingData);

                long reserved = 0;
                foreach (var r in row.Reservations)
                {
                    if (r.FromMinute < 0 || r.UntilMinute <= r.FromMinute || r.Pallets <= 0)
                        return new Result(Status.Invalid);
                    if (minute < r.FromMinute || minute >= r.UntilMinute) continue;
                    if (r.Pallets > long.MaxValue - reserved) return new Result(Status.Overflow);
                    reserved += r.Pallets;
                }

                long available = row.OnHand.Value - reserved;
                if (available < pallets) continue;
                if (best.Outcome != Status.Found || row.DriveMeters < best.DriveMeters ||
                    (row.DriveMeters == best.DriveMeters &&
                     string.CompareOrdinal(row.WarehouseId, best.WarehouseId) < 0))
                    best = new Result(Status.Found, row.WarehouseId, row.DriveMeters, available);
            }

            return seen.Count == 0 ? new Result(Status.MissingData) : best;
        }
    }
}
