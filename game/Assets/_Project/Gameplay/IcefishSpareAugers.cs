using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishSpareAugers
    {
        public enum Outcome { InvalidData, NoStock, TooLate, OnTime }

        // One route and one opening window per warehouse. Only in-stock diameters are listed.
        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly IReadOnlyList<int> DiametersMm;
            public readonly long Opens, Closes, IssueMinutes;
            public readonly long OutboundMm, OutboundMinutes, ReturnMm, ReturnMinutes;

            public Warehouse(string id, IReadOnlyList<int> diametersMm, long opens, long closes,
                long issueMinutes, long outboundMm, long outboundMinutes, long returnMm, long returnMinutes)
            {
                Id = id;
                DiametersMm = diametersMm;
                Opens = opens;
                Closes = closes;
                IssueMinutes = issueMinutes;
                OutboundMm = outboundMm;
                OutboundMinutes = outboundMinutes;
                ReturnMm = returnMm;
                ReturnMinutes = returnMinutes;
            }
        }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, Arrival, IssueStart, Departure, ReturnAt;

            internal Trip(string id, long distance, long arrival, long start, long departure, long returnAt)
            {
                WarehouseId = id;
                DistanceMm = distance;
                Arrival = arrival;
                IssueStart = start;
                Departure = departure;
                ReturnAt = returnAt;
            }

            internal bool Beats(Trip other)
            {
                if (DistanceMm != other.DistanceMm) return DistanceMm < other.DistanceMm;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Best) Choose(
            CargoFit.Feature? declared, int diameterMm, long start, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (diameterMm <= 0 || start < 0 || deadline < start || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            bool stocked = false;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) || w.DiametersMm == null ||
                    w.Opens < 0 || w.Closes <= w.Opens || w.IssueMinutes < 0 ||
                    w.OutboundMm < 0 || w.ReturnMm < 0 || w.OutboundMinutes < 0 || w.ReturnMinutes < 0)
                    return (fit, Outcome.InvalidData, null);

                bool matches = false;
                foreach (int size in w.DiametersMm)
                {
                    if (size <= 0) return (fit, Outcome.InvalidData, null);
                    if (size == diameterMm) matches = true;
                }

                Trip trip;
                try
                {
                    checked
                    {
                        long arrival = start + w.OutboundMinutes;
                        long issue = Math.Max(arrival, w.Opens);
                        long departure = issue + w.IssueMinutes;
                        trip = new Trip(w.Id, w.OutboundMm + w.ReturnMm, arrival, issue,
                            departure, departure + w.ReturnMinutes);
                    }
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }

                if (!matches) continue;
                stocked = true;
                // Service occupies [IssueStart, Departure). Return deadline is inclusive.
                if (trip.IssueStart >= w.Closes || trip.Departure > w.Closes || trip.ReturnAt > deadline)
                    continue;
                if (!best.HasValue || trip.Beats(best.Value)) best = trip;
            }

            if (best.HasValue) return (fit, Outcome.OnTime, best);
            return (fit, stocked ? Outcome.TooLate : Outcome.NoStock, null);
        }
    }
}
