using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsSpareBoards
    {
        public struct Warehouse
        {
            public string Id;
            // Each listed series has sufficient stock for this trip.
            public IReadOnlyList<string> AvailableSeries;
            public long OutboundMm, InboundMm;
            public long OutboundMinutes, InboundMinutes;
            public long OpensAt, ClosesAt, IssueMinutes;
        }

        public enum Outcome { Blocked, InvalidData, NoStock, TooLate, Found }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnAt;

            internal Trip(Warehouse w, long departure)
            {
                checked
                {
                    WarehouseId = w.Id;
                    DistanceMm = w.OutboundMm + w.InboundMm;
                    Arrival = departure + w.OutboundMinutes;
                    IssueStart = Math.Max(Arrival, w.OpensAt);
                    IssueEnd = IssueStart + w.IssueMinutes;
                    ReturnAt = IssueEnd + w.InboundMinutes;
                }
            }

            internal bool Beats(Trip other)
            {
                if (DistanceMm != other.DistanceMm) return DistanceMm < other.DistanceMm;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Fit, Outcome Status, Trip? Result) Choose(
            CargoFit.Feature? declared, string series, long departure, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);
            if (!ValidId(series) || departure < 0 || deadline < departure || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stock = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            bool stocked = false;
            foreach (var w in warehouses)
            {
                if (!ValidId(w.Id) || !ids.Add(w.Id) || w.AvailableSeries == null ||
                    w.OutboundMm < 0 || w.InboundMm < 0 ||
                    w.OutboundMinutes < 0 || w.InboundMinutes < 0 ||
                    w.OpensAt < 0 || w.ClosesAt <= w.OpensAt || w.IssueMinutes <= 0)
                    return (fit, Outcome.InvalidData, null);

                stock.Clear();
                foreach (string id in w.AvailableSeries)
                    if (!ValidId(id) || !stock.Add(id)) return (fit, Outcome.InvalidData, null);

                Trip trip;
                try { trip = new Trip(w, departure); }
                catch (OverflowException) { return (fit, Outcome.InvalidData, null); }

                if (!stock.Contains(series)) continue;
                stocked = true;
                // [IssueStart, IssueEnd) must fit inside opening hours. Deadline is inclusive.
                if (trip.IssueEnd > w.ClosesAt || trip.ReturnAt > deadline) continue;
                if (!best.HasValue || trip.Beats(best.Value)) best = trip;
            }

            if (best.HasValue) return (fit, Outcome.Found, best);
            return (fit, stocked ? Outcome.TooLate : Outcome.NoStock, null);
        }
    }
}
