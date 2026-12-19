using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9711: compares detour variants via warehouses stocking the required ball class.
    // Legs are directed distances in mm; speed is mm per continuous simulation minute.
    // Warehouse windows are half-open [OpenMinute, CloseMinute); touching is allowed.
    public static class TableTennisSpareTrip
    {
        public enum Outcome { InvalidData, NoStock, Late, Selected }

        // Stock window [OpenMinute, CloseMinute) and issue time of one warehouse.
        public sealed class Warehouse
        {
            public string Id;
            public long OpenMinute, CloseMinute;
            public long IssueMinutes;
            public IReadOnlyList<string> BallClasses;
        }

        // Directed leg between two known points, distance in mm.
        public readonly struct Leg
        {
            public readonly string From;
            public readonly string To;
            public readonly long Millimeters;

            public Leg(string from, string to, long millimeters)
            {
                From = from;
                To = to;
                Millimeters = millimeters;
            }
        }

        // One evaluated round trip: origin -> warehouse -> terminal.
        public readonly struct Variant
        {
            public readonly string WarehouseId;
            public readonly long OutboundMm, ReturnMm, TotalMm;
            public readonly double OutboundMinutes, ReturnMinutes;
            public readonly double ArriveMinute, ServiceStartMinute, DepartMinute, ReturnMinute;

            internal Variant(
                string warehouseId,
                long outboundMm, long returnMm, long totalMm,
                double outboundMinutes, double returnMinutes,
                double arriveMinute, double serviceStartMinute, double departMinute, double returnMinute)
            {
                WarehouseId = warehouseId;
                OutboundMm = outboundMm;
                ReturnMm = returnMm;
                TotalMm = totalMm;
                OutboundMinutes = outboundMinutes;
                ReturnMinutes = returnMinutes;
                ArriveMinute = arriveMinute;
                ServiceStartMinute = serviceStartMinute;
                DepartMinute = departMinute;
                ReturnMinute = returnMinute;
            }
        }

        private sealed class OrdinalPairComparer : IEqualityComparer<(string From, string To)>
        {
            public static readonly OrdinalPairComparer Instance = new OrdinalPairComparer();

            public bool Equals((string From, string To) x, (string From, string To) y) =>
                string.Equals(x.From, y.From, StringComparison.Ordinal) &&
                string.Equals(x.To, y.To, StringComparison.Ordinal);

            public int GetHashCode((string From, string To) obj)
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(obj.From);
                    int h2 = StringComparer.Ordinal.GetHashCode(obj.To);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        /// <summary>
        /// Evaluates the spare-ball detour origin -> warehouse -> terminal for every warehouse
        /// stocking <paramref name="requiredClass"/>. Both legs, the warehouse window and the
        /// issue time are accounted for; the return must not pass <paramref name="deadlineMinute"/>.
        /// Among on-time returns the shortest total distance wins, then the earliest return,
        /// then the ordinal warehouse ID. Calls <see cref="CargoFit.Check"/> for
        /// <see cref="CargoFit.Feature.Pallets"/> before validation and returns the verdict
        /// without a status when it is Unknown or Incompatible.
        /// NoStock means no warehouse stocks the class; Late means stock exists but no
        /// return reaches the terminal in time. Does not mutate input collections.
        /// </summary>
        public static (CargoFit.Verdict Fit, Outcome? Status, Variant? Selection) Plan(
            CargoFit.Feature? declared,
            string originId,
            string terminalId,
            long departMinute,
            long deadlineMinute,
            long speedMmPerMinute,
            string requiredClass,
            IReadOnlyList<Warehouse> warehouses,
            IReadOnlyList<Leg> legs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (!ValidId(originId) || !ValidId(terminalId) ||
                string.Equals(originId, terminalId, StringComparison.Ordinal))
                return (fit.Status, Outcome.InvalidData, null);
            if (!ValidId(requiredClass))
                return (fit.Status, Outcome.InvalidData, null);
            if (departMinute < 0 || deadlineMinute < departMinute || speedMmPerMinute <= 0)
                return (fit.Status, Outcome.InvalidData, null);
            if (warehouses == null || legs == null)
                return (fit.Status, Outcome.InvalidData, null);

            var points = new HashSet<string>(StringComparer.Ordinal) { originId, terminalId };
            var stocked = new List<Warehouse>();
            for (int i = 0; i < warehouses.Count; i++)
            {
                Warehouse wh = warehouses[i];
                if (wh == null || !ValidId(wh.Id) || !points.Add(wh.Id) ||
                    wh.OpenMinute < 0 || wh.CloseMinute <= wh.OpenMinute || wh.IssueMinutes < 0 ||
                    wh.BallClasses == null)
                    return (fit.Status, Outcome.InvalidData, null);

                var classes = new HashSet<string>(StringComparer.Ordinal);
                for (int c = 0; c < wh.BallClasses.Count; c++)
                {
                    string ballClass = wh.BallClasses[c];
                    if (!ValidId(ballClass) || !classes.Add(ballClass))
                        return (fit.Status, Outcome.InvalidData, null);
                    if (string.Equals(ballClass, requiredClass, StringComparison.Ordinal))
                        stocked.Add(wh);
                }
            }

            var distance = new Dictionary<(string From, string To), long>(legs.Count, OrdinalPairComparer.Instance);
            for (int i = 0; i < legs.Count; i++)
            {
                Leg leg = legs[i];
                if (!ValidId(leg.From) || !ValidId(leg.To) ||
                    !points.Contains(leg.From) || !points.Contains(leg.To))
                    return (fit.Status, Outcome.InvalidData, null);
                if (leg.Millimeters < 0)
                    return (fit.Status, Outcome.InvalidData, null);
                if (string.Equals(leg.From, leg.To, StringComparison.Ordinal) && leg.Millimeters != 0)
                    return (fit.Status, Outcome.InvalidData, null);

                var key = (leg.From, leg.To);
                if (distance.ContainsKey(key))
                    return (fit.Status, Outcome.InvalidData, null);
                distance.Add(key, leg.Millimeters);
            }

            if (stocked.Count == 0)
                return (fit.Status, Outcome.NoStock, null);

            Variant? best = null;
            double speed = speedMmPerMinute;
            for (int i = 0; i < stocked.Count; i++)
            {
                Warehouse wh = stocked[i];
                if (!distance.TryGetValue((originId, wh.Id), out long outboundMm) ||
                    !distance.TryGetValue((wh.Id, terminalId), out long returnMm))
                    return (fit.Status, Outcome.InvalidData, null);

                double outboundMinutes = outboundMm / speed;
                double returnMinutes = returnMm / speed;
                double arrive = departMinute + outboundMinutes;
                double serviceStart = Math.Max(arrive, wh.OpenMinute);
                if (serviceStart >= wh.CloseMinute)
                    continue; // Window already closed on arrival; no issue possible.

                double depart = serviceStart + wh.IssueMinutes;
                double back = depart + returnMinutes;
                if (back > deadlineMinute)
                    continue; // Late return; the stock exists but does not fit the deadline.

                long totalMm;
                try
                {
                    totalMm = checked(outboundMm + returnMm);
                }
                catch (OverflowException)
                {
                    throw new OverflowException("Total detour distance overflows.");
                }

                var candidate = new Variant(
                    wh.Id, outboundMm, returnMm, totalMm,
                    outboundMinutes, returnMinutes,
                    arrive, serviceStart, depart, back);

                if (!best.HasValue ||
                    candidate.TotalMm < best.Value.TotalMm ||
                    (candidate.TotalMm == best.Value.TotalMm && candidate.ReturnMinute < best.Value.ReturnMinute) ||
                    (candidate.TotalMm == best.Value.TotalMm && candidate.ReturnMinute == best.Value.ReturnMinute &&
                     string.CompareOrdinal(candidate.WarehouseId, best.Value.WarehouseId) < 0))
                    best = candidate;
            }

            return best.HasValue
                ? (fit.Status, Outcome.Selected, best)
                : (fit.Status, Outcome.Late, null);
        }
    }
}
