using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetSpareRun
    {
        public enum Category { Puppet, Spotlight }
        public enum Outcome { InvalidData, NoStock, TooLate, OnTime }

        // One route per warehouse. An empty stock list is valid.
        public sealed class Warehouse
        {
            public string Id;
            public IReadOnlyList<Category> Stock;
            public long OpensAt, ClosesAt, IssueMinutes;
            public long OutboundMinutes, ReturnMinutes;
            public long OutboundMm, ReturnMm;
        }

        public sealed class Trip
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnAt;

            internal Trip(Warehouse site, long start)
            {
                checked
                {
                    WarehouseId = site.Id;
                    DistanceMm = site.OutboundMm + site.ReturnMm;
                    Arrival = start + site.OutboundMinutes;
                    IssueStart = Math.Max(Arrival, site.OpensAt);
                    IssueEnd = IssueStart + site.IssueMinutes;
                    ReturnAt = IssueEnd + site.ReturnMinutes;
                }
            }

            internal bool Beats(Trip other)
            {
                if (DistanceMm != other.DistanceMm) return DistanceMm < other.DistanceMm;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(WarehouseId, other.WarehouseId) < 0;
            }
        }

        // Deadline is inclusive. Issuing occupies [IssueStart, IssueEnd).
        public static (CargoFit.Verdict Fit, Outcome? Status, Trip Route) Plan(
            CargoFit.Feature? declared, Category needed, long start, long deadline,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (!Valid(needed) || start < 0 || deadline < start || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip best = null;
            bool stocked = false;
            foreach (var site in warehouses)
            {
                if (site == null || string.IsNullOrWhiteSpace(site.Id) || !ids.Add(site.Id) ||
                    site.Stock == null || site.OpensAt < 0 || site.ClosesAt <= site.OpensAt ||
                    site.IssueMinutes <= 0 || site.OutboundMinutes < 0 || site.ReturnMinutes < 0 ||
                    site.OutboundMm < 0 || site.ReturnMm < 0)
                    return (fit, Outcome.InvalidData, null);

                bool matches = false;
                foreach (var item in site.Stock)
                {
                    if (!Valid(item)) return (fit, Outcome.InvalidData, null);
                    matches |= item == needed;
                }

                Trip trip;
                try { trip = new Trip(site, start); }
                catch (OverflowException) { return (fit, Outcome.InvalidData, null); }

                if (!matches) continue;
                stocked = true;
                if (trip.IssueEnd > site.ClosesAt || trip.ReturnAt > deadline) continue;
                if (best == null || trip.Beats(best)) best = trip;
            }

            if (best != null) return (fit, Outcome.OnTime, best);
            return (fit, stocked ? Outcome.TooLate : Outcome.NoStock, null);
        }

        private static bool Valid(Category value) =>
            value == Category.Puppet || value == Category.Spotlight;
    }
}
