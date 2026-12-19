using System;
using Game.Gameplay;
using NUnit.Framework;
using BatchEvaluation = Game.Gameplay.EventHireSwap.BatchEvaluation;
using CandidateBatch = Game.Gameplay.EventHireSwap.CandidateBatch;
using MissingBatch = Game.Gameplay.EventHireSwap.MissingBatch;
using Outcome = Game.Gameplay.EventHireSwap.Outcome;
using Reservation = Game.Gameplay.EventHireSwap.Reservation;
using Result = Game.Gameplay.EventHireSwap.Result;
using ValidationError = Game.Gameplay.EventHireSwap.ValidationError;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic chair batch counts and IDs for fictional Podlasie event hire orders.
    public sealed class B9110Tests
    {
        [Test]
        public void TypicalSelectionChoosesSmallestSurplusAfterReservations()
        {
            var missing = new MissingBatch("PART-BRAK-01", "KRZ-SKL-A", 80);
            var candidates = new[]
            {
                new CandidateBatch("PART-BIAL-01", "KRZ-SKL-A", 140),
                new CandidateBatch("PART-SUPR-02", "KRZ-SKL-B", 110),
                new CandidateBatch("PART-CHOR-03", "KRZ-SKL-A", 120),
                new CandidateBatch("PART-ZAB-04", "KRZ-SKL-A", 100)
            };
            var reservations = new[]
            {
                new Reservation("REZ-01", "PART-BIAL-01", 30),
                new Reservation("REZ-02", "PART-BIAL-01", 20),
                new Reservation("REZ-03", "PART-SUPR-02", 15),
                new Reservation("REZ-04", "PART-CHOR-03", 50)
            };

            Result result = EventHireSwap.SelectReplacement(missing, candidates, reservations);

            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNull(result.ErrorDetail);
            Assert.AreEqual("PART-BIAL-01", result.SelectedBatchId);
            Assert.AreEqual("KRZ-SKL-A", result.SelectedModelId);
            Assert.AreEqual(90L, result.SelectedAvailableCount);
            Assert.AreEqual(10L, result.SurplusCount);

            Assert.AreEqual(4, result.Evaluations.Count);
            AssertEvaluation(result.Evaluations[0], "PART-BIAL-01", "KRZ-SKL-A", 140, 50, 90, true, 10);
            AssertEvaluation(result.Evaluations[1], "PART-SUPR-02", "KRZ-SKL-B", 110, 15, 95, true, 15);
            AssertEvaluation(result.Evaluations[2], "PART-CHOR-03", "KRZ-SKL-A", 120, 50, 70, false, 0);
            AssertEvaluation(result.Evaluations[3], "PART-ZAB-04", "KRZ-SKL-A", 100, 0, 100, true, 20);
        }

        [Test]
        public void TwoSmallBatchesCombinedAreNotACandidate()
        {
            var missing = new MissingBatch("MISS-100", "KRZ-BANK", 100);
            var candidates = new[]
            {
                new CandidateBatch("PART-A", "KRZ-BANK", 80),
                new CandidateBatch("PART-B", "KRZ-BANK", 75)
            };
            var reservations = new[]
            {
                new Reservation("REZ-A", "PART-A", 20),
                new Reservation("REZ-B", "PART-B", 15)
            };

            Result result = EventHireSwap.SelectReplacement(missing, candidates, reservations);

            // 60 + 60 = 120 >= 100 if combined, yet neither single batch can cover 100.
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.IsNull(result.SelectedBatchId);
            Assert.IsNull(result.SelectedModelId);
            Assert.IsNull(result.SelectedAvailableCount);
            Assert.IsNull(result.SurplusCount);
            Assert.AreEqual(2, result.Evaluations.Count);
            AssertEvaluation(result.Evaluations[0], "PART-A", "KRZ-BANK", 80, 20, 60, false, 0);
            AssertEvaluation(result.Evaluations[1], "PART-B", "KRZ-BANK", 75, 15, 60, false, 0);
        }

        [Test]
        public void ExactFitGivesZeroSurplusAndEmptyListGivesNoSolution()
        {
            var missing = new MissingBatch("MISS-EXACT", "KRZ-SKL", 50);
            var exact = new[]
            {
                new CandidateBatch("PART-BIG", "KRZ-SKL", 60),
                new CandidateBatch("PART-EXACT", "KRZ-SKL", 80),
                new CandidateBatch("PART-ZERO", "KRZ-SKL", 0)
            };
            var reservations = new[]
            {
                new Reservation("REZ-EXACT", "PART-EXACT", 30)
            };

            Result exactResult = EventHireSwap.SelectReplacement(missing, exact, reservations);
            Assert.AreEqual(Outcome.Selected, exactResult.Status);
            Assert.AreEqual(ValidationError.None, exactResult.Error);
            Assert.AreEqual("PART-EXACT", exactResult.SelectedBatchId);
            Assert.AreEqual(50L, exactResult.SelectedAvailableCount);
            Assert.AreEqual(0L, exactResult.SurplusCount);

            Result emptyResult = EventHireSwap.SelectReplacement(
                missing,
                Array.Empty<CandidateBatch>(),
                Array.Empty<Reservation>());
            Assert.AreEqual(Outcome.NoSolution, emptyResult.Status);
            Assert.AreEqual(ValidationError.None, emptyResult.Error);
            Assert.IsNull(emptyResult.SelectedBatchId);
            Assert.IsNull(emptyResult.SurplusCount);
            Assert.AreEqual(0, emptyResult.Evaluations.Count);
        }

        [Test]
        public void SurplusTieBreaksByOrdinalIdAndPreservesInputOrder()
        {
            var missing = new MissingBatch("MISS-TIE", "KRZ-SKL", 40);
            var candidates = new[]
            {
                new CandidateBatch("batch-a", "KRZ-SKL", 55),
                new CandidateBatch("BATCH-Z", "KRZ-SKL", 65),
                new CandidateBatch("BATCH-A", "KRZ-SKL", 55)
            };
            var reservations = new[]
            {
                new Reservation("REZ-Z", "BATCH-Z", 10)
            };

            Result result = EventHireSwap.SelectReplacement(missing, candidates, reservations);

            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("BATCH-A", result.SelectedBatchId);
            Assert.AreEqual(15L, result.SurplusCount);
            Assert.AreEqual(3, result.Evaluations.Count);
            Assert.AreEqual("batch-a", result.Evaluations[0].BatchId);
            Assert.AreEqual("BATCH-Z", result.Evaluations[1].BatchId);
            Assert.AreEqual("BATCH-A", result.Evaluations[2].BatchId);
        }

        [Test]
        public void HandlesLargeValuesNearLongMaxWithoutOverflow()
        {
            var missing = new MissingBatch("MISS-MAX-1", "KRZ-SKL", 5);
            var candidates = new[]
            {
                new CandidateBatch("PART-MAX", "KRZ-SKL", long.MaxValue)
            };
            var reservations = new[]
            {
                new Reservation("REZ-MAX", "PART-MAX", long.MaxValue - 10)
            };

            Result res1 = EventHireSwap.SelectReplacement(missing, candidates, reservations);
            Assert.AreEqual(Outcome.Selected, res1.Status);
            Assert.AreEqual(10L, res1.SelectedAvailableCount);
            Assert.AreEqual(5L, res1.SurplusCount);

            var fullMissing = new MissingBatch("MISS-MAX-2", "KRZ-SKL", long.MaxValue);
            Result res2 = EventHireSwap.SelectReplacement(
                fullMissing,
                candidates,
                Array.Empty<Reservation>());
            Assert.AreEqual(Outcome.Selected, res2.Status);
            Assert.AreEqual(long.MaxValue, res2.SelectedAvailableCount);
            Assert.AreEqual(0L, res2.SurplusCount);
        }

        [Test]
        public void RejectsInvalidDataAndDistinguishesFromNoSolution()
        {
            var validMissing = new MissingBatch("MISS-1", "KRZ-A", 10);
            var validCandidates = new[] { new CandidateBatch("P-1", "KRZ-A", 20) };
            var emptyRes = Array.Empty<Reservation>();

            AssertInvalid(
                EventHireSwap.SelectReplacement(validMissing, null, emptyRes),
                ValidationError.NullInput);
            AssertInvalid(
                EventHireSwap.SelectReplacement(validMissing, validCandidates, null),
                ValidationError.NullInput);

            AssertInvalid(
                EventHireSwap.SelectReplacement(new MissingBatch("", "KRZ-A", 10), validCandidates, emptyRes),
                ValidationError.InvalidMissingBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(new MissingBatch(" MISS-1", "KRZ-A", 10), validCandidates, emptyRes),
                ValidationError.InvalidMissingBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(new MissingBatch("MISS-1", " ", 10), validCandidates, emptyRes),
                ValidationError.InvalidMissingBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(new MissingBatch("MISS-1", "KRZ-A", 0), validCandidates, emptyRes),
                ValidationError.InvalidMissingBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(new MissingBatch("MISS-1", "KRZ-A", -3), validCandidates, emptyRes),
                ValidationError.InvalidMissingBatch);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[] { new CandidateBatch("P-1 ", "KRZ-A", 20) },
                    emptyRes),
                ValidationError.InvalidCandidateBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[] { new CandidateBatch("P-1", "", 20) },
                    emptyRes),
                ValidationError.InvalidCandidateBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[] { new CandidateBatch("P-1", "KRZ-A", -1) },
                    emptyRes),
                ValidationError.InvalidCandidateBatch);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[]
                    {
                        new CandidateBatch("P-1", "KRZ-A", 20),
                        new CandidateBatch("P-1", "KRZ-B", 25)
                    },
                    emptyRes),
                ValidationError.DuplicateCandidateBatchId);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[] { new CandidateBatch("MISS-1", "KRZ-A", 20) },
                    emptyRes),
                ValidationError.CandidateMatchesMissingBatch);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[] { new Reservation("", "P-1", 5) }),
                ValidationError.InvalidReservation);
            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[] { new Reservation("R-1", "P-1", 0) }),
                ValidationError.InvalidReservation);
            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[] { new Reservation("R-1", "P-1 ", 5) }),
                ValidationError.InvalidReservation);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[]
                    {
                        new Reservation("R-1", "P-1", 5),
                        new Reservation("R-1", "P-1", 4)
                    }),
                ValidationError.DuplicateReservationId);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[] { new Reservation("R-1", "UNKNOWN", 5) }),
                ValidationError.UnknownReservationBatch);
            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[] { new Reservation("R-1", "MISS-1", 5) }),
                ValidationError.UnknownReservationBatch);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    validCandidates,
                    new[]
                    {
                        new Reservation("R-1", "P-1", 12),
                        new Reservation("R-2", "P-1", 9)
                    }),
                ValidationError.ReservationExceedsBatchTotal);

            AssertInvalid(
                EventHireSwap.SelectReplacement(
                    validMissing,
                    new[] { new CandidateBatch("P-MAX", "KRZ-A", long.MaxValue) },
                    new[]
                    {
                        new Reservation("R-1", "P-MAX", long.MaxValue),
                        new Reservation("R-2", "P-MAX", 1)
                    }),
                ValidationError.ArithmeticOverflow);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var missing = new MissingBatch("MISS-DET", "KRZ-SKL", 30);
            var candidates = new[]
            {
                new CandidateBatch("p-1", "KRZ-SKL", 40),
                new CandidateBatch("P-1", "KRZ-SKL", 50),
                new CandidateBatch("P-2", "KRZ-SKL", 45)
            };
            var reservations = new[]
            {
                new Reservation("R-1", "P-1", 10),
                new Reservation("R-2", "P-2", 5)
            };

            var candidatesSnapshot = (CandidateBatch[])candidates.Clone();
            var reservationsSnapshot = (Reservation[])reservations.Clone();

            Result first = EventHireSwap.SelectReplacement(missing, candidates, reservations);
            Result second = EventHireSwap.SelectReplacement(missing, candidates, reservations);

            Assert.AreEqual(Outcome.Selected, first.Status);
            Assert.AreEqual("P-1", first.SelectedBatchId);
            Assert.AreEqual(10L, first.SurplusCount);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Error, second.Error);
            Assert.AreEqual(first.SelectedBatchId, second.SelectedBatchId);
            Assert.AreEqual(first.SelectedModelId, second.SelectedModelId);
            Assert.AreEqual(first.SelectedAvailableCount, second.SelectedAvailableCount);
            Assert.AreEqual(first.SurplusCount, second.SurplusCount);
            Assert.AreEqual(first.Evaluations.Count, second.Evaluations.Count);
            for (int i = 0; i < first.Evaluations.Count; i++)
            {
                Assert.AreEqual(first.Evaluations[i], second.Evaluations[i]);
            }

            CollectionAssert.AreEqual(candidatesSnapshot, candidates);
            CollectionAssert.AreEqual(reservationsSnapshot, reservations);
        }

        private static void AssertInvalid(Result result, ValidationError expectedError)
        {
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(expectedError, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.IsNull(result.SelectedBatchId);
            Assert.IsNull(result.SelectedModelId);
            Assert.IsNull(result.SelectedAvailableCount);
            Assert.IsNull(result.SurplusCount);
            Assert.AreEqual(0, result.Evaluations.Count);
        }

        private static void AssertEvaluation(
            BatchEvaluation actual,
            string expectedBatchId,
            string expectedModelId,
            long expectedTotal,
            long expectedReserved,
            long expectedAvailable,
            bool expectedEligible,
            long expectedSurplus)
        {
            Assert.AreEqual(expectedBatchId, actual.BatchId);
            Assert.AreEqual(expectedModelId, actual.ModelId);
            Assert.AreEqual(expectedTotal, actual.TotalCount);
            Assert.AreEqual(expectedReserved, actual.ReservedCount);
            Assert.AreEqual(expectedAvailable, actual.AvailableCount);
            Assert.AreEqual(expectedEligible, actual.Eligible);
            Assert.AreEqual(expectedSurplus, actual.SurplusCount);
        }
    }
}
