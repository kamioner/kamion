using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Selects a single replacement chair batch with the smallest non-negative surplus
    /// after subtracting active reservations on each candidate batch.
    /// Two batches that are too small individually are never combined.
    /// Units: integer piece counts (sztuki).
    /// Pure standard-library C# with no dependencies on other cards.
    /// </summary>
    public static class EventHireSwap
    {
        public enum Outcome
        {
            Selected = 0,
            NoSolution = 1,
            InvalidData = 2
        }

        public enum ValidationError
        {
            None = 0,
            NullInput = 1,
            InvalidMissingBatch = 2,
            InvalidCandidateBatch = 3,
            DuplicateCandidateBatchId = 4,
            CandidateMatchesMissingBatch = 5,
            InvalidReservation = 6,
            DuplicateReservationId = 7,
            UnknownReservationBatch = 8,
            ReservationExceedsBatchTotal = 9,
            ArithmeticOverflow = 10
        }

        public readonly struct MissingBatch
        {
            public readonly string BatchId;
            public readonly string ModelId;
            public readonly long RequiredCount;

            public MissingBatch(string batchId, string modelId, long requiredCount)
            {
                BatchId = batchId;
                ModelId = modelId;
                RequiredCount = requiredCount;
            }
        }

        public readonly struct CandidateBatch
        {
            public readonly string BatchId;
            public readonly string ModelId;
            public readonly long TotalCount;

            public CandidateBatch(string batchId, string modelId, long totalCount)
            {
                BatchId = batchId;
                ModelId = modelId;
                TotalCount = totalCount;
            }
        }

        public readonly struct Reservation
        {
            public readonly string ReservationId;
            public readonly string BatchId;
            public readonly long ReservedCount;

            public Reservation(string reservationId, string batchId, long reservedCount)
            {
                ReservationId = reservationId;
                BatchId = batchId;
                ReservedCount = reservedCount;
            }
        }

        public readonly struct BatchEvaluation
        {
            public readonly string BatchId;
            public readonly string ModelId;
            public readonly long TotalCount;
            public readonly long ReservedCount;
            public readonly long AvailableCount;
            public readonly bool Eligible;
            public readonly long SurplusCount;

            internal BatchEvaluation(
                string batchId,
                string modelId,
                long totalCount,
                long reservedCount,
                long availableCount,
                bool eligible,
                long surplusCount)
            {
                BatchId = batchId;
                ModelId = modelId;
                TotalCount = totalCount;
                ReservedCount = reservedCount;
                AvailableCount = availableCount;
                Eligible = eligible;
                SurplusCount = surplusCount;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly ValidationError Error;
            public readonly string ErrorDetail;
            public readonly string SelectedBatchId;
            public readonly string SelectedModelId;
            public readonly long? SelectedAvailableCount;
            public readonly long? SurplusCount;
            public readonly IReadOnlyList<BatchEvaluation> Evaluations;

            private Result(
                Outcome status,
                ValidationError error,
                string errorDetail,
                string selectedBatchId,
                string selectedModelId,
                long? selectedAvailableCount,
                long? surplusCount,
                IReadOnlyList<BatchEvaluation> evaluations)
            {
                Status = status;
                Error = error;
                ErrorDetail = errorDetail;
                SelectedBatchId = selectedBatchId;
                SelectedModelId = selectedModelId;
                SelectedAvailableCount = selectedAvailableCount;
                SurplusCount = surplusCount;
                Evaluations = evaluations;
            }

            internal static Result Selected(
                BatchEvaluation best,
                List<BatchEvaluation> evaluations)
            {
                return new Result(
                    Outcome.Selected,
                    ValidationError.None,
                    null,
                    best.BatchId,
                    best.ModelId,
                    best.AvailableCount,
                    best.SurplusCount,
                    evaluations.AsReadOnly());
            }

            internal static Result NoSolution(
                string detail,
                List<BatchEvaluation> evaluations)
            {
                return new Result(
                    Outcome.NoSolution,
                    ValidationError.None,
                    detail,
                    null,
                    null,
                    null,
                    null,
                    evaluations.AsReadOnly());
            }

            internal static Result Invalid(ValidationError error, string detail)
            {
                return new Result(
                    Outcome.InvalidData,
                    error,
                    detail,
                    null,
                    null,
                    null,
                    null,
                    Array.Empty<BatchEvaluation>());
            }
        }

        /// <summary>
        /// Evaluates candidate replacement batches against <paramref name="missing"/> and
        /// <paramref name="reservations"/>. Never mutates input collections.
        /// Evaluations preserve input order of <paramref name="candidates"/>.
        /// Surplus ties are broken by <see cref="StringComparer.Ordinal"/> on BatchId.
        /// </summary>
        public static Result SelectReplacement(
            MissingBatch missing,
            IReadOnlyList<CandidateBatch> candidates,
            IReadOnlyList<Reservation> reservations)
        {
            if (candidates == null)
                return Result.Invalid(ValidationError.NullInput, "Candidates list is null.");

            if (reservations == null)
                return Result.Invalid(ValidationError.NullInput, "Reservations list is null.");

            if (!IsValidId(missing.BatchId) || !IsValidId(missing.ModelId) || missing.RequiredCount <= 0)
            {
                return Result.Invalid(
                    ValidationError.InvalidMissingBatch,
                    "Missing batch requires valid trimmed IDs and RequiredCount > 0.");
            }

            var batchIndexById = new Dictionary<string, int>(candidates.Count, StringComparer.Ordinal);
            var reservedByIndex = new long[candidates.Count];

            for (int i = 0; i < candidates.Count; i++)
            {
                CandidateBatch batch = candidates[i];
                if (!IsValidId(batch.BatchId) || !IsValidId(batch.ModelId) || batch.TotalCount < 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidCandidateBatch,
                        "Candidate batch requires valid trimmed IDs and TotalCount >= 0.");
                }

                if (string.Equals(batch.BatchId, missing.BatchId, StringComparison.Ordinal))
                {
                    return Result.Invalid(
                        ValidationError.CandidateMatchesMissingBatch,
                        "Missing batch cannot appear as its own replacement candidate: " + batch.BatchId);
                }

                if (batchIndexById.ContainsKey(batch.BatchId))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateCandidateBatchId,
                        "Duplicate candidate batch ID: " + batch.BatchId);
                }

                batchIndexById.Add(batch.BatchId, i);
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                Reservation reservation = reservations[i];
                if (!IsValidId(reservation.ReservationId) ||
                    !IsValidId(reservation.BatchId) ||
                    reservation.ReservedCount <= 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidReservation,
                        "Reservation requires valid trimmed IDs and ReservedCount > 0.");
                }

                if (!reservationIds.Add(reservation.ReservationId))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateReservationId,
                        "Duplicate reservation ID: " + reservation.ReservationId);
                }

                if (!batchIndexById.TryGetValue(reservation.BatchId, out int batchIndex))
                {
                    return Result.Invalid(
                        ValidationError.UnknownReservationBatch,
                        "Reservation references unknown candidate batch: " + reservation.BatchId);
                }

                long currentReserved = reservedByIndex[batchIndex];
                if (reservation.ReservedCount > long.MaxValue - currentReserved)
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Reservation sum overflow for batch: " + reservation.BatchId);
                }

                long newReserved = currentReserved + reservation.ReservedCount;
                if (newReserved > candidates[batchIndex].TotalCount)
                {
                    return Result.Invalid(
                        ValidationError.ReservationExceedsBatchTotal,
                        "Reservations exceed total count for batch: " + reservation.BatchId);
                }

                reservedByIndex[batchIndex] = newReserved;
            }

            var evaluations = new List<BatchEvaluation>(candidates.Count);
            bool hasBest = false;
            BatchEvaluation best = default;

            for (int i = 0; i < candidates.Count; i++)
            {
                CandidateBatch batch = candidates[i];
                long reserved = reservedByIndex[i];
                long available = batch.TotalCount - reserved;
                bool eligible = available >= missing.RequiredCount;
                long surplus = eligible ? available - missing.RequiredCount : 0;

                var evaluation = new BatchEvaluation(
                    batch.BatchId,
                    batch.ModelId,
                    batch.TotalCount,
                    reserved,
                    available,
                    eligible,
                    surplus);

                evaluations.Add(evaluation);

                if (eligible && IsBetterCandidate(evaluation, hasBest, best))
                {
                    hasBest = true;
                    best = evaluation;
                }
            }

            if (!hasBest)
            {
                return Result.NoSolution(
                    "No single candidate batch has enough unreserved chairs.",
                    evaluations);
            }

            return Result.Selected(best, evaluations);
        }

        private static bool IsBetterCandidate(BatchEvaluation candidate, bool hasBest, BatchEvaluation currentBest)
        {
            if (!hasBest)
                return true;

            if (candidate.SurplusCount != currentBest.SurplusCount)
                return candidate.SurplusCount < currentBest.SurplusCount;

            return StringComparer.Ordinal.Compare(candidate.BatchId, currentBest.BatchId) < 0;
        }

        private static bool IsValidId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   string.Equals(value, value.Trim(), StringComparison.Ordinal);
        }
    }
}
