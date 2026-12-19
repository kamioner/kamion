using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Groups paid table tennis tournament trips by hall and payment day in continuous
    /// simulation minutes using half-open day intervals [dayStart, dayEnd).
    /// A payment occurring exactly at midnight belongs to the next day.
    /// Unpaid trips and costs assigned to them are skipped.
    /// </summary>
    public static class TableTennisNightLedger
    {
        public const long MinutesPerDay = 24L * 60L;

        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Settled
        }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string HallId;
            public readonly long? PaidAtMinute;
            public readonly long RevenueGrosz;

            public Trip(string id, string hallId, long? paidAtMinute, long revenueGrosz)
            {
                Id = id;
                HallId = hallId;
                PaidAtMinute = paidAtMinute;
                RevenueGrosz = revenueGrosz;
            }
        }

        public readonly struct CostEntry
        {
            public readonly string Id;
            public readonly string TripId;
            public readonly long AmountGrosz;

            public CostEntry(string id, string tripId, long amountGrosz)
            {
                Id = id;
                TripId = tripId;
                AmountGrosz = amountGrosz;
            }
        }

        public sealed class GroupRow
        {
            public readonly string HallId;
            public readonly long PaymentDay;
            public readonly long DayStartMinute;
            public readonly long DayEndMinute;
            public readonly int TripCount;
            public readonly long RevenueGrosz;
            public readonly long CostGrosz;
            public readonly long BalanceGrosz;
            public readonly IReadOnlyList<string> TripIds;

            internal GroupRow(
                string hallId,
                long paymentDay,
                long dayStartMinute,
                long dayEndMinute,
                int tripCount,
                long revenueGrosz,
                long costGrosz,
                long balanceGrosz,
                List<string> tripIds)
            {
                HallId = hallId;
                PaymentDay = paymentDay;
                DayStartMinute = dayStartMinute;
                DayEndMinute = dayEndMinute;
                TripCount = tripCount;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
                BalanceGrosz = balanceGrosz;
                TripIds = tripIds.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<GroupRow> Rows;
            public readonly int PaidTripCount;
            public readonly int SkippedUnpaidTripCount;
            public readonly int SkippedUnpaidCostCount;
            public readonly long TotalRevenueGrosz;
            public readonly long TotalCostGrosz;
            public readonly long TotalBalanceGrosz;

            internal Report(
                List<GroupRow> rows,
                int paidTripCount,
                int skippedUnpaidTripCount,
                int skippedUnpaidCostCount,
                long totalRevenueGrosz,
                long totalCostGrosz,
                long totalBalanceGrosz)
            {
                Rows = rows.AsReadOnly();
                PaidTripCount = paidTripCount;
                SkippedUnpaidTripCount = skippedUnpaidTripCount;
                SkippedUnpaidCostCount = skippedUnpaidCostCount;
                TotalRevenueGrosz = totalRevenueGrosz;
                TotalCostGrosz = totalCostGrosz;
                TotalBalanceGrosz = totalBalanceGrosz;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome Status;
            public readonly Report Output;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                Report output)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures;
                Status = status;
                Output = output;
            }
        }

        private readonly struct IndexedTrip
        {
            public readonly int EventIndex;
            public readonly Trip Value;

            public IndexedTrip(int eventIndex, Trip value)
            {
                EventIndex = eventIndex;
                Value = value;
            }
        }

        private sealed class GroupAccumulator
        {
            public readonly string HallId;
            public readonly long PaymentDay;
            public readonly long DayStartMinute;
            public readonly long DayEndMinute;
            public readonly List<IndexedTrip> Trips = new List<IndexedTrip>();
            public long RevenueGrosz;
            public long CostGrosz;

            public GroupAccumulator(string hallId, long paymentDay, long dayStartMinute, long dayEndMinute)
            {
                HallId = hallId;
                PaymentDay = paymentDay;
                DayStartMinute = dayStartMinute;
                DayEndMinute = dayEndMinute;
            }
        }

        private sealed class GroupKeyComparer : IEqualityComparer<(string HallId, long PaymentDay)>
        {
            public static readonly GroupKeyComparer Instance = new GroupKeyComparer();

            public bool Equals((string HallId, long PaymentDay) x, (string HallId, long PaymentDay) y) =>
                x.PaymentDay == y.PaymentDay &&
                string.Equals(x.HallId, y.HallId, StringComparison.Ordinal);

            public int GetHashCode((string HallId, long PaymentDay) obj)
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(obj.HallId);
                    int h2 = obj.PaymentDay.GetHashCode();
                    return (h1 * 397) ^ h2;
                }
            }
        }

        /// <summary>
        /// Builds the midnight-aligned ledger of paid trips grouped by hall and payment day.
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before validation.
        /// Structurally valid inputs (including zero paid trips or negative net balance) return
        /// <see cref="Outcome.Settled"/>; invalid IDs, references, ranges, nulls, or overflows return
        /// <see cref="Outcome.InvalidData"/> without a report. Input collections are never mutated.
        /// </summary>
        public static Result Summarize(
            CargoFit.Feature? declared,
            IReadOnlyList<string> halls,
            IReadOnlyList<Trip> trips,
            IReadOnlyList<CostEntry> costs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null);

            if (halls == null || trips == null || costs == null)
                return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

            var knownHalls = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                string hallId = halls[i];
                if (!IsValidId(hallId) || !knownHalls.Add(hallId))
                    return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
            }

            var tripToGroup = new Dictionary<string, GroupAccumulator>(StringComparer.Ordinal);
            var seenTripIds = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(string HallId, long PaymentDay), GroupAccumulator>(
                GroupKeyComparer.Instance);

            int paidTripCount = 0;
            int skippedUnpaidTripCount = 0;
            int skippedUnpaidCostCount = 0;

            try
            {
                checked
                {
                    for (int i = 0; i < trips.Count; i++)
                    {
                        Trip trip = trips[i];
                        if (!IsValidId(trip.Id) || !seenTripIds.Add(trip.Id))
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
                        if (!IsValidId(trip.HallId) || !knownHalls.Contains(trip.HallId))
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
                        if (trip.RevenueGrosz < 0)
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

                        if (!trip.PaidAtMinute.HasValue)
                        {
                            skippedUnpaidTripCount++;
                            continue;
                        }

                        long paidAt = trip.PaidAtMinute.Value;
                        if (paidAt < 0)
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

                        long paymentDay = paidAt / MinutesPerDay;
                        long dayStart = paymentDay * MinutesPerDay;
                        long dayEnd = dayStart + MinutesPerDay;

                        var key = (trip.HallId, paymentDay);
                        if (!groups.TryGetValue(key, out GroupAccumulator group))
                        {
                            group = new GroupAccumulator(trip.HallId, paymentDay, dayStart, dayEnd);
                            groups.Add(key, group);
                        }

                        group.Trips.Add(new IndexedTrip(i, trip));
                        group.RevenueGrosz += trip.RevenueGrosz;
                        tripToGroup.Add(trip.Id, group);
                        paidTripCount++;
                    }

                    var seenCostIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < costs.Count; i++)
                    {
                        CostEntry cost = costs[i];
                        if (!IsValidId(cost.Id) || !seenCostIds.Add(cost.Id))
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
                        if (!IsValidId(cost.TripId) || !seenTripIds.Contains(cost.TripId))
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
                        if (cost.AmountGrosz < 0)
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

                        if (tripToGroup.TryGetValue(cost.TripId, out GroupAccumulator group))
                            group.CostGrosz += cost.AmountGrosz;
                        else
                            skippedUnpaidCostCount++;
                    }

                    var keys = new List<(string HallId, long PaymentDay)>(groups.Keys);
                    keys.Sort((a, b) =>
                    {
                        int h = string.CompareOrdinal(a.HallId, b.HallId);
                        return h != 0 ? h : a.PaymentDay.CompareTo(b.PaymentDay);
                    });

                    var rows = new List<GroupRow>(keys.Count);
                    long totalRevenue = 0;
                    long totalCost = 0;

                    for (int k = 0; k < keys.Count; k++)
                    {
                        GroupAccumulator group = groups[keys[k]];
                        // Preserve payment chronological order; equal-minute ties keep input event order.
                        group.Trips.Sort((a, b) =>
                        {
                            int t = a.Value.PaidAtMinute.Value.CompareTo(b.Value.PaidAtMinute.Value);
                            return t != 0 ? t : a.EventIndex.CompareTo(b.EventIndex);
                        });

                        var tripIds = new List<string>(group.Trips.Count);
                        for (int j = 0; j < group.Trips.Count; j++)
                            tripIds.Add(group.Trips[j].Value.Id);

                        long balance = group.RevenueGrosz - group.CostGrosz;
                        totalRevenue += group.RevenueGrosz;
                        totalCost += group.CostGrosz;

                        rows.Add(new GroupRow(
                            group.HallId,
                            group.PaymentDay,
                            group.DayStartMinute,
                            group.DayEndMinute,
                            group.Trips.Count,
                            group.RevenueGrosz,
                            group.CostGrosz,
                            balance,
                            tripIds));
                    }

                    long totalBalance = totalRevenue - totalCost;
                    var report = new Report(
                        rows,
                        paidTripCount,
                        skippedUnpaidTripCount,
                        skippedUnpaidCostCount,
                        totalRevenue,
                        totalCost,
                        totalBalance);

                    return new Result(fit.Status, fit.Missing, Outcome.Settled, report);
                }
            }
            catch (OverflowException)
            {
                return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
