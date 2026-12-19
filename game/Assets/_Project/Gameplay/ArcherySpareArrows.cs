using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArcherySpareArrows
    {
        public enum Outcome { OnTime, NoStock, TooLate }

        // Each warehouse lists the spine ratings currently in stock.
        public sealed class Warehouse
        {
            public string Id;
            public IReadOnlyList<int> Spines;
            public long OpenMinute, CloseMinute, IssueMinutes;
            public long OutboundMinutes, ReturnMinutes;
            public long OutboundMm, ReturnMm;
        }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, ArrivalMinute, IssueStartMinute, DepartureMinute, ReturnMinute;

            internal Trip(string id, long distance, long arrival, long start, long departure, long back)
            {
                WarehouseId = id;
                DistanceMm = distance;
                ArrivalMinute = arrival;
                IssueStartMinute = start;
                DepartureMinute = departure;
                ReturnMinute = back;
            }
        }

        // Invalid input raises ArgumentException, unrepresentable totals raise OverflowException.
        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Best) Plan(
            CargoFit.Feature? declared, int requiredSpine, long startMinute, long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (requiredSpine <= 0) throw new ArgumentOutOfRangeException(nameof(requiredSpine));
            if (startMinute < 0) throw new ArgumentOutOfRangeException(nameof(startMinute));
            if (deadlineMinute < startMinute) throw new ArgumentOutOfRangeException(nameof(deadlineMinute));
            if (warehouses == null) throw new ArgumentNullException(nameof(warehouses));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            var status = Outcome.NoStock;
            foreach (var w in warehouses)
            {
                if (w == null || string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) || w.Spines == null)
                    throw new ArgumentException("Missing warehouse, invalid or duplicate ID, or missing stock.", nameof(warehouses));
                if (w.OpenMinute < 0 || w.CloseMinute <= w.OpenMinute || w.IssueMinutes < 0 ||
                    w.OutboundMinutes < 0 || w.ReturnMinutes < 0 || w.OutboundMm < 0 || w.ReturnMm < 0)
                    throw new ArgumentOutOfRangeException(nameof(warehouses));

                bool stocked = false;
                foreach (int spine in w.Spines)
                {
                    if (spine <= 0) throw new ArgumentOutOfRangeException(nameof(warehouses));
                    if (spine == requiredSpine) stocked = true;
                }

                checked
                {
                    long distance = w.OutboundMm + w.ReturnMm;
                    long arrival = startMinute + w.OutboundMinutes;
                    long start = Math.Max(arrival, w.OpenMinute);
                    long departure = start + w.IssueMinutes;
                    long back = departure + w.ReturnMinutes;
                    if (!stocked) continue;
                    status = Outcome.TooLate;
                    if (start >= w.CloseMinute || departure > w.CloseMinute || back > deadlineMinute)
                        continue;

                    var trip = new Trip(w.Id, distance, arrival, start, departure, back);
                    if (!best.HasValue || Better(trip, best.Value)) best = trip;
                }
            }

            return (fit, best.HasValue ? Outcome.OnTime : status, best);
        }

        private static bool Better(Trip candidate, Trip current)
        {
            if (candidate.DistanceMm != current.DistanceMm)
                return candidate.DistanceMm < current.DistanceMm;
            if (candidate.ReturnMinute != current.ReturnMinute)
                return candidate.ReturnMinute < current.ReturnMinute;
            return string.CompareOrdinal(candidate.WarehouseId, current.WarehouseId) < 0;
        }
    }
}
