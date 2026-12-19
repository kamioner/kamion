using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    /// <summary>
    /// B-9714: Computes released and retained deposits (kaucje, PLN in grosze) for issued
    /// table-tennis tables and return events up to a settlement moment (inclusive).
    /// Pure C# model; depends only on <see cref="CargoFit"/> (read-only).
    /// </summary>
    public static class TableTennisTableBond
    {
        public sealed class ManifestEntry
        {
            public string TableId { get; }
            public long BondGr { get; }
            public double IssuedAtMin { get; }

            public ManifestEntry(string tableId, long bondGr, double issuedAtMin)
            {
                TableId = tableId;
                BondGr = bondGr;
                IssuedAtMin = issuedAtMin;
            }
        }

        public sealed class ReturnEvent
        {
            public string EventId { get; }
            public string TableId { get; }
            public double ReturnedAtMin { get; }

            public ReturnEvent(string eventId, string tableId, double returnedAtMin)
            {
                EventId = eventId;
                TableId = tableId;
                ReturnedAtMin = returnedAtMin;
            }
        }

        public enum TableStatus
        {
            Released,
            Retained
        }

        public sealed class TableSettlement
        {
            public string TableId { get; }
            public long BondGr { get; }
            public double IssuedAtMin { get; }
            public bool ReturnedInTime { get; }
            public string ReturnEventId { get; }
            public double? ReturnedAtMin { get; }
            public long ReleasedGr { get; }
            public long RetainedGr { get; }
            public TableStatus Status { get; }

            internal TableSettlement(
                string tableId,
                long bondGr,
                double issuedAtMin,
                bool returnedInTime,
                string returnEventId,
                double? returnedAtMin,
                long releasedGr,
                long retainedGr,
                TableStatus status)
            {
                TableId = tableId;
                BondGr = bondGr;
                IssuedAtMin = issuedAtMin;
                ReturnedInTime = returnedInTime;
                ReturnEventId = returnEventId;
                ReturnedAtMin = returnedAtMin;
                ReleasedGr = releasedGr;
                RetainedGr = retainedGr;
                Status = status;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Settled
        }

        public sealed class Result
        {
            public Status Status { get; }
            public CargoFit.Verdict FitVerdict { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public bool HasResult { get; }
            public string Reason { get; }
            public double SettlementAtMin { get; }
            public long TotalBondGr { get; }
            public long ReleasedGr { get; }
            public long RetainedGr { get; }
            public bool SumPreserved { get; }
            public IReadOnlyList<TableSettlement> Tables { get; }
            public IReadOnlyList<string> AcceptedReturnEventIds { get; }
            public IReadOnlyList<string> LateReturnEventIds { get; }

            internal Result(
                Status status,
                CargoFit.Verdict fitVerdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                bool hasResult,
                string reason,
                double settlementAtMin,
                long totalBondGr,
                long releasedGr,
                long retainedGr,
                bool sumPreserved,
                IReadOnlyList<TableSettlement> tables,
                IReadOnlyList<string> acceptedReturnEventIds,
                IReadOnlyList<string> lateReturnEventIds)
            {
                Status = status;
                FitVerdict = fitVerdict;
                MissingFeatures = missingFeatures;
                HasResult = hasResult;
                Reason = reason;
                SettlementAtMin = settlementAtMin;
                TotalBondGr = totalBondGr;
                ReleasedGr = releasedGr;
                RetainedGr = retainedGr;
                SumPreserved = sumPreserved;
                Tables = tables;
                AcceptedReturnEventIds = acceptedReturnEventIds;
                LateReturnEventIds = lateReturnEventIds;
            }

            internal static Result FromFit(
                Status status,
                CargoFit.Verdict fitVerdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                string reason)
            {
                return new Result(
                    status,
                    fitVerdict,
                    CopyMissing(missingFeatures),
                    false,
                    reason,
                    0.0,
                    0L,
                    0L,
                    0L,
                    false,
                    Array.Empty<TableSettlement>(),
                    Array.Empty<string>(),
                    Array.Empty<string>());
            }

            internal static Result Failure(Status status, CargoFit.Verdict fitVerdict, string reason)
            {
                return new Result(
                    status,
                    fitVerdict,
                    Array.Empty<CargoFit.Feature>(),
                    false,
                    reason,
                    0.0,
                    0L,
                    0L,
                    0L,
                    false,
                    Array.Empty<TableSettlement>(),
                    Array.Empty<string>(),
                    Array.Empty<string>());
            }
        }

        /// <summary>
        /// Settles deposits for all issued tables in <paramref name="manifest"/> at <paramref name="settlementAtMin"/>.
        /// A return with ReturnedAtMin &lt;= settlementAtMin releases the table's bond; a return strictly after
        /// settlementAtMin leaves the bond retained. Any duplicate return for the same table is rejected as Infeasible.
        /// </summary>
        public static Result Settle(
            CargoFit.Feature? declared,
            double settlementAtMin,
            IReadOnlyList<ManifestEntry> manifest,
            IReadOnlyList<ReturnEvent> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return Result.FromFit(Status.Unknown, fit.Status, fit.Missing, "cargo_fit_unknown");
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return Result.FromFit(Status.Incompatible, fit.Status, fit.Missing, "cargo_fit_incompatible");

            if (!IsValidMinutes(settlementAtMin))
                return Result.Failure(Status.InvalidData, fit.Status, "invalid_settlement_time");
            if (manifest == null)
                return Result.Failure(Status.InvalidData, fit.Status, "null_manifest");
            if (returns == null)
                return Result.Failure(Status.InvalidData, fit.Status, "null_returns");

            double normalizedSettlement = NormalizeZero(settlementAtMin);

            // 1. Structural validation of manifest (InvalidData).
            var manifestById = new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);
            long totalBondGr = 0L;
            for (int i = 0; i < manifest.Count; i++)
            {
                ManifestEntry entry = manifest[i];
                if (entry == null)
                    return Result.Failure(Status.InvalidData, fit.Status, "null_manifest_entry");
                if (!IsValidId(entry.TableId))
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_table_id");
                if (entry.BondGr <= 0L)
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_bond_amount:" + entry.TableId);
                if (!IsValidMinutes(entry.IssuedAtMin))
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_issue_time:" + entry.TableId);
                if (manifestById.ContainsKey(entry.TableId))
                    return Result.Failure(Status.InvalidData, fit.Status, "duplicate_table_id:" + entry.TableId);

                try
                {
                    totalBondGr = checked(totalBondGr + entry.BondGr);
                }
                catch (OverflowException)
                {
                    return Result.Failure(Status.InvalidData, fit.Status, "bond_total_overflow");
                }

                manifestById.Add(entry.TableId, entry);
            }

            // 2. Structural validation of return events (InvalidData).
            var seenEventIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < returns.Count; i++)
            {
                ReturnEvent ev = returns[i];
                if (ev == null)
                    return Result.Failure(Status.InvalidData, fit.Status, "null_return_event");
                if (!IsValidId(ev.EventId))
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_event_id");
                if (!IsValidId(ev.TableId))
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_return_table_id:" + ev.EventId);
                if (!IsValidMinutes(ev.ReturnedAtMin))
                    return Result.Failure(Status.InvalidData, fit.Status, "invalid_return_time:" + ev.EventId);
                if (!seenEventIds.Add(ev.EventId))
                    return Result.Failure(Status.InvalidData, fit.Status, "duplicate_event_id:" + ev.EventId);
                if (!manifestById.ContainsKey(ev.TableId))
                    return Result.Failure(Status.InvalidData, fit.Status, "unknown_table:" + ev.TableId);
            }

            // 3. Domain feasibility checks (Infeasible).
            foreach (KeyValuePair<string, ManifestEntry> pair in manifestById)
            {
                if (NormalizeZero(pair.Value.IssuedAtMin) > normalizedSettlement)
                    return Result.Failure(Status.Infeasible, fit.Status, "issue_after_settlement:" + pair.Key);
            }

            var returnByTable = new Dictionary<string, ReturnEvent>(StringComparer.Ordinal);
            var acceptedReturnEventIds = new List<string>();
            var lateReturnEventIds = new List<string>();

            for (int i = 0; i < returns.Count; i++)
            {
                ReturnEvent ev = returns[i];
                ManifestEntry entry = manifestById[ev.TableId];
                double issuedAt = NormalizeZero(entry.IssuedAtMin);
                double returnedAt = NormalizeZero(ev.ReturnedAtMin);

                if (returnedAt < issuedAt)
                    return Result.Failure(Status.Infeasible, fit.Status, "return_before_issue:" + ev.EventId);

                if (returnByTable.ContainsKey(ev.TableId))
                    return Result.Failure(Status.Infeasible, fit.Status, "duplicate_return:" + ev.TableId + ":" + ev.EventId);

                returnByTable.Add(ev.TableId, ev);

                if (returnedAt <= normalizedSettlement)
                    acceptedReturnEventIds.Add(ev.EventId);
                else
                    lateReturnEventIds.Add(ev.EventId);
            }

            // 4. Compute per-table settlement ordered by TableId ordinal for determinism.
            var sortedTableIds = new List<string>(manifestById.Keys);
            sortedTableIds.Sort(StringComparer.Ordinal);

            var settlements = new List<TableSettlement>(sortedTableIds.Count);
            long releasedGr = 0L;
            long retainedGr = 0L;

            for (int i = 0; i < sortedTableIds.Count; i++)
            {
                string tableId = sortedTableIds[i];
                ManifestEntry entry = manifestById[tableId];
                double issuedAt = NormalizeZero(entry.IssuedAtMin);

                ReturnEvent matchedReturn;
                bool hasReturn = returnByTable.TryGetValue(tableId, out matchedReturn);
                bool returnedInTime = hasReturn && NormalizeZero(matchedReturn.ReturnedAtMin) <= normalizedSettlement;

                long tableReleasedGr = returnedInTime ? entry.BondGr : 0L;
                long tableRetainedGr = returnedInTime ? 0L : entry.BondGr;

                try
                {
                    releasedGr = checked(releasedGr + tableReleasedGr);
                    retainedGr = checked(retainedGr + tableRetainedGr);
                }
                catch (OverflowException)
                {
                    return Result.Failure(Status.InvalidData, fit.Status, "bond_sum_overflow");
                }

                settlements.Add(new TableSettlement(
                    tableId,
                    entry.BondGr,
                    issuedAt,
                    returnedInTime,
                    returnedInTime ? matchedReturn.EventId : null,
                    returnedInTime ? (double?)NormalizeZero(matchedReturn.ReturnedAtMin) : null,
                    tableReleasedGr,
                    tableRetainedGr,
                    returnedInTime ? TableStatus.Released : TableStatus.Retained));
            }

            long combinedGr;
            try
            {
                combinedGr = checked(releasedGr + retainedGr);
            }
            catch (OverflowException)
            {
                return Result.Failure(Status.InvalidData, fit.Status, "bond_sum_overflow");
            }

            bool sumPreserved = combinedGr == totalBondGr;
            if (!sumPreserved)
                return Result.Failure(Status.InvalidData, fit.Status, "sum_mismatch");

            return new Result(
                Status.Settled,
                fit.Status,
                Array.Empty<CargoFit.Feature>(),
                true,
                "settled",
                normalizedSettlement,
                totalBondGr,
                releasedGr,
                retainedGr,
                true,
                new ReadOnlyCollection<TableSettlement>(settlements),
                new ReadOnlyCollection<string>(acceptedReturnEventIds),
                new ReadOnlyCollection<string>(lateReturnEventIds));
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static bool IsValidMinutes(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0.0;
        }

        private static double NormalizeZero(double value)
        {
            return value == 0.0 ? 0.0 : value;
        }

        private static IReadOnlyList<CargoFit.Feature> CopyMissing(IReadOnlyList<CargoFit.Feature> missing)
        {
            if (missing == null || missing.Count == 0)
                return Array.Empty<CargoFit.Feature>();

            var copy = new CargoFit.Feature[missing.Count];
            for (int i = 0; i < missing.Count; i++)
                copy[i] = missing[i];
            return new ReadOnlyCollection<CargoFit.Feature>(copy);
        }
    }
}
