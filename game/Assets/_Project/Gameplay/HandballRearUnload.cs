using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10111 · Dostęp do palet od tyłu: dla niezależnych rzędów naczepy liczonych od drzwi
    // i kolejności hal wskazuje na każdym postoju palety, które trzeba chwilowo wyjąć, by
    // dostać się do dostawy. Usuwa dostarczone, odtwarza kolejność reszty. Wspólną
    // przeszkodę liczy raz na postój. Przed operacją wywołuje CargoFit.Check(Pallets, declared);
    // przy Unknown/Incompatible zwraca werdykt bez wyniku. Nie zmienia wejścia. Rozróżnia błędne
    // dane (InvalidData) i niewykonalność (Infeasible). Kolejność zdarzeń zachowana; pozostałe
    // remisy rozstrzygane po ID ordinal. Sprawdza identyfikatory, odwołania, zakresy
    // i przepełnienia. Czysty C#, bez zależności poza biblioteką standardową i CargoFit.
    public static class HandballRearUnload
    {
        public readonly struct Pallet : IEquatable<Pallet>
        {
            public readonly string Id;
            public readonly string HallId;

            public Pallet(string id, string hallId)
            {
                Id = id;
                HallId = hallId;
            }

            public bool Equals(Pallet other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                string.Equals(HallId, other.HallId, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is Pallet other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h1 = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    int h2 = HallId == null ? 0 : StringComparer.Ordinal.GetHashCode(HallId);
                    return (h1 * 397) ^ h2;
                }
            }

            public override string ToString() => $"{Id}({HallId})";
        }

        // PalletsFromDoor[0] is the pallet nearest the trailer door; the last entry is deepest.
        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> PalletsFromDoor;

            public Row(string id, IReadOnlyList<Pallet> palletsFromDoor)
            {
                Id = id;
                PalletsFromDoor = palletsFromDoor;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Complete
        }

        public sealed class RowState
        {
            public readonly string RowId;
            public readonly IReadOnlyList<string> TemporarilyRemovedPalletIds;
            public readonly IReadOnlyList<string> DeliveredPalletIds;
            public readonly IReadOnlyList<string> RemainingPalletIds;

            internal RowState(
                string rowId,
                IReadOnlyList<string> temporarilyRemovedPalletIds,
                IReadOnlyList<string> deliveredPalletIds,
                IReadOnlyList<string> remainingPalletIds)
            {
                RowId = rowId;
                TemporarilyRemovedPalletIds = temporarilyRemovedPalletIds;
                DeliveredPalletIds = deliveredPalletIds;
                RemainingPalletIds = remainingPalletIds;
            }
        }

        public sealed class StopPlan
        {
            public readonly int StopIndex;
            public readonly string HallId;
            public readonly IReadOnlyList<string> TemporarilyRemovedPalletIds;
            public readonly IReadOnlyList<string> DeliveredPalletIds;
            public readonly IReadOnlyList<RowState> Rows;
            public readonly long TemporaryRemovalCount;
            public readonly long DeliveredCount;

            internal StopPlan(
                int stopIndex,
                string hallId,
                IReadOnlyList<string> temporarilyRemovedPalletIds,
                IReadOnlyList<string> deliveredPalletIds,
                IReadOnlyList<RowState> rows)
            {
                StopIndex = stopIndex;
                HallId = hallId;
                TemporarilyRemovedPalletIds = temporarilyRemovedPalletIds;
                DeliveredPalletIds = deliveredPalletIds;
                Rows = rows;
                TemporaryRemovalCount = temporarilyRemovedPalletIds.Count;
                DeliveredCount = deliveredPalletIds.Count;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly string ErrorCode;
            public readonly IReadOnlyList<StopPlan> Stops;
            public readonly IReadOnlyList<RowState> FinalRows;
            public readonly IReadOnlyList<string> UnvisitedHallIds;
            public readonly IReadOnlyList<string> UndeliveredPalletIds;
            public readonly long TotalTemporaryRemovals;
            public readonly long PeakTemporaryRemovals;
            public readonly long TotalDeliveredPallets;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                string errorCode = null,
                IReadOnlyList<StopPlan> stops = null,
                IReadOnlyList<RowState> finalRows = null,
                IReadOnlyList<string> unvisitedHallIds = null,
                IReadOnlyList<string> undeliveredPalletIds = null,
                long totalTemporaryRemovals = 0L,
                long peakTemporaryRemovals = 0L,
                long totalDeliveredPallets = 0L)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                ErrorCode = errorCode;
                Stops = stops ?? Array.Empty<StopPlan>();
                FinalRows = finalRows ?? Array.Empty<RowState>();
                UnvisitedHallIds = unvisitedHallIds ?? Array.Empty<string>();
                UndeliveredPalletIds = undeliveredPalletIds ?? Array.Empty<string>();
                TotalTemporaryRemovals = totalTemporaryRemovals;
                PeakTemporaryRemovals = peakTemporaryRemovals;
                TotalDeliveredPallets = totalDeliveredPallets;
            }

            public bool HasPlan => State == Status.Complete;
        }

        private sealed class WorkingRow
        {
            public readonly string Id;
            public List<Pallet> Pallets;

            public WorkingRow(string id, List<Pallet> pallets)
            {
                Id = id;
                Pallets = pallets;
            }
        }

        /// <summary>
        /// Plans rear-door pallet unloading across independent trailer rows for the ordered
        /// hall stops in <paramref name="hallOrder"/>. At each stop, in every row, every foreign
        /// pallet ahead of the deepest pallet for that hall (counting any shared obstacle once
        /// per stop) is temporarily removed; delivered pallets are taken out and the relative
        /// order of the rest is restored from the door inward. Calls
        /// <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before
        /// inspecting any manifest data; Unknown or Incompatible returns the verdict without
        /// a plan. Input collections are never mutated. Stops preserve event order from
        /// <paramref name="hallOrder"/>; rows are ordered by ordinal ID. Stop-level unique
        /// pallet lists are sorted by ordinal ID so a shared obstacle at a stop is counted once.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Row> rows,
            IReadOnlyList<string> hallOrder)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (rows == null)
                return Invalid(fit.Status, fit.Missing, "rows_null");
            if (hallOrder == null)
                return Invalid(fit.Status, fit.Missing, "hall_order_null");

            int rowCount = rows.Count;
            int hallCount = hallOrder.Count;
            if (rowCount < 0)
                return Invalid(fit.Status, fit.Missing, "rows_count_negative");
            if (hallCount < 0)
                return Invalid(fit.Status, fit.Missing, "hall_order_count_negative");

            var routeSet = new HashSet<string>(StringComparer.Ordinal);
            var route = new List<string>(hallCount);
            for (int i = 0; i < hallCount; i++)
            {
                string hallId = hallOrder[i];
                if (!IsValidId(hallId))
                    return Invalid(fit.Status, fit.Missing, "invalid_hall_id");
                if (!routeSet.Add(hallId))
                    return Invalid(fit.Status, fit.Missing, "duplicate_hall_id");
                route.Add(hallId);
            }

            var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
            var seenPalletIds = new HashSet<string>(StringComparer.Ordinal);
            var workingRows = new List<WorkingRow>(rowCount);
            var unvisitedHalls = new HashSet<string>(StringComparer.Ordinal);
            var undeliveredPallets = new List<string>();
            long totalManifestPallets = 0L;

            try
            {
                for (int r = 0; r < rowCount; r++)
                {
                    Row row = rows[r];
                    if (!IsValidId(row.Id))
                        return Invalid(fit.Status, fit.Missing, "invalid_row_id");
                    if (!seenRowIds.Add(row.Id))
                        return Invalid(fit.Status, fit.Missing, "duplicate_row_id");
                    if (row.PalletsFromDoor == null)
                        return Invalid(fit.Status, fit.Missing, "row_pallets_null");

                    int palletCount = row.PalletsFromDoor.Count;
                    if (palletCount < 0)
                        return Invalid(fit.Status, fit.Missing, "row_pallets_count_negative");

                    totalManifestPallets = checked(totalManifestPallets + palletCount);

                    var rowPallets = new List<Pallet>(palletCount);
                    for (int i = 0; i < palletCount; i++)
                    {
                        Pallet pallet = row.PalletsFromDoor[i];
                        if (!IsValidId(pallet.Id))
                            return Invalid(fit.Status, fit.Missing, "invalid_pallet_id");
                        if (!IsValidId(pallet.HallId))
                            return Invalid(fit.Status, fit.Missing, "invalid_pallet_hall_id");
                        if (!seenPalletIds.Add(pallet.Id))
                            return Invalid(fit.Status, fit.Missing, "duplicate_pallet_id");

                        rowPallets.Add(pallet);
                        if (!routeSet.Contains(pallet.HallId))
                        {
                            unvisitedHalls.Add(pallet.HallId);
                            undeliveredPallets.Add(pallet.Id);
                        }
                    }

                    workingRows.Add(new WorkingRow(row.Id, rowPallets));
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing, "overflow");
            }

            if (unvisitedHalls.Count > 0)
            {
                var missingHalls = ToSortedReadOnly(unvisitedHalls);
                undeliveredPallets.Sort(StringComparer.Ordinal);
                return new Result(
                    Status.Infeasible,
                    fit.Status,
                    fit.Missing,
                    errorCode: "hall_not_in_route",
                    unvisitedHallIds: missingHalls,
                    undeliveredPalletIds: undeliveredPallets.AsReadOnly());
            }

            // Independent rows have no event ordering between them; break ties by ordinal ID.
            workingRows.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            var stops = new List<StopPlan>(route.Count);
            long totalRemoved = 0L;
            long peakRemoved = 0L;
            long totalDelivered = 0L;

            try
            {
                for (int s = 0; s < route.Count; s++)
                {
                    string targetHall = route[s];
                    var stopRemovedSet = new HashSet<string>(StringComparer.Ordinal);
                    var stopDeliveredSet = new HashSet<string>(StringComparer.Ordinal);
                    var rowStates = new List<RowState>(workingRows.Count);

                    for (int r = 0; r < workingRows.Count; r++)
                    {
                        WorkingRow workingRow = workingRows[r];
                        List<Pallet> current = workingRow.Pallets;
                        int lastIndex = -1;
                        for (int i = current.Count - 1; i >= 0; i--)
                        {
                            if (string.Equals(current[i].HallId, targetHall, StringComparison.Ordinal))
                            {
                                lastIndex = i;
                                break;
                            }
                        }

                        if (lastIndex < 0)
                        {
                            rowStates.Add(new RowState(
                                workingRow.Id,
                                Array.Empty<string>(),
                                Array.Empty<string>(),
                                SnapshotIds(current)));
                            continue;
                        }

                        var rowRemoved = new List<string>();
                        var rowDelivered = new List<string>();
                        var nextPallets = new List<Pallet>(current.Count);

                        // Scan once up to the deepest target pallet so every shared obstacle
                        // ahead of multiple target pallets is removed and counted once.
                        for (int i = 0; i <= lastIndex; i++)
                        {
                            Pallet pallet = current[i];
                            if (string.Equals(pallet.HallId, targetHall, StringComparison.Ordinal))
                            {
                                rowDelivered.Add(pallet.Id);
                                stopDeliveredSet.Add(pallet.Id);
                            }
                            else
                            {
                                rowRemoved.Add(pallet.Id);
                                stopRemovedSet.Add(pallet.Id);
                                nextPallets.Add(pallet);
                            }
                        }

                        for (int i = lastIndex + 1; i < current.Count; i++)
                            nextPallets.Add(current[i]);

                        workingRow.Pallets = nextPallets;
                        rowStates.Add(new RowState(
                            workingRow.Id,
                            ToReadOnly(rowRemoved),
                            ToReadOnly(rowDelivered),
                            SnapshotIds(nextPallets)));
                    }

                    var stopRemovedIds = ToSortedReadOnly(stopRemovedSet);
                    var stopDeliveredIds = ToSortedReadOnly(stopDeliveredSet);

                    totalRemoved = checked(totalRemoved + stopRemovedIds.Count);
                    totalDelivered = checked(totalDelivered + stopDeliveredIds.Count);
                    if (stopRemovedIds.Count > peakRemoved)
                        peakRemoved = stopRemovedIds.Count;

                    stops.Add(new StopPlan(
                        s,
                        targetHall,
                        stopRemovedIds,
                        stopDeliveredIds,
                        rowStates.AsReadOnly()));
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing, "overflow");
            }

            if (totalDelivered != totalManifestPallets)
                return Invalid(fit.Status, fit.Missing, "conservation_mismatch");

            var finalRows = new List<RowState>(workingRows.Count);
            for (int r = 0; r < workingRows.Count; r++)
            {
                finalRows.Add(new RowState(
                    workingRows[r].Id,
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    SnapshotIds(workingRows[r].Pallets)));
            }

            return new Result(
                Status.Complete,
                fit.Status,
                fit.Missing,
                stops: stops.AsReadOnly(),
                finalRows: finalRows.AsReadOnly(),
                totalTemporaryRemovals: totalRemoved,
                peakTemporaryRemovals: peakRemoved,
                totalDeliveredPallets: totalDelivered);
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, missing);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing,
            string errorCode) =>
            new Result(Status.InvalidData, verdict, missing, errorCode: errorCode);

        private static IReadOnlyList<string> SnapshotIds(List<Pallet> pallets)
        {
            if (pallets.Count == 0)
                return Array.Empty<string>();
            var ids = new string[pallets.Count];
            for (int i = 0; i < pallets.Count; i++)
                ids[i] = pallets[i].Id;
            return Array.AsReadOnly(ids);
        }

        private static IReadOnlyList<string> ToReadOnly(List<string> values) =>
            values.Count == 0 ? Array.Empty<string>() : values.AsReadOnly();

        private static IReadOnlyList<string> ToSortedReadOnly(HashSet<string> values)
        {
            if (values.Count == 0)
                return Array.Empty<string>();
            var array = new string[values.Count];
            values.CopyTo(array);
            Array.Sort(array, StringComparer.Ordinal);
            return Array.AsReadOnly(array);
        }
    }
}
