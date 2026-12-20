using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Allocates market stall flags in request order from a single smallest sufficient lot
    /// matching the requested format and color. A failed allocation leaves every lot unchanged
    /// for subsequent requests.
    /// </summary>
    public static class MarketFlagLotOrder
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Complete
        }

        public enum UnfulfilledReason
        {
            NoMatchingLot,
            InsufficientSingleLot
        }

        public readonly struct FlagLot
        {
            public readonly string Id;
            public readonly string FormatId;
            public readonly string ColorId;
            public readonly long Quantity;

            public FlagLot(string id, string formatId, string colorId, long quantity)
            {
                Id = id;
                FormatId = formatId;
                ColorId = colorId;
                Quantity = quantity;
            }
        }

        public readonly struct Stall
        {
            public readonly string Id;

            public Stall(string id)
            {
                Id = id;
            }
        }

        public readonly struct Request
        {
            public readonly string Id;
            public readonly string StallId;
            public readonly string FormatId;
            public readonly string ColorId;
            public readonly long Quantity;
            public readonly double RequestedAtMinute;

            public Request(
                string id,
                string stallId,
                string formatId,
                string colorId,
                long quantity,
                double requestedAtMinute)
            {
                Id = id;
                StallId = stallId;
                FormatId = formatId;
                ColorId = colorId;
                Quantity = quantity;
                RequestedAtMinute = requestedAtMinute;
            }
        }

        public sealed class Assignment
        {
            public int SequenceIndex { get; }
            public string RequestId { get; }
            public string StallId { get; }
            public string LotId { get; }
            public string FormatId { get; }
            public string ColorId { get; }
            public long Quantity { get; }
            public long LotRemainingBefore { get; }
            public long LotRemainingAfter { get; }
            public double RequestedAtMinute { get; }

            internal Assignment(
                int sequenceIndex,
                string requestId,
                string stallId,
                string lotId,
                string formatId,
                string colorId,
                long quantity,
                long lotRemainingBefore,
                long lotRemainingAfter,
                double requestedAtMinute)
            {
                SequenceIndex = sequenceIndex;
                RequestId = requestId;
                StallId = stallId;
                LotId = lotId;
                FormatId = formatId;
                ColorId = colorId;
                Quantity = quantity;
                LotRemainingBefore = lotRemainingBefore;
                LotRemainingAfter = lotRemainingAfter;
                RequestedAtMinute = requestedAtMinute;
            }
        }

        public sealed class UnfulfilledRequest
        {
            public int SequenceIndex { get; }
            public string RequestId { get; }
            public string StallId { get; }
            public string FormatId { get; }
            public string ColorId { get; }
            public long RequestedQuantity { get; }
            public double RequestedAtMinute { get; }
            public UnfulfilledReason Reason { get; }
            public int MatchingLotCount { get; }
            public long LargestMatchingRemaining { get; }

            internal UnfulfilledRequest(
                int sequenceIndex,
                string requestId,
                string stallId,
                string formatId,
                string colorId,
                long requestedQuantity,
                double requestedAtMinute,
                UnfulfilledReason reason,
                int matchingLotCount,
                long largestMatchingRemaining)
            {
                SequenceIndex = sequenceIndex;
                RequestId = requestId;
                StallId = stallId;
                FormatId = formatId;
                ColorId = colorId;
                RequestedQuantity = requestedQuantity;
                RequestedAtMinute = requestedAtMinute;
                Reason = reason;
                MatchingLotCount = matchingLotCount;
                LargestMatchingRemaining = largestMatchingRemaining;
            }
        }

        public sealed class LotState
        {
            public string LotId { get; }
            public string FormatId { get; }
            public string ColorId { get; }
            public long InitialQuantity { get; }
            public long RemainingQuantity { get; }

            internal LotState(
                string lotId,
                string formatId,
                string colorId,
                long initialQuantity,
                long remainingQuantity)
            {
                LotId = lotId;
                FormatId = formatId;
                ColorId = colorId;
                InitialQuantity = initialQuantity;
                RemainingQuantity = remainingQuantity;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Assignment> Assignments { get; }
            public IReadOnlyList<UnfulfilledRequest> Unfulfilled { get; }
            public IReadOnlyList<LotState> RemainingLots { get; }
            public long TotalInitialStock { get; }
            public long TotalRemainingStock { get; }
            public long TotalRequested { get; }
            public long TotalAssigned { get; }
            public long TotalUnfulfilled { get; }

            internal Report(
                List<Assignment> assignments,
                List<UnfulfilledRequest> unfulfilled,
                List<LotState> remainingLots,
                long totalInitialStock,
                long totalRemainingStock,
                long totalRequested,
                long totalAssigned,
                long totalUnfulfilled)
            {
                Assignments = assignments.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
                RemainingLots = remainingLots.AsReadOnly();
                TotalInitialStock = totalInitialStock;
                TotalRemainingStock = totalRemainingStock;
                TotalRequested = totalRequested;
                TotalAssigned = totalAssigned;
                TotalUnfulfilled = totalUnfulfilled;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Report Output { get; }

            internal Result(
                CargoFit.Verdict fitStatus,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string error,
                Report output)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Output = output;
            }
        }

        /// <summary>
        /// Checks <see cref="CargoFit.Feature.Pallets"/> first; Unknown and Incompatible return
        /// <see cref="Outcome.FitBlocked"/> with <see cref="Result.Output"/> = null.
        /// Structural errors and arithmetic overflows return <see cref="Outcome.InvalidData"/>
        /// with <see cref="Result.Output"/> = null. Valid inputs are processed in ascending
        /// <see cref="Request.RequestedAtMinute"/> order (ties broken by request ID ordinal).
        /// Each request picks the single matching lot with the smallest sufficient remaining
        /// quantity (ties broken by lot ID ordinal). A failed allocation leaves all lots intact.
        /// Returns <see cref="Outcome.Complete"/> if all requests are satisfied, or
        /// <see cref="Outcome.Infeasible"/> with both assigned lot numbers and unfulfilled requests
        /// if one or more requests cannot be fulfilled from a single lot.
        /// Input collections are never mutated.
        /// </summary>
        public static Result Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<FlagLot> lots,
            IReadOnlyList<Stall> stalls,
            IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (lots == null)
                return Invalid("Lots collection is null.");
            if (stalls == null)
                return Invalid("Stalls collection is null.");
            if (requests == null)
                return Invalid("Requests collection is null.");

            var knownStalls = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stalls.Count; i++)
            {
                string stallId = stalls[i].Id;
                if (!IsValidId(stallId))
                    return Invalid($"Stall at index {i} has an invalid ID.");
                if (!knownStalls.Add(stallId))
                    return Invalid($"Duplicate stall ID '{stallId}'.");
            }

            var lotIds = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new long[lots.Count];
            long totalInitialStock = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < lots.Count; i++)
                    {
                        var lot = lots[i];
                        if (!IsValidId(lot.Id))
                            return Invalid($"Lot at index {i} has an invalid ID.");
                        if (!lotIds.Add(lot.Id))
                            return Invalid($"Duplicate lot ID '{lot.Id}'.");
                        if (!IsValidId(lot.FormatId))
                            return Invalid($"Lot '{lot.Id}' has an invalid format ID.");
                        if (!IsValidId(lot.ColorId))
                            return Invalid($"Lot '{lot.Id}' has an invalid color ID.");
                        if (lot.Quantity < 0L)
                            return Invalid($"Lot '{lot.Id}' has negative quantity {lot.Quantity}.");

                        remaining[i] = lot.Quantity;
                        totalInitialStock += lot.Quantity;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Total initial stock exceeds Int64 range.");
            }

            var requestIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[requests.Count];
            long totalRequested = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < requests.Count; i++)
                    {
                        var request = requests[i];
                        if (!IsValidId(request.Id))
                            return Invalid($"Request at index {i} has an invalid ID.");
                        if (!requestIds.Add(request.Id))
                            return Invalid($"Duplicate request ID '{request.Id}'.");
                        if (!IsValidId(request.StallId) || !knownStalls.Contains(request.StallId))
                            return Invalid($"Request '{request.Id}' references unknown stall ID '{request.StallId}'.");
                        if (!IsValidId(request.FormatId))
                            return Invalid($"Request '{request.Id}' has an invalid format ID.");
                        if (!IsValidId(request.ColorId))
                            return Invalid($"Request '{request.Id}' has an invalid color ID.");
                        if (request.Quantity <= 0L)
                            return Invalid($"Request '{request.Id}' must request a positive quantity.");
                        if (double.IsNaN(request.RequestedAtMinute) ||
                            double.IsInfinity(request.RequestedAtMinute) ||
                            request.RequestedAtMinute < 0.0)
                        {
                            return Invalid($"Request '{request.Id}' has invalid timestamp {request.RequestedAtMinute}.");
                        }

                        totalRequested += request.Quantity;
                        order[i] = i;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Total requested quantity exceeds Int64 range.");
            }

            Array.Sort(order, (a, b) =>
            {
                double ta = NormalizeZero(requests[a].RequestedAtMinute);
                double tb = NormalizeZero(requests[b].RequestedAtMinute);
                int timeCmp = ta.CompareTo(tb);
                if (timeCmp != 0)
                    return timeCmp;
                return string.CompareOrdinal(requests[a].Id, requests[b].Id);
            });

            var assignments = new List<Assignment>(requests.Count);
            var unfulfilled = new List<UnfulfilledRequest>();
            long totalAssigned = 0L;
            long totalUnfulfilled = 0L;

            try
            {
                checked
                {
                    for (int seq = 0; seq < order.Length; seq++)
                    {
                        var request = requests[order[seq]];
                        double minute = NormalizeZero(request.RequestedAtMinute);

                        int bestLotIndex = -1;
                        long bestRemaining = 0L;
                        int matchingLotCount = 0;
                        long largestMatchingRemaining = 0L;

                        for (int j = 0; j < lots.Count; j++)
                        {
                            var lot = lots[j];
                            if (!string.Equals(lot.FormatId, request.FormatId, StringComparison.Ordinal) ||
                                !string.Equals(lot.ColorId, request.ColorId, StringComparison.Ordinal))
                            {
                                continue;
                            }

                            long avail = remaining[j];
                            matchingLotCount++;
                            if (avail > largestMatchingRemaining)
                                largestMatchingRemaining = avail;

                            if (avail < request.Quantity)
                                continue;

                            if (bestLotIndex < 0 ||
                                avail < bestRemaining ||
                                (avail == bestRemaining &&
                                 string.CompareOrdinal(lot.Id, lots[bestLotIndex].Id) < 0))
                            {
                                bestLotIndex = j;
                                bestRemaining = avail;
                            }
                        }

                        if (bestLotIndex >= 0)
                        {
                            long after = bestRemaining - request.Quantity;
                            remaining[bestLotIndex] = after;
                            totalAssigned += request.Quantity;

                            assignments.Add(new Assignment(
                                seq,
                                request.Id,
                                request.StallId,
                                lots[bestLotIndex].Id,
                                request.FormatId,
                                request.ColorId,
                                request.Quantity,
                                bestRemaining,
                                after,
                                minute));
                        }
                        else
                        {
                            // Failed allocation must leave all lots untouched for the next stall.
                            totalUnfulfilled += request.Quantity;
                            UnfulfilledReason reason = matchingLotCount == 0
                                ? UnfulfilledReason.NoMatchingLot
                                : UnfulfilledReason.InsufficientSingleLot;

                            unfulfilled.Add(new UnfulfilledRequest(
                                seq,
                                request.Id,
                                request.StallId,
                                request.FormatId,
                                request.ColorId,
                                request.Quantity,
                                minute,
                                reason,
                                matchingLotCount,
                                largestMatchingRemaining));
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Allocation totals exceed Int64 range.");
            }

            var lotStates = new List<LotState>(lots.Count);
            long totalRemainingStock = 0L;
            try
            {
                checked
                {
                    for (int j = 0; j < lots.Count; j++)
                    {
                        var lot = lots[j];
                        totalRemainingStock += remaining[j];
                        lotStates.Add(new LotState(lot.Id, lot.FormatId, lot.ColorId, lot.Quantity, remaining[j]));
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Total remaining stock exceeds Int64 range.");
            }

            lotStates.Sort((a, b) => string.CompareOrdinal(a.LotId, b.LotId));

            var report = new Report(
                assignments,
                unfulfilled,
                lotStates,
                totalInitialStock,
                totalRemainingStock,
                totalRequested,
                totalAssigned,
                totalUnfulfilled);

            Outcome outcome = unfulfilled.Count == 0 ? Outcome.Complete : Outcome.Infeasible;
            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), outcome, null, report);
        }

        private static double NormalizeZero(double value) => value == 0.0 ? 0.0 : value;

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(
                CargoFit.Verdict.Compatible,
                Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData,
                error,
                null);
        }
    }
}
