using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Compares pallet loading order from the trailer door against the delivery route.
    /// Before each stop, counts foreign pallets placed ahead of that branch's deepest
    /// pallet (which must be removed temporarily) and restores their relative order.
    /// Pure C# domain model with no engine dependencies.
    /// </summary>
    public static class LibraryRunAccess
    {
        public readonly struct Pallet : IEquatable<Pallet>
        {
            public string Id { get; }
            public string BranchId { get; }

            public Pallet(string id, string branchId)
            {
                Id = id;
                BranchId = branchId;
            }

            public bool Equals(Pallet other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                string.Equals(BranchId, other.BranchId, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is Pallet other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h1 = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    int h2 = BranchId == null ? 0 : StringComparer.Ordinal.GetHashCode(BranchId);
                    return (h1 * 397) ^ h2;
                }
            }

            public override string ToString() => $"{Id}({BranchId})";
        }

        public enum Outcome
        {
            NotEvaluated,
            InvalidData,
            Infeasible,
            Success
        }

        public sealed class StopPlan
        {
            public string BranchId { get; }
            public int TemporaryRemovalCount => TemporaryRemovedIds.Count;
            public IReadOnlyList<string> TemporaryRemovedIds { get; }
            public IReadOnlyList<string> DeliveredIds { get; }
            public IReadOnlyList<string> RestoredOrderIds { get; }

            internal StopPlan(
                string branchId,
                string[] temporaryRemovedIds,
                string[] deliveredIds,
                string[] restoredOrderIds)
            {
                BranchId = branchId;
                TemporaryRemovedIds = Array.AsReadOnly(temporaryRemovedIds);
                DeliveredIds = Array.AsReadOnly(deliveredIds);
                RestoredOrderIds = Array.AsReadOnly(restoredOrderIds);
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public IReadOnlyList<StopPlan> Stops { get; }
            public long? TotalTemporaryRemovals { get; }
            public int? PeakTemporaryRemovals { get; }
            public IReadOnlyList<string> MissingRouteBranches { get; }

            internal Result(
                CargoFit.Verdict fit,
                Outcome status,
                string error = null,
                StopPlan[] stops = null,
                long? totalTemporaryRemovals = null,
                int? peakTemporaryRemovals = null,
                string[] missingRouteBranches = null)
            {
                Fit = fit;
                Status = status;
                Error = error;
                Stops = stops == null ? null : Array.AsReadOnly(stops);
                TotalTemporaryRemovals = totalTemporaryRemovals;
                PeakTemporaryRemovals = peakTemporaryRemovals;
                MissingRouteBranches = missingRouteBranches == null
                    ? null
                    : Array.AsReadOnly(missingRouteBranches);
            }
        }

        /// <summary>
        /// Evaluates temporary pallet removals for every stop along the route.
        /// Pallets are listed from the trailer door (index 0) inward.
        /// Stops without pallets on board are valid and perform zero removals.
        /// Pallets assigned to a branch absent from the route yield <see cref="Outcome.Infeasible"/>.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> palletsFromDoor,
            IReadOnlyList<string> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Outcome.NotEvaluated);

            if (palletsFromDoor == null)
                return Invalid(fit.Status, "pallets_null");
            if (route == null)
                return Invalid(fit.Status, "route_null");

            int palletCount = palletsFromDoor.Count;
            int routeCount = route.Count;
            if (palletCount < 0)
                return Invalid(fit.Status, "pallets_count_negative");
            if (routeCount < 0)
                return Invalid(fit.Status, "route_count_negative");

            var current = new List<Pallet>(palletCount);
            var seenPalletIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < palletCount; i++)
            {
                Pallet pallet = palletsFromDoor[i];
                if (!IsValidId(pallet.Id))
                    return Invalid(fit.Status, "invalid_pallet_id");
                if (!IsValidId(pallet.BranchId))
                    return Invalid(fit.Status, "invalid_branch_id");
                if (!seenPalletIds.Add(pallet.Id))
                    return Invalid(fit.Status, "duplicate_pallet_id");
                current.Add(pallet);
            }

            var routeBranches = new List<string>(routeCount);
            var routeSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < routeCount; i++)
            {
                string branchId = route[i];
                if (!IsValidId(branchId))
                    return Invalid(fit.Status, "invalid_route_branch_id");
                if (!routeSet.Add(branchId))
                    return Invalid(fit.Status, "duplicate_route_branch");
                routeBranches.Add(branchId);
            }

            HashSet<string> missingSet = null;
            for (int i = 0; i < current.Count; i++)
            {
                string branchId = current[i].BranchId;
                if (!routeSet.Contains(branchId))
                {
                    if (missingSet == null)
                        missingSet = new HashSet<string>(StringComparer.Ordinal);
                    missingSet.Add(branchId);
                }
            }

            if (missingSet != null)
            {
                var missing = new string[missingSet.Count];
                missingSet.CopyTo(missing);
                Array.Sort(missing, StringComparer.Ordinal);
                return new Result(
                    fit.Status,
                    Outcome.Infeasible,
                    error: "branch_not_on_route",
                    missingRouteBranches: missing);
            }

            var stops = new StopPlan[routeBranches.Count];
            long totalRemoved = 0;
            int peakRemoved = 0;

            for (int s = 0; s < routeBranches.Count; s++)
            {
                string branchId = routeBranches[s];
                int lastIndex = -1;
                for (int i = current.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(current[i].BranchId, branchId, StringComparison.Ordinal))
                    {
                        lastIndex = i;
                        break;
                    }
                }

                if (lastIndex < 0)
                {
                    stops[s] = new StopPlan(
                        branchId,
                        Array.Empty<string>(),
                        Array.Empty<string>(),
                        SnapshotIds(current));
                    continue;
                }

                var removed = new List<string>();
                var delivered = new List<string>();
                var nextCurrent = new List<Pallet>(current.Count);

                for (int i = 0; i <= lastIndex; i++)
                {
                    Pallet pallet = current[i];
                    if (string.Equals(pallet.BranchId, branchId, StringComparison.Ordinal))
                    {
                        delivered.Add(pallet.Id);
                    }
                    else
                    {
                        removed.Add(pallet.Id);
                        nextCurrent.Add(pallet);
                    }
                }

                for (int i = lastIndex + 1; i < current.Count; i++)
                    nextCurrent.Add(current[i]);

                current = nextCurrent;
                totalRemoved = checked(totalRemoved + removed.Count);
                if (removed.Count > peakRemoved)
                    peakRemoved = removed.Count;

                stops[s] = new StopPlan(
                    branchId,
                    removed.ToArray(),
                    delivered.ToArray(),
                    SnapshotIds(current));
            }

            return new Result(
                fit.Status,
                Outcome.Success,
                stops: stops,
                totalTemporaryRemovals: totalRemoved,
                peakTemporaryRemovals: peakRemoved);
        }

        private static bool IsValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) && string.Equals(value.Trim(), value, StringComparison.Ordinal);

        private static string[] SnapshotIds(List<Pallet> pallets)
        {
            if (pallets.Count == 0)
                return Array.Empty<string>();
            var ids = new string[pallets.Count];
            for (int i = 0; i < pallets.Count; i++)
                ids[i] = pallets[i].Id;
            return ids;
        }

        private static Result Invalid(CargoFit.Verdict fit, string error) =>
            new Result(fit, Outcome.InvalidData, error: error);
    }
}
