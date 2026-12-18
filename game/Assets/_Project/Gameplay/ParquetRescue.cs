using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetRescue
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoStock, TooLate, Planned }

        // One offer per warehouse. ExtraMeters covers the entire detour.
        public struct Warehouse
        {
            public string Id, BatchId;
            public long StockPieces, ExtraMeters;
            public long OpenMinute, CloseMinute;
            public long OutboundMinutes, PickingMinutes, ReturnMinutes;
        }

        public readonly struct Plan
        {
            public readonly string WarehouseId;
            public readonly long ExtraMeters, Arrival, PickingStart, PickingEnd, ReturnAt;

            internal Plan(Warehouse w, long arrival, long start, long end, long returnAt)
            {
                WarehouseId = w.Id;
                ExtraMeters = w.ExtraMeters;
                Arrival = arrival;
                PickingStart = start;
                PickingEnd = end;
                ReturnAt = returnAt;
            }

            internal bool BetterThan(Plan other)
            {
                if (ExtraMeters != other.ExtraMeters) return ExtraMeters < other.ExtraMeters;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        public static (Status Outcome, Plan? Trip) Choose(CargoFit.Feature? declared,
            string batchId, long requiredPieces, long departure, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (warehouses == null || string.IsNullOrWhiteSpace(batchId) ||
                requiredPieces <= 0 || departure < 0 || deadline < departure)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool stocked = false;
            Plan? best = null;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    string.IsNullOrWhiteSpace(w.BatchId) || w.StockPieces < 0 ||
                    w.ExtraMeters < 0 || w.OpenMinute < 0 || w.CloseMinute <= w.OpenMinute ||
                    w.OutboundMinutes < 0 || w.PickingMinutes < 0 || w.ReturnMinutes < 0)
                    return (Status.InvalidData, null);

                Plan trip;
                try
                {
                    checked
                    {
                        long arrival = departure + w.OutboundMinutes;
                        long start = Math.Max(arrival, w.OpenMinute);
                        long end = start + w.PickingMinutes;
                        trip = new Plan(w, arrival, start, end, end + w.ReturnMinutes);
                    }
                }
                catch (OverflowException)
                {
                    return (Status.InvalidData, null);
                }

                if (w.BatchId != batchId || w.StockPieces < requiredPieces) continue;
                stocked = true;
                if (trip.PickingStart >= w.CloseMinute || trip.PickingEnd > w.CloseMinute ||
                    trip.ReturnAt > deadline) continue;
                if (!best.HasValue || trip.BetterThan(best.Value)) best = trip;
            }

            if (best.HasValue) return (Status.Planned, best);
            return (stocked ? Status.TooLate : Status.NoStock, null);
        }
    }
}
