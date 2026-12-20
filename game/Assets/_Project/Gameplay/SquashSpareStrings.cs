using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashSpareStrings
    {
        public enum Outcome { InvalidData, NoStock, Late, Selected }

        // One offer per warehouse. UsableCount excludes damaged sets.
        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly decimal GaugeMm;
            public readonly int UsableCount;
            public readonly long OutMm, BackMm, OutMinutes, BackMinutes;
            public readonly long Opens, Closes, IssueMinutes;

            public Warehouse(string id, decimal gaugeMm, int usableCount,
                long outMm, long backMm, long outMinutes, long backMinutes,
                long opens, long closes, long issueMinutes)
            {
                Id = id;
                GaugeMm = gaugeMm;
                UsableCount = usableCount;
                OutMm = outMm;
                BackMm = backMm;
                OutMinutes = outMinutes;
                BackMinutes = backMinutes;
                Opens = opens;
                Closes = closes;
                IssueMinutes = issueMinutes;
            }
        }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnMinute;

            internal Trip(string id, long distanceMm, long arrival, long start, long end, long returned)
            {
                Id = id;
                DistanceMm = distanceMm;
                Arrival = arrival;
                IssueStart = start;
                IssueEnd = end;
                ReturnMinute = returned;
            }

            internal bool Beats(Trip other) =>
                DistanceMm != other.DistanceMm ? DistanceMm < other.DistanceMm :
                ReturnMinute != other.ReturnMinute ? ReturnMinute < other.ReturnMinute :
                string.CompareOrdinal(Id, other.Id) < 0;
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Trip? Route) Choose(
            CargoFit.Feature? declared, decimal gaugeMm, int requiredCount,
            long departure, long deadline, IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (gaugeMm <= 0 || requiredCount <= 0 || departure < 0 ||
                deadline < departure || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            bool stocked = false;
            try
            {
                checked
                {
                    foreach (var w in warehouses)
                    {
                        if (string.IsNullOrWhiteSpace(w.Id) || w.Id != w.Id.Trim() || !ids.Add(w.Id) ||
                            w.GaugeMm <= 0 || w.UsableCount < 0 || w.OutMm < 0 || w.BackMm < 0 ||
                            w.OutMinutes < 0 || w.BackMinutes < 0 || w.Opens < 0 ||
                            w.Closes <= w.Opens || w.IssueMinutes < 0)
                            return (fit, Outcome.InvalidData, null);

                        long distance = w.OutMm + w.BackMm;
                        long arrival = departure + w.OutMinutes;
                        long start = Math.Max(arrival, w.Opens);
                        long end = start + w.IssueMinutes;
                        long returned = end + w.BackMinutes;
                        if (w.GaugeMm != gaugeMm || w.UsableCount < requiredCount) continue;
                        stocked = true;
                        // Service occupies [start, end). Return at the deadline is allowed.
                        if (start >= w.Closes || end > w.Closes || returned > deadline) continue;
                        var trip = new Trip(w.Id, distance, arrival, start, end, returned);
                        if (!best.HasValue || trip.Beats(best.Value)) best = trip;
                    }
                }
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }

            if (best.HasValue) return (fit, Outcome.Selected, best);
            return (fit, stocked ? Outcome.Late : Outcome.NoStock, null);
        }
    }
}
