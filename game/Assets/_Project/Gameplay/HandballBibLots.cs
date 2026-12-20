using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Assigns goalkeeper bibs to each team request in submission order from a single
    /// smallest sufficient lot of the requested color (ties broken by ordinal lot ID).
    /// A failed reservation leaves all lots untouched for subsequent requests.
    /// </summary>
    public static class HandballBibLots
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly string ColorId;
            public readonly long Quantity;

            public Lot(string id, string colorId, long quantity)
            {
                Id = id;
                ColorId = colorId;
                Quantity = quantity;
            }
        }

        public readonly struct Request
        {
            public readonly string Id;
            public readonly string TeamId;
            public readonly string ColorId;
            public readonly long RequiredCount;

            public Request(string id, string teamId, string colorId, long requiredCount)
            {
                Id = id;
                TeamId = teamId;
                ColorId = colorId;
                RequiredCount = requiredCount;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Shortage,
            Complete
        }

        public sealed class Assignment
        {
            public readonly string RequestId;
            public readonly string TeamId;
            public readonly string ColorId;
            public readonly long RequestedCount;
            public readonly string LotId;
            public readonly long LotRemainingAfter;

            internal Assignment(
                string requestId,
                string teamId,
                string colorId,
                long requestedCount,
                string lotId,
                long lotRemainingAfter)
            {
                RequestId = requestId;
                TeamId = teamId;
                ColorId = colorId;
                RequestedCount = requestedCount;
                LotId = lotId;
                LotRemainingAfter = lotRemainingAfter;
            }
        }

        public sealed class UndeliveredRequest
        {
            public readonly string RequestId;
            public readonly string TeamId;
            public readonly string ColorId;
            public readonly long RequestedCount;
            public readonly long LargestAvailableLotInColor;

            internal UndeliveredRequest(
                string requestId,
                string teamId,
                string colorId,
                long requestedCount,
                long largestAvailableLotInColor)
            {
                RequestId = requestId;
                TeamId = teamId;
                ColorId = colorId;
                RequestedCount = requestedCount;
                LargestAvailableLotInColor = largestAvailableLotInColor;
            }
        }

        public sealed class LotBalance
        {
            public readonly string LotId;
            public readonly string ColorId;
            public readonly long InitialQuantity;
            public readonly long AssignedQuantity;
            public readonly long RemainingQuantity;

            internal LotBalance(
                string lotId,
                string colorId,
                long initialQuantity,
                long remainingQuantity)
            {
                LotId = lotId;
                ColorId = colorId;
                InitialQuantity = initialQuantity;
                AssignedQuantity = initialQuantity - remainingQuantity;
                RemainingQuantity = remainingQuantity;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalInitialBibs;
            public readonly long TotalRequestedBibs;
            public readonly long TotalAssignedBibs;
            public readonly long TotalUndeliveredBibs;
            public readonly long TotalRemainingBibs;
            public readonly IReadOnlyList<Assignment> Assignments;
            public readonly IReadOnlyList<string> AssignedLotIds;
            public readonly IReadOnlyList<UndeliveredRequest> Undelivered;
            public readonly IReadOnlyList<LotBalance> Lots;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalInitialBibs,
                long totalRequestedBibs,
                long totalAssignedBibs,
                long totalUndeliveredBibs,
                long totalRemainingBibs,
                List<Assignment> assignments,
                List<string> assignedLotIds,
                List<UndeliveredRequest> undelivered,
                List<LotBalance> lots)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalInitialBibs = totalInitialBibs;
                TotalRequestedBibs = totalRequestedBibs;
                TotalAssignedBibs = totalAssignedBibs;
                TotalUndeliveredBibs = totalUndeliveredBibs;
                TotalRemainingBibs = totalRemainingBibs;
                Assignments = assignments == null
                    ? Array.Empty<Assignment>()
                    : assignments.AsReadOnly();
                AssignedLotIds = assignedLotIds == null
                    ? Array.Empty<string>()
                    : assignedLotIds.AsReadOnly();
                Undelivered = undelivered == null
                    ? Array.Empty<UndeliveredRequest>()
                    : undelivered.AsReadOnly();
                Lots = lots == null
                    ? Array.Empty<LotBalance>()
                    : lots.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class WorkingLot
        {
            public readonly string Id;
            public readonly string ColorId;
            public readonly long InitialQuantity;
            public long Remaining;

            public WorkingLot(Lot lot)
            {
                Id = lot.Id;
                ColorId = lot.ColorId;
                InitialQuantity = lot.Quantity;
                Remaining = lot.Quantity;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or allocation.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, duplicate lot/request IDs, negative lot quantities,
        /// non-positive request counts, or arithmetic overflow return <see cref="Status.InvalidData"/>.
        /// Valid inputs where at least one request cannot be satisfied from a single lot
        /// return <see cref="Status.Shortage"/> and record all undelivered requests without
        /// partially deducting from any lot. Input collections are never mutated.
        /// Request submission order is preserved; lot ties resolve by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Lot> lots,
            IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (lots == null || requests == null)
                return Invalid(fit.Status, fit.Missing);

            var workingLots = new List<WorkingLot>(lots.Count);
            var lotIds = new HashSet<string>(StringComparer.Ordinal);
            long totalInitialBibs = 0L;
            long totalRequestedBibs = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < lots.Count; i++)
                    {
                        Lot lot = lots[i];
                        if (!IsValidId(lot.Id) ||
                            !IsValidId(lot.ColorId) ||
                            lot.Quantity < 0L ||
                            !lotIds.Add(lot.Id))
                            return Invalid(fit.Status, fit.Missing);

                        workingLots.Add(new WorkingLot(lot));
                        totalInitialBibs += lot.Quantity;
                    }

                    var requestIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < requests.Count; i++)
                    {
                        Request request = requests[i];
                        if (!IsValidId(request.Id) ||
                            !IsValidId(request.TeamId) ||
                            !IsValidId(request.ColorId) ||
                            request.RequiredCount <= 0L ||
                            !requestIds.Add(request.Id))
                            return Invalid(fit.Status, fit.Missing);

                        totalRequestedBibs += request.RequiredCount;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var assignments = new List<Assignment>();
            var assignedLotIds = new List<string>();
            var undelivered = new List<UndeliveredRequest>();
            long totalAssignedBibs = 0L;
            long totalUndeliveredBibs = 0L;
            long totalRemainingBibs = 0L;

            try
            {
                checked
                {
                    for (int r = 0; r < requests.Count; r++)
                    {
                        Request request = requests[r];
                        int bestIndex = -1;
                        long largestInColor = 0L;

                        for (int j = 0; j < workingLots.Count; j++)
                        {
                            WorkingLot candidate = workingLots[j];
                            if (!string.Equals(candidate.ColorId, request.ColorId, StringComparison.Ordinal))
                                continue;

                            if (candidate.Remaining > largestInColor)
                                largestInColor = candidate.Remaining;

                            if (candidate.Remaining < request.RequiredCount)
                                continue;

                            if (bestIndex < 0)
                            {
                                bestIndex = j;
                                continue;
                            }

                            WorkingLot currentBest = workingLots[bestIndex];
                            if (candidate.Remaining < currentBest.Remaining ||
                                (candidate.Remaining == currentBest.Remaining &&
                                 string.CompareOrdinal(candidate.Id, currentBest.Id) < 0))
                            {
                                bestIndex = j;
                            }
                        }

                        if (bestIndex >= 0)
                        {
                            WorkingLot chosen = workingLots[bestIndex];
                            chosen.Remaining -= request.RequiredCount;
                            totalAssignedBibs += request.RequiredCount;
                            assignments.Add(new Assignment(
                                request.Id,
                                request.TeamId,
                                request.ColorId,
                                request.RequiredCount,
                                chosen.Id,
                                chosen.Remaining));
                            assignedLotIds.Add(chosen.Id);
                        }
                        else
                        {
                            totalUndeliveredBibs += request.RequiredCount;
                            undelivered.Add(new UndeliveredRequest(
                                request.Id,
                                request.TeamId,
                                request.ColorId,
                                request.RequiredCount,
                                largestInColor));
                        }
                    }

                    workingLots.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                    var lotBalances = new List<LotBalance>(workingLots.Count);
                    for (int i = 0; i < workingLots.Count; i++)
                    {
                        WorkingLot lot = workingLots[i];
                        totalRemainingBibs += lot.Remaining;
                        lotBalances.Add(new LotBalance(
                            lot.Id,
                            lot.ColorId,
                            lot.InitialQuantity,
                            lot.Remaining));
                    }

                    Status state = undelivered.Count == 0 ? Status.Complete : Status.Shortage;
                    return new Result(
                        state,
                        fit.Status,
                        fit.Missing,
                        totalInitialBibs,
                        totalRequestedBibs,
                        totalAssignedBibs,
                        totalUndeliveredBibs,
                        totalRemainingBibs,
                        assignments,
                        assignedLotIds,
                        undelivered,
                        lotBalances);
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }
        }
    }
}
