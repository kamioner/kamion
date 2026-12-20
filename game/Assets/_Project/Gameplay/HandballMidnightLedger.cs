using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Groups paid handball tournament trips by payment day and hall in continuous
    /// simulation minutes using half-open day intervals [dayStart, dayEnd).
    /// A payment occurring exactly at midnight (multiple of 1440 minutes) belongs to the next day.
    /// Unpaid trips and costs assigned to them are skipped from the report rows and totals.
    /// All monetary amounts are PLN in grosze; fuel costs are supplied in grosze using the
    /// fixed fuel price from settings (D102, data rather than hard-coded constants).
    /// </summary>
    public static class HandballMidnightLedger
    {
        public const long MinutesPerDay = 24L * 60L;
        public const CargoFit.Feature RequiredCargoFeature = CargoFit.Feature.Pallets;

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
            public readonly long? PaidAtMinute; // null means unpaid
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
            public readonly long PaymentDay;
            public readonly long DayStartMinute;
            public readonly long DayEndMinute;
            public readonly string HallId;
            public readonly int TripCount;
            public readonly long RevenueGrosz;
            public readonly long CostGrosz;
            public readonly long BalanceGrosz;
            public readonly IReadOnlyList<string> TripIds;
            public readonly IReadOnlyList<string> CostIds;

            internal GroupRow(
                long paymentDay,
                long dayStartMinute,
                long dayEndMinute,
                string hallId,
                int tripCount,
                long revenueGrosz,
                long costGrosz,
                long balanceGrosz,
                List<string> tripIds,
                List<string> costIds)
            {
                PaymentDay = paymentDay;
                DayStartMinute = dayStartMinute;
                DayEndMinute = dayEndMinute;
                HallId = hallId;
                TripCount = tripCount;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
                BalanceGrosz = balanceGrosz;
                TripIds = tripIds.AsReadOnly();
                CostIds = costIds.AsReadOnly();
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
            public readonly string Reason;
            public readonly Report Output;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string reason,
                Report output)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures;
                Status = status;
                Reason = reason;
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
            public readonly long PaymentDay;
            public readonly long DayStartMinute;
            public readonly long DayEndMinute;
            public readonly string HallId;
            public readonly List<IndexedTrip> Trips = new List<IndexedTrip>();
            public readonly List<string> CostIds = new List<string>();
            public long RevenueGrosz;
            public long CostGrosz;

            public GroupAccumulator(long paymentDay, long dayStartMinute, long dayEndMinute, string hallId)
            {
                PaymentDay = paymentDay;
                DayStartMinute = dayStartMinute;
                DayEndMinute = dayEndMinute;
                HallId = hallId;
            }
        }

        private sealed class GroupKeyComparer : IEqualityComparer<(long PaymentDay, string HallId)>
        {
            public static readonly GroupKeyComparer Instance = new GroupKeyComparer();

            public bool Equals((long PaymentDay, string HallId) x, (long PaymentDay, string HallId) y) =>
                x.PaymentDay == y.PaymentDay &&
                string.Equals(x.HallId, y.HallId, StringComparison.Ordinal);

            public int GetHashCode((long PaymentDay, string HallId) obj)
            {
                unchecked
                {
                    int h1 = obj.PaymentDay.GetHashCode();
                    int h2 = StringComparer.Ordinal.GetHashCode(obj.HallId);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        /// <summary>
        /// Builds the midnight-aligned daily report of paid tournament trips grouped by payment day
        /// and hall (rows sorted by PaymentDay ascending, then HallId ordinal ascending).
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before validation.
        /// Structurally valid scenarios (including zero paid trips or negative net balance) return
        /// <see cref="Outcome.Settled"/>. Invalid IDs, references, ranges, nulls, or arithmetic overflows
        /// return <see cref="Outcome.InvalidData"/> with no report. Input collections are never mutated.
        /// </summary>
        public static Result Summarize(
            CargoFit.Feature? declared,
            IReadOnlyList<string> halls,
            IReadOnlyList<Trip> trips,
            IReadOnlyList<CostEntry> costs)
        {
            var fit = CargoFit.Check(RequiredCargoFeature, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
            {
                string blockReason = fit.Status == CargoFit.Verdict.Unknown
                    ? "Cargo pallet declaration is unknown or contains invalid flags."
                    : "Cargo declaration lacks required Pallets feature.";
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, blockReason, null);
            }

            if (halls == null)
                return Invalid(fit, "Halls collection is null.");
            if (trips == null)
                return Invalid(fit, "Trips collection is null.");
            if (costs == null)
                return Invalid(fit, "Costs collection is null.");

            var knownHalls = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                string hallId = halls[i];
                if (!IsValidId(hallId))
                    return Invalid(fit, "Hall ID is null, blank, or has leading/trailing whitespace.");
                if (!knownHalls.Add(hallId))
                    return Invalid(fit, "Duplicate hall ID.");
            }

            var seenTripIds = new HashSet<string>(StringComparer.Ordinal);
            var paidTripToGroup = new Dictionary<string, GroupAccumulator>(StringComparer.Ordinal);
            var groups = new Dictionary<(long PaymentDay, string HallId), GroupAccumulator>(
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
                        if (!IsValidId(trip.Id))
                            return Invalid(fit, "Trip ID is null, blank, or has leading/trailing whitespace.");
                        if (!seenTripIds.Add(trip.Id))
                            return Invalid(fit, "Duplicate trip ID.");
                        if (!IsValidId(trip.HallId) || !knownHalls.Contains(trip.HallId))
                            return Invalid(fit, "Trip references an unknown hall ID.");
                        if (trip.RevenueGrosz < 0)
                            return Invalid(fit, "Trip revenue cannot be negative.");

                        if (!trip.PaidAtMinute.HasValue)
                        {
                            skippedUnpaidTripCount++;
                            continue;
                        }

                        long paidAt = trip.PaidAtMinute.Value;
                        if (paidAt < 0)
                            return Invalid(fit, "Trip payment minute cannot be negative.");

                        // Half-open [dayStart, dayEnd): exact multiple of 1440 belongs to the next day.
                        long paymentDay = paidAt / MinutesPerDay;
                        long dayStart = paymentDay * MinutesPerDay;
                        long dayEnd = dayStart + MinutesPerDay;

                        var key = (paymentDay, trip.HallId);
                        if (!groups.TryGetValue(key, out GroupAccumulator group))
                        {
                            group = new GroupAccumulator(paymentDay, dayStart, dayEnd, trip.HallId);
                            groups.Add(key, group);
                        }

                        group.Trips.Add(new IndexedTrip(i, trip));
                        group.RevenueGrosz += trip.RevenueGrosz;
                        paidTripToGroup.Add(trip.Id, group);
                        paidTripCount++;
                    }

                    var seenCostIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < costs.Count; i++)
                    {
                        CostEntry cost = costs[i];
                        if (!IsValidId(cost.Id))
                            return Invalid(fit, "Cost ID is null, blank, or has leading/trailing whitespace.");
                        if (!seenCostIds.Add(cost.Id))
                            return Invalid(fit, "Duplicate cost ID.");
                        if (!IsValidId(cost.TripId) || !seenTripIds.Contains(cost.TripId))
                            return Invalid(fit, "Cost references an unknown trip ID.");
                        if (cost.AmountGrosz < 0)
                            return Invalid(fit, "Cost amount cannot be negative.");

                        if (paidTripToGroup.TryGetValue(cost.TripId, out GroupAccumulator group))
                        {
                            group.CostGrosz += cost.AmountGrosz;
                            group.CostIds.Add(cost.Id);
                        }
                        else
                        {
                            skippedUnpaidCostCount++;
                        }
                    }

                    var keys = new List<(long PaymentDay, string HallId)>(groups.Keys);
                    keys.Sort((a, b) =>
                    {
                        int dayOrder = a.PaymentDay.CompareTo(b.PaymentDay);
                        return dayOrder != 0
                            ? dayOrder
                            : string.CompareOrdinal(a.HallId, b.HallId);
                    });

                    var rows = new List<GroupRow>(keys.Count);
                    long totalRevenue = 0;
                    long totalCost = 0;

                    for (int k = 0; k < keys.Count; k++)
                    {
                        GroupAccumulator group = groups[keys[k]];
                        // Preserve chronological payment order; equal-minute ties keep input event order.
                        group.Trips.Sort((a, b) =>
                        {
                            int minuteOrder = a.Value.PaidAtMinute.Value.CompareTo(b.Value.PaidAtMinute.Value);
                            return minuteOrder != 0
                                ? minuteOrder
                                : a.EventIndex.CompareTo(b.EventIndex);
                        });

                        var tripIds = new List<string>(group.Trips.Count);
                        for (int j = 0; j < group.Trips.Count; j++)
                            tripIds.Add(group.Trips[j].Value.Id);

                        long balance = group.RevenueGrosz - group.CostGrosz;
                        totalRevenue += group.RevenueGrosz;
                        totalCost += group.CostGrosz;

                        rows.Add(new GroupRow(
                            group.PaymentDay,
                            group.DayStartMinute,
                            group.DayEndMinute,
                            group.HallId,
                            group.Trips.Count,
                            group.RevenueGrosz,
                            group.CostGrosz,
                            balance,
                            tripIds,
                            new List<string>(group.CostIds)));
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

                    return new Result(fit.Status, fit.Missing, Outcome.Settled, null, report);
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit, "Arithmetic overflow while computing day window or ledger totals.");
            }
        }

        private static Result Invalid(
            (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit,
            string reason) =>
            new Result(fit.Status, fit.Missing, Outcome.InvalidData, reason, null);

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
