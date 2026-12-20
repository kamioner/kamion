using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfRescue
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        // One quote per warehouse for the requested obstacle. Cost includes the whole trip.
        public readonly struct Warehouse
        {
            public readonly string Id, Revision;
            public readonly int Stock;
            public readonly long LoadMinutes, DriveMinutes, CostGrosze;

            public Warehouse(string id, string revision, int stock, long loadMinutes,
                long driveMinutes, long costGrosze)
            {
                Id = id;
                Revision = revision;
                Stock = stock;
                LoadMinutes = loadMinutes;
                DriveMinutes = driveMinutes;
                CostGrosze = costGrosze;
            }
        }

        public readonly struct Delivery
        {
            public readonly string WarehouseId;
            public readonly long ArrivalMinute, CostGrosze;

            internal Delivery(Warehouse warehouse, long arrival)
            {
                WarehouseId = warehouse.Id;
                ArrivalMinute = arrival;
                CostGrosze = warehouse.CostGrosze;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Delivery? Trip) Choose(
            CargoFit.Feature? declared, string requiredRevision, long startMinute,
            long deadlineMinute, IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (!ValidId(requiredRevision) || startMinute < 0 ||
                deadlineMinute < startMinute || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Delivery? best = null;
            foreach (var w in warehouses)
            {
                if (!ValidId(w.Id) || !ids.Add(w.Id) || !ValidId(w.Revision) ||
                    w.Stock < 0 || w.CostGrosze < 0 || w.LoadMinutes < 0 || w.DriveMinutes < 0 ||
                    w.LoadMinutes > long.MaxValue - startMinute ||
                    w.DriveMinutes > long.MaxValue - startMinute - w.LoadMinutes)
                    return (fit, Outcome.InvalidData, null);

                long arrival = startMinute + w.LoadMinutes + w.DriveMinutes;
                if (w.Stock == 0 || w.Revision != requiredRevision || arrival > deadlineMinute)
                    continue;

                var candidate = new Delivery(w, arrival);
                if (!best.HasValue || Better(candidate, best.Value))
                    best = candidate;
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static bool Better(Delivery a, Delivery b)
        {
            if (a.CostGrosze != b.CostGrosze) return a.CostGrosze < b.CostGrosze;
            if (a.ArrivalMinute != b.ArrivalMinute) return a.ArrivalMinute < b.ArrivalMinute;
            return string.CompareOrdinal(a.WarehouseId, b.WarehouseId) < 0;
        }
    }
}
