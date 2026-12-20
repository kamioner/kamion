using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingSpareBattery
    {
        public enum Outcome { InvalidData, NoStock, TooLate, OnTime }

        // One warehouse and its two route legs. Zero available capacity means no stock.
        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly long AvailableMah, Opens, Closes, IssueMinutes;
            public readonly long OutboundMinutes, ReturnMinutes, OutboundMm, ReturnMm;

            public Warehouse(string id, long availableMah, long opens, long closes, long issueMinutes,
                long outboundMinutes, long returnMinutes, long outboundMm, long returnMm)
            {
                Id = id;
                AvailableMah = availableMah;
                Opens = opens;
                Closes = closes;
                IssueMinutes = issueMinutes;
                OutboundMinutes = outboundMinutes;
                ReturnMinutes = returnMinutes;
                OutboundMm = outboundMm;
                ReturnMm = returnMm;
            }
        }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnAt;

            internal Trip(Warehouse w, long departure)
            {
                checked
                {
                    Id = w.Id;
                    DistanceMm = w.OutboundMm + w.ReturnMm;
                    Arrival = departure + w.OutboundMinutes;
                    IssueStart = Math.Max(Arrival, w.Opens);
                    IssueEnd = IssueStart + w.IssueMinutes;
                    ReturnAt = IssueEnd + w.ReturnMinutes;
                }
            }

            internal bool Beats(Trip other) =>
                DistanceMm != other.DistanceMm ? DistanceMm < other.DistanceMm :
                ReturnAt != other.ReturnAt ? ReturnAt < other.ReturnAt :
                string.CompareOrdinal(Id, other.Id) < 0;
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Best) Choose(
            CargoFit.Feature? declared, long requiredMah, long departure, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (warehouses == null || requiredMah <= 0 || departure < 0 || deadline < departure)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var status = Outcome.NoStock;
            Trip? best = null;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    w.AvailableMah < 0 || w.Opens < 0 || w.Closes <= w.Opens || w.IssueMinutes < 0 ||
                    w.OutboundMinutes < 0 || w.ReturnMinutes < 0 || w.OutboundMm < 0 || w.ReturnMm < 0)
                    return (fit, Outcome.InvalidData, null);

                Trip trip;
                try { trip = new Trip(w, departure); }
                catch (OverflowException) { return (fit, Outcome.InvalidData, null); }

                if (w.AvailableMah < requiredMah) continue;
                // Service occupies [start, end). The return deadline is inclusive.
                if (trip.IssueStart >= w.Closes || trip.IssueEnd > w.Closes || trip.ReturnAt > deadline)
                {
                    if (!best.HasValue) status = Outcome.TooLate;
                    continue;
                }
                if (!best.HasValue || trip.Beats(best.Value))
                    best = trip;
                status = Outcome.OnTime;
            }
            return (fit, status, best);
        }
    }
}
