using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9811: detour variants through warehouses stocking the requested ball class.
    // Both legs (outbound to the warehouse, return to the termin), the warehouse opening
    // and the issue time are accounted for; among returns that reach the termin by the
    // deadline the shortest total distance wins, then the earliest return, then ordinal ID.
    // All times are continuous whole simulation minutes, distances in mm; no stock anywhere
    // (NoStock) is distinct from stock existing but every return being late (Late).
    public static class VolleyballSpareBalls
    {
        public enum Outcome { InvalidData, NoStock, Late, Selected }

        // One leg of the detour: distance in mm and drive time in continuous minutes.
        public readonly struct Leg
        {
            public readonly long DistanceMm;
            public readonly long Minutes;

            public Leg(long distanceMm, long minutes)
            {
                DistanceMm = distanceMm;
                Minutes = minutes;
            }
        }

        // Stock of one ball class in a warehouse; Count is in pieces.
        public readonly struct Stock
        {
            public readonly string BallClass;
            public readonly long Count;

            public Stock(string ballClass, long count)
            {
                BallClass = ballClass;
                Count = count;
            }
        }

        // A warehouse that can serve the requested ball class.
        public sealed class Warehouse
        {
            public string Id;
            public long OpenMinute;      // opening minute; arrival before it waits
            public long IssueMinutes;    // issue (wydanie) time in minutes, must be positive
            public Leg ToWarehouse;      // leg from the departure point to this warehouse
            public Leg FromWarehouse;    // leg from this warehouse back to the termin
            public IReadOnlyList<Stock> Stock;
        }

        // The chosen detour through one warehouse.
        public readonly struct Run : IEquatable<Run>
        {
            public readonly string WarehouseId;
            public readonly long TotalDistanceMm;   // both legs summed
            public readonly long ArriveMinute;      // arrival at the warehouse
            public readonly long WaitMinutes;       // waiting for opening, 0 when already open
            public readonly long IssueEndMinute;    // issue finished, return leg starts
            public readonly long ReturnMinute;      // back at the termin

            internal Run(
                string warehouseId,
                long totalDistanceMm,
                long arriveMinute,
                long waitMinutes,
                long issueEndMinute,
                long returnMinute)
            {
                WarehouseId = warehouseId;
                TotalDistanceMm = totalDistanceMm;
                ArriveMinute = arriveMinute;
                WaitMinutes = waitMinutes;
                IssueEndMinute = issueEndMinute;
                ReturnMinute = returnMinute;
            }

            public bool Equals(Run other) =>
                string.Equals(WarehouseId, other.WarehouseId, StringComparison.Ordinal) &&
                TotalDistanceMm == other.TotalDistanceMm &&
                ArriveMinute == other.ArriveMinute &&
                WaitMinutes == other.WaitMinutes &&
                IssueEndMinute == other.IssueEndMinute &&
                ReturnMinute == other.ReturnMinute;

            public override bool Equals(object obj) => obj is Run other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (WarehouseId == null ? 0 : StringComparer.Ordinal.GetHashCode(WarehouseId));
                    hash = hash * 31 + TotalDistanceMm.GetHashCode();
                    hash = hash * 31 + ArriveMinute.GetHashCode();
                    hash = hash * 31 + WaitMinutes.GetHashCode();
                    hash = hash * 31 + IssueEndMinute.GetHashCode();
                    hash = hash * 31 + ReturnMinute.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Run({WarehouseId}, dist {TotalDistanceMm} mm, arrive {ArriveMinute}, " +
                $"wait {WaitMinutes}, issueEnd {IssueEndMinute}, return {ReturnMinute})";
        }

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation; Unknown or
        /// Incompatible returns the verdict with no outcome and no run. Invalid identifiers,
        /// references, ranges or overflow of the distance sum yield <see cref="Outcome.InvalidData"/>.
        /// Warehouses without enough stock of <paramref name="ballClass"/> are skipped; when none
        /// qualifies the outcome is <see cref="Outcome.NoStock"/>, when candidates exist but every
        /// return misses <paramref name="deadlineMinute"/> it is <see cref="Outcome.Late"/>.
        /// A return exactly at the deadline is on time. Selection: shortest total distance,
        /// then earliest return, remaining ties by ordinal warehouse ID. Input collections
        /// are not mutated.
        /// </summary>
        public static (CargoFit.Verdict Fit, Outcome? Status, Run? Selection) Plan(
            CargoFit.Feature? declared,
            string ballClass,
            long requiredCount,
            long departureMinute,
            long deadlineMinute,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (!ValidId(ballClass) || requiredCount <= 0 ||
                departureMinute < 0 || deadlineMinute < 0 || warehouses == null)
                return (fit, Outcome.InvalidData, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var warehouse in warehouses)
            {
                if (warehouse == null || !ValidId(warehouse.Id) || !seen.Add(warehouse.Id) ||
                    warehouse.OpenMinute < 0 || warehouse.IssueMinutes <= 0 ||
                    warehouse.ToWarehouse.DistanceMm < 0 || warehouse.ToWarehouse.Minutes < 0 ||
                    warehouse.FromWarehouse.DistanceMm < 0 || warehouse.FromWarehouse.Minutes < 0 ||
                    warehouse.Stock == null)
                    return (fit, Outcome.InvalidData, null);

                var classes = new HashSet<string>(StringComparer.Ordinal);
                foreach (var stock in warehouse.Stock)
                {
                    if (!ValidId(stock.BallClass) || stock.Count < 0 || !classes.Add(stock.BallClass))
                        return (fit, Outcome.InvalidData, null);
                }
            }

            Run? best = null;
            bool anyCandidate = false;
            foreach (var warehouse in warehouses)
            {
                long available = 0;
                foreach (var stock in warehouse.Stock)
                    if (string.Equals(stock.BallClass, ballClass, StringComparison.Ordinal))
                        available = stock.Count;
                if (available < requiredCount) continue;
                anyCandidate = true;

                long totalDistanceMm;
                try
                {
                    totalDistanceMm = checked(warehouse.ToWarehouse.DistanceMm + warehouse.FromWarehouse.DistanceMm);
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }

                // Time chain in checked arithmetic; an overflow means the return is beyond
                // any representable deadline, so the variant simply cannot make it.
                long arriveMinute, issueEndMinute, returnMinute;
                try
                {
                    arriveMinute = checked(departureMinute + warehouse.ToWarehouse.Minutes);
                    long serviceStart = Math.Max(arriveMinute, warehouse.OpenMinute);
                    issueEndMinute = checked(serviceStart + warehouse.IssueMinutes);
                    returnMinute = checked(issueEndMinute + warehouse.FromWarehouse.Minutes);
                }
                catch (OverflowException)
                {
                    continue;
                }

                if (returnMinute > deadlineMinute) continue;

                var run = new Run(
                    warehouse.Id,
                    totalDistanceMm,
                    arriveMinute,
                    Math.Max(arriveMinute, warehouse.OpenMinute) - arriveMinute,
                    issueEndMinute,
                    returnMinute);

                if (!best.HasValue ||
                    run.TotalDistanceMm < best.Value.TotalDistanceMm ||
                    (run.TotalDistanceMm == best.Value.TotalDistanceMm && run.ReturnMinute < best.Value.ReturnMinute) ||
                    (run.TotalDistanceMm == best.Value.TotalDistanceMm && run.ReturnMinute == best.Value.ReturnMinute &&
                     string.CompareOrdinal(run.WarehouseId, best.Value.WarehouseId) < 0))
                    best = run;
            }

            if (!anyCandidate) return (fit, Outcome.NoStock, null);
            return (fit, best.HasValue ? Outcome.Selected : Outcome.Late, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
