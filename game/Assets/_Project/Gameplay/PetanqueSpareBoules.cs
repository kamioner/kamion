using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueSpareBoules
    {
        public enum Outcome { InvalidData, NoStock, Late, Selected }

        // One offer per warehouse. SpecId identifies the complete boule specification.
        public sealed class Warehouse
        {
            public string Id, SpecId;
            public int Stock;
            public long Opens, Closes, IssueMinutes;
            public long OutboundMm, InboundMm, OutboundMinutes, InboundMinutes;
        }

        public sealed class Route
        {
            public readonly string WarehouseId;
            public readonly long DistanceMm, Arrival, IssueStart, IssueEnd, ReturnMinute;

            internal Route(string id, long distance, long arrival, long start, long end, long back)
            {
                WarehouseId = id;
                DistanceMm = distance;
                Arrival = arrival;
                IssueStart = start;
                IssueEnd = end;
                ReturnMinute = back;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Route Plan) Choose(
            CargoFit.Feature? declared, string specId, int quantity, long departure,
            long deadline, IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (string.IsNullOrWhiteSpace(specId) || quantity <= 0 || departure < 0 ||
                deadline < departure || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Route best = null;
            bool stocked = false;
            foreach (var w in warehouses)
            {
                if (w == null || string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    string.IsNullOrWhiteSpace(w.SpecId) || w.Stock < 0 ||
                    w.Opens < 0 || w.Closes <= w.Opens || w.IssueMinutes < 0 ||
                    w.OutboundMinutes < 0 || w.InboundMinutes < 0 ||
                    w.OutboundMm < 0 || w.InboundMm < 0)
                    return (fit, Outcome.InvalidData, null);

                long distance, arrival, start, end, back;
                try
                {
                    checked
                    {
                        distance = w.OutboundMm + w.InboundMm;
                        arrival = departure + w.OutboundMinutes;
                        start = Math.Max(arrival, w.Opens);
                        end = start + w.IssueMinutes;
                        back = end + w.InboundMinutes;
                    }
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }

                if (w.SpecId != specId || w.Stock < quantity)
                    continue;

                stocked = true;
                // [start, end) must fit within opening hours. Deadline is inclusive.
                if (start >= w.Closes || end > w.Closes || back > deadline)
                    continue;

                if (best == null || distance < best.DistanceMm ||
                    (distance == best.DistanceMm && (back < best.ReturnMinute ||
                    (back == best.ReturnMinute && string.CompareOrdinal(w.Id, best.WarehouseId) < 0))))
                    best = new Route(w.Id, distance, arrival, start, end, back);
            }

            if (best != null)
                return (fit, Outcome.Selected, best);
            return (fit, stocked ? Outcome.Late : Outcome.NoStock, null);
        }
    }
}
