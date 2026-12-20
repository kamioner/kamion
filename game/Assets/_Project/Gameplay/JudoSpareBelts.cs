using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoSpareBelts
    {
        public enum Outcome { Selected, NoStock, TooLate, InvalidData }

        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> StockCodes;
            public readonly long OutboundMm, ReturnMm, OutboundMinutes, ReturnMinutes;
            public readonly long OpensAt, ClosesAt, IssueMinutes;

            public Warehouse(string id, IReadOnlyList<string> stockCodes,
                long outboundMm, long returnMm, long outboundMinutes, long returnMinutes,
                long opensAt, long closesAt, long issueMinutes)
            {
                Id = id;
                StockCodes = stockCodes;
                OutboundMm = outboundMm;
                ReturnMm = returnMm;
                OutboundMinutes = outboundMinutes;
                ReturnMinutes = returnMinutes;
                OpensAt = opensAt;
                ClosesAt = closesAt;
                IssueMinutes = issueMinutes;
            }
        }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, ArrivalAt, IssueAt, DepartureAt, ReturnAt;

            internal Trip(Warehouse w, long start)
            {
                checked
                {
                    WarehouseId = w.Id;
                    DistanceMm = w.OutboundMm + w.ReturnMm;
                    ArrivalAt = start + w.OutboundMinutes;
                    IssueAt = Math.Max(ArrivalAt, w.OpensAt);
                    DepartureAt = IssueAt + w.IssueMinutes;
                    ReturnAt = DepartureAt + w.ReturnMinutes;
                }
            }

            internal bool Beats(Trip other)
            {
                if (DistanceMm != other.DistanceMm) return DistanceMm < other.DistanceMm;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        // Times are absolute simulation minutes. The return deadline is inclusive.
        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Route) Choose(
            CargoFit.Feature? declared, string requiredCode, long start, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (string.IsNullOrWhiteSpace(requiredCode) || start < 0 || deadline < start ||
                warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var codes = new HashSet<string>(StringComparer.Ordinal);
            var failure = Outcome.NoStock;
            Trip? best = null;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) || w.StockCodes == null ||
                    w.OutboundMm < 0 || w.ReturnMm < 0 || w.OutboundMinutes < 0 ||
                    w.ReturnMinutes < 0 || w.OpensAt < 0 || w.ClosesAt <= w.OpensAt ||
                    w.IssueMinutes < 0)
                    return (fit, Outcome.InvalidData, null);

                codes.Clear();
                foreach (var code in w.StockCodes)
                    if (string.IsNullOrWhiteSpace(code) || !codes.Add(code))
                        return (fit, Outcome.InvalidData, null);

                Trip trip;
                try { trip = new Trip(w, start); }
                catch (OverflowException) { return (fit, Outcome.InvalidData, null); }

                if (!codes.Contains(requiredCode)) continue;
                failure = Outcome.TooLate;
                // The entire issue interval must fit, including a valid start for instant issue.
                if (trip.IssueAt >= w.ClosesAt || trip.DepartureAt > w.ClosesAt ||
                    trip.ReturnAt > deadline) continue;
                if (!best.HasValue || trip.Beats(best.Value)) best = trip;
            }

            return (fit, best.HasValue ? Outcome.Selected : failure, best);
        }
    }
}
