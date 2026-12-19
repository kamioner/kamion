using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Compares rack placement in each cargo row (from door inward) against the unloading plan.
    /// For every rack, identifies the nearest preceding rack in the same row assigned to a later stop.
    /// Racks sharing the same stop do not block one another.
    /// Pure C# domain model with no engine dependencies beyond <see cref="CargoFit"/>.
    /// </summary>
    public static class PotteryRunAccess
    {
        /// <summary>Single rack assigned to a delivery stop.</summary>
        public readonly struct Rack
        {
            public string Id { get; }
            public string StopId { get; }

            public Rack(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        /// <summary>Cargo row ordered from the door (index 0) inward.</summary>
        public readonly struct Row
        {
            public string Id { get; }
            public IReadOnlyList<Rack> RacksFromDoor { get; }

            public Row(string id, IReadOnlyList<Rack> racksFromDoor)
            {
                Id = id;
                RacksFromDoor = racksFromDoor;
            }
        }

        /// <summary>Outcome of evaluating rack access for a pallet run.</summary>
        public enum Outcome
        {
            InvalidData,
            Infeasible,
            Accessible,
            Blocked
        }

        /// <summary>Access evaluation for a single rack within its row.</summary>
        public sealed class RackStatus
        {
            public string RackId { get; }
            public string StopId { get; }
            public int DepthIndex { get; }
            public int StopOrderIndex { get; }
            public string NearestBlockerId { get; }
            public string NearestBlockerStopId { get; }
            public int? NearestBlockerDepthIndex { get; }
            public int? NearestBlockerStopOrderIndex { get; }
            public bool IsBlocked => NearestBlockerId != null;

            internal RackStatus(
                string rackId,
                string stopId,
                int depthIndex,
                int stopOrderIndex,
                string nearestBlockerId,
                string nearestBlockerStopId,
                int? nearestBlockerDepthIndex,
                int? nearestBlockerStopOrderIndex)
            {
                RackId = rackId;
                StopId = stopId;
                DepthIndex = depthIndex;
                StopOrderIndex = stopOrderIndex;
                NearestBlockerId = nearestBlockerId;
                NearestBlockerStopId = nearestBlockerStopId;
                NearestBlockerDepthIndex = nearestBlockerDepthIndex;
                NearestBlockerStopOrderIndex = nearestBlockerStopOrderIndex;
            }
        }

        /// <summary>Access evaluation for a single row from the door inward.</summary>
        public sealed class RowReport
        {
            public string RowId { get; }
            public IReadOnlyList<RackStatus> Racks { get; }
            public int BlockedCount { get; }
            public bool HasBlockers => BlockedCount > 0;

            internal RowReport(string rowId, RackStatus[] racks, int blockedCount)
            {
                RowId = rowId;
                Racks = Array.AsReadOnly(racks);
                BlockedCount = blockedCount;
            }
        }

        /// <summary>Full evaluation report for a run. Null when CargoFit rejects the run.</summary>
        public sealed class Report
        {
            public Outcome Status { get; }
            public string Error { get; }
            public IReadOnlyList<string> MissingStops { get; }
            public IReadOnlyList<RowReport> Rows { get; }
            public IReadOnlyList<string> BlockedRackIds { get; }
            public int TotalRackCount { get; }
            public int BlockedRackCount { get; }
            public bool IsAccessible => Status == Outcome.Accessible;

            internal Report(
                Outcome status,
                string error,
                string[] missingStops,
                RowReport[] rows,
                string[] blockedRackIds,
                int totalRackCount,
                int blockedRackCount)
            {
                Status = status;
                Error = error;
                MissingStops = Array.AsReadOnly(missingStops);
                Rows = Array.AsReadOnly(rows);
                BlockedRackIds = Array.AsReadOnly(blockedRackIds);
                TotalRackCount = totalRackCount;
                BlockedRackCount = blockedRackCount;
            }
        }

        /// <summary>
        /// Checks <see cref="CargoFit.Feature.Pallets"/> first; returns <c>null</c> report when
        /// the verdict is <see cref="CargoFit.Verdict.Unknown"/> or <see cref="CargoFit.Verdict.Incompatible"/>.
        /// Input collections are never modified and snapshotted before evaluation.
        /// Stops in <paramref name="unloadPlan"/> with no assigned racks are allowed.
        /// Racks referencing stops absent from <paramref name="unloadPlan"/> produce <see cref="Outcome.Infeasible"/>
        /// once all rows pass structural validation.
        /// </summary>
        public static (CargoFit.Verdict Fit, Report Evaluation) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> unloadPlan,
            IReadOnlyList<Row> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (unloadPlan == null)
                return (fit.Status, Invalid("unload_plan_null"));
            if (rows == null)
                return (fit.Status, Invalid("rows_null"));

            int stopCount = unloadPlan.Count;
            int rowCount = rows.Count;
            if (stopCount < 0)
                return (fit.Status, Invalid("unload_plan_count_negative"));
            if (rowCount < 0)
                return (fit.Status, Invalid("rows_count_negative"));

            var stopOrder = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stopCount; i++)
            {
                string stopId = unloadPlan[i];
                if (!IsValidId(stopId))
                    return (fit.Status, Invalid("invalid_stop_id"));
                if (!stopOrder.TryAdd(stopId, i))
                    return (fit.Status, Invalid("duplicate_stop_id"));
            }

            // Snapshot and validate all rows and racks before checking stop references,
            // so structural errors always take precedence over infeasibility.
            var rowIds = new HashSet<string>(StringComparer.Ordinal);
            var rackIds = new HashSet<string>(StringComparer.Ordinal);
            var rowSnapshots = new (string Id, Rack[] Racks)[rowCount];
            HashSet<string> missingStopSet = null;
            int totalRackCount = 0;

            for (int r = 0; r < rowCount; r++)
            {
                Row row = rows[r];
                if (!IsValidId(row.Id))
                    return (fit.Status, Invalid("invalid_row_id"));
                if (!rowIds.Add(row.Id))
                    return (fit.Status, Invalid("duplicate_row_id"));

                IReadOnlyList<Rack> racks = row.RacksFromDoor;
                if (racks == null)
                    return (fit.Status, Invalid("row_racks_null"));

                int rackCount = racks.Count;
                if (rackCount < 0)
                    return (fit.Status, Invalid("row_racks_count_negative"));
                if (rackCount > int.MaxValue - totalRackCount)
                    return (fit.Status, Invalid("rack_count_overflow"));

                var snapshot = rackCount == 0 ? Array.Empty<Rack>() : new Rack[rackCount];
                for (int i = 0; i < rackCount; i++)
                {
                    Rack rack = racks[i];
                    if (!IsValidId(rack.Id))
                        return (fit.Status, Invalid("invalid_rack_id"));
                    if (!rackIds.Add(rack.Id))
                        return (fit.Status, Invalid("duplicate_rack_id"));
                    if (!IsValidId(rack.StopId))
                        return (fit.Status, Invalid("invalid_rack_stop_id"));

                    snapshot[i] = rack;
                    if (!stopOrder.ContainsKey(rack.StopId))
                    {
                        if (missingStopSet == null)
                            missingStopSet = new HashSet<string>(StringComparer.Ordinal);
                        missingStopSet.Add(rack.StopId);
                    }
                }

                rowSnapshots[r] = (row.Id, snapshot);
                totalRackCount = checked(totalRackCount + rackCount);
            }

            if (missingStopSet != null)
            {
                var missingStops = new string[missingStopSet.Count];
                missingStopSet.CopyTo(missingStops);
                Array.Sort(missingStops, StringComparer.Ordinal);
                return (fit.Status, new Report(
                    Outcome.Infeasible,
                    "stop_not_in_plan",
                    missingStops,
                    Array.Empty<RowReport>(),
                    Array.Empty<string>(),
                    totalRackCount,
                    0));
            }

            var rowReports = rowCount == 0 ? Array.Empty<RowReport>() : new RowReport[rowCount];
            var blockedIds = new List<string>();
            int totalBlockedCount = 0;

            for (int r = 0; r < rowCount; r++)
            {
                var (rowId, snapshot) = rowSnapshots[r];
                int rackCount = snapshot.Length;
                var statuses = rackCount == 0 ? Array.Empty<RackStatus>() : new RackStatus[rackCount];
                var orderIndices = rackCount == 0 ? Array.Empty<int>() : new int[rackCount];
                var stack = new Stack<int>();
                int rowBlockedCount = 0;

                // Strictly decreasing monotonic stack of stop order indices from the door inward.
                // Equal or earlier stops cannot block the current rack or any later rack with a smaller stop.
                for (int i = 0; i < rackCount; i++)
                {
                    Rack rack = snapshot[i];
                    int currentOrder = stopOrder[rack.StopId];
                    orderIndices[i] = currentOrder;

                    while (stack.Count > 0 && orderIndices[stack.Peek()] <= currentOrder)
                        stack.Pop();

                    if (stack.Count > 0)
                    {
                        int blockerIndex = stack.Peek();
                        Rack blocker = snapshot[blockerIndex];
                        statuses[i] = new RackStatus(
                            rack.Id,
                            rack.StopId,
                            i,
                            currentOrder,
                            blocker.Id,
                            blocker.StopId,
                            blockerIndex,
                            orderIndices[blockerIndex]);
                        blockedIds.Add(rack.Id);
                        rowBlockedCount = checked(rowBlockedCount + 1);
                    }
                    else
                    {
                        statuses[i] = new RackStatus(
                            rack.Id,
                            rack.StopId,
                            i,
                            currentOrder,
                            null,
                            null,
                            null,
                            null);
                    }

                    stack.Push(i);
                }

                rowReports[r] = new RowReport(rowId, statuses, rowBlockedCount);
                totalBlockedCount = checked(totalBlockedCount + rowBlockedCount);
            }

            Outcome status = totalBlockedCount == 0 ? Outcome.Accessible : Outcome.Blocked;
            return (fit.Status, new Report(
                status,
                null,
                Array.Empty<string>(),
                rowReports,
                blockedIds.Count == 0 ? Array.Empty<string>() : blockedIds.ToArray(),
                totalRackCount,
                totalBlockedCount));
        }

        private static bool IsValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) && string.Equals(value.Trim(), value, StringComparison.Ordinal);

        private static Report Invalid(string error) =>
            new Report(
                Outcome.InvalidData,
                error,
                Array.Empty<string>(),
                Array.Empty<RowReport>(),
                Array.Empty<string>(),
                0,
                0);
    }
}
