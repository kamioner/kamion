using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicResupply
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Selected }

        // One stock snapshot per warehouse. ReadyMinute is absolute, legs are durations.
        public readonly struct Warehouse
        {
            public readonly string Id, BatchId;
            public readonly int Cartons;
            public readonly long InboundMinutes, ReadyMinute, HandlingMinutes, OutboundMinutes;
            public readonly long InboundMm, OutboundMm;

            public Warehouse(string id, string batchId, int cartons, long inboundMinutes,
                long readyMinute, long handlingMinutes, long outboundMinutes,
                long inboundMm, long outboundMm)
            {
                Id = id;
                BatchId = batchId;
                Cartons = cartons;
                InboundMinutes = inboundMinutes;
                ReadyMinute = readyMinute;
                HandlingMinutes = handlingMinutes;
                OutboundMinutes = outboundMinutes;
                InboundMm = inboundMm;
                OutboundMm = outboundMm;
            }
        }

        public readonly struct Delivery
        {
            public readonly string WarehouseId;
            public readonly long ArrivalMinute, RouteMm;

            internal Delivery(string id, long arrivalMinute, long routeMm)
            {
                WarehouseId = id;
                ArrivalMinute = arrivalMinute;
                RouteMm = routeMm;
            }

            internal bool Beats(Delivery other)
            {
                if (ArrivalMinute != other.ArrivalMinute) return ArrivalMinute < other.ArrivalMinute;
                if (RouteMm != other.RouteMm) return RouteMm < other.RouteMm;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        public static (Outcome Status, Delivery? Choice) Select(CargoFit.Feature? declared,
            string batchId, int missingCartons, long startMinute, long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);

            if (string.IsNullOrWhiteSpace(batchId) || missingCartons <= 0 ||
                startMinute < 0 || deadlineMinute < startMinute || warehouses == null)
                return (Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Delivery? best = null;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    string.IsNullOrWhiteSpace(w.BatchId) || w.Cartons < 0 ||
                    w.InboundMinutes < 0 || w.ReadyMinute < 0 || w.HandlingMinutes < 0 ||
                    w.OutboundMinutes < 0 || w.InboundMm < 0 || w.OutboundMm < 0)
                    return (Outcome.InvalidData, null);

                long arrival, distance;
                try
                {
                    checked
                    {
                        long loading = Math.Max(startMinute + w.InboundMinutes, w.ReadyMinute);
                        arrival = loading + w.HandlingMinutes + w.OutboundMinutes;
                        distance = w.InboundMm + w.OutboundMm;
                    }
                }
                catch (OverflowException)
                {
                    return (Outcome.InvalidData, null);
                }

                if (w.BatchId != batchId || w.Cartons < missingCartons || arrival > deadlineMinute)
                    continue;

                var candidate = new Delivery(w.Id, arrival, distance);
                if (!best.HasValue || candidate.Beats(best.Value)) best = candidate;
            }
            return (best.HasValue ? Outcome.Selected : Outcome.NoSolution, best);
        }
    }
}
