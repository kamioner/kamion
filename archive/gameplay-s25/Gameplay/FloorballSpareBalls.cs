using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FloorballSpareBalls
    {
        public enum Outcome { InvalidData, NoStock, Late, Selected }

        // Both directed legs belong to this warehouse. Stock lists available hardness IDs.
        public sealed class Warehouse
        {
            public string Id;
            public IReadOnlyList<string> Stock;
            public long OpenMinute, CloseMinute, IssueMinutes;
            public long OutboundMm, ReturnMm, OutboundMinutes, ReturnMinutes;
        }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long TotalMm, ArrivalMinute, IssueStartMinute, DepartureMinute, ReturnMinute;

            internal Trip(string id, long distance, long arrival, long start, long departure, long back)
            {
                WarehouseId = id;
                TotalMm = distance;
                ArrivalMinute = arrival;
                IssueStartMinute = start;
                DepartureMinute = departure;
                ReturnMinute = back;
            }

            internal bool Beats(Trip other)
            {
                if (TotalMm != other.TotalMm) return TotalMm < other.TotalMm;
                if (ReturnMinute != other.ReturnMinute) return ReturnMinute < other.ReturnMinute;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Selection) Plan(
            CargoFit.Feature? declared, string hardnessId, long startMinute, long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (!ValidId(hardnessId) || startMinute < 0 || deadlineMinute < startMinute || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stock = new HashSet<string>(StringComparer.Ordinal);
            bool available = false;
            Trip? best = null;
            foreach (var w in warehouses)
            {
                if (w == null || !ValidId(w.Id) || !ids.Add(w.Id) || w.Stock == null ||
                    w.OpenMinute < 0 || w.CloseMinute <= w.OpenMinute || w.IssueMinutes < 0 ||
                    w.OutboundMm < 0 || w.ReturnMm < 0 || w.OutboundMinutes < 0 || w.ReturnMinutes < 0)
                    return (fit, Outcome.InvalidData, null);

                stock.Clear();
                foreach (string id in w.Stock)
                    if (!ValidId(id) || !stock.Add(id)) return (fit, Outcome.InvalidData, null);

                try
                {
                    checked
                    {
                        long distance = w.OutboundMm + w.ReturnMm;
                        long arrival = startMinute + w.OutboundMinutes;
                        long start = Math.Max(arrival, w.OpenMinute);
                        long departure = start + w.IssueMinutes;
                        long back = departure + w.ReturnMinutes;
                        if (!stock.Contains(hardnessId)) continue;
                        available = true;
                        // Service occupies [start, departure), return deadline is inclusive.
                        if (start >= w.CloseMinute || departure > w.CloseMinute || back > deadlineMinute)
                            continue;

                        var trip = new Trip(w.Id, distance, arrival, start, departure, back);
                        if (!best.HasValue || trip.Beats(best.Value)) best = trip;
                    }
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }
            }

            if (best.HasValue) return (fit, Outcome.Selected, best);
            return (fit, available ? Outcome.Late : Outcome.NoStock, null);
        }
    }
}
