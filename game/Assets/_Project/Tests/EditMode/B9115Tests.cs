using System;
using Game.Gameplay;
using NUnit.Framework;
using AppliedBatch = Game.Gameplay.EventHireReuse.AppliedBatch;
using ChairModel = Game.Gameplay.EventHireReuse.ChairModel;
using CleanedBatch = Game.Gameplay.EventHireReuse.CleanedBatch;
using CleaningWindow = Game.Gameplay.EventHireReuse.CleaningWindow;
using Outcome = Game.Gameplay.EventHireReuse.Outcome;
using Request = Game.Gameplay.EventHireReuse.Request;
using Result = Game.Gameplay.EventHireReuse.Result;
using StockLine = Game.Gameplay.EventHireReuse.StockLine;
using ValidationError = Game.Gameplay.EventHireReuse.ValidationError;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie chair counts and simulation minutes.
    public sealed class B9115Tests
    {
        private static ChairModel[] Models() => new[]
        {
            new ChairModel("KRZ-BIALE", 20L),
            new ChairModel("KRZ-BANK", 8L)
        };

        private static StockLine[] Stock() => new[]
        {
            new StockLine("KRZ-BIALE", 50L),
            new StockLine("KRZ-BANK", 12L)
        };

        private static CleanedBatch Batch(string id, string modelId, long quantity, long cleanStart, long cleanEnd)
        {
            return new CleanedBatch(id, modelId, quantity, new CleaningWindow(cleanStart, cleanEnd));
        }

        [Test]
        public void TypicalReuseWaitsForCleanedBatchesAfterReserve()
        {
            var batches = new[]
            {
                Batch("P-ZAB", "KRZ-BIALE", 20L, 260L, 300L),
                Batch("P-BANK", "KRZ-BANK", 40L, 100L, 150L),
                Batch("P-SUP", "KRZ-BIALE", 25L, 120L, 180L),
                Batch("P-TYK", "KRZ-BIALE", 15L, 200L, 240L)
            };
            var request = new Request("KRZ-BIALE", 80L, 100L, 400L);

            Result result = EventHireReuse.Evaluate(Models(), Stock(), batches, request);

            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNull(result.ErrorDetail);
            Assert.AreEqual("KRZ-BIALE", result.ModelId);
            Assert.AreEqual(300L, result.EarliestMinute);
            Assert.AreEqual(50L, result.StockQuantity);
            Assert.AreEqual(20L, result.ReserveCount);
            Assert.AreEqual(30L, result.InitialPool);
            Assert.AreEqual(90L, result.AvailableAtEarliest);
            Assert.AreEqual(90L, result.AvailableAtDeadline);
            Assert.AreEqual(0L, result.ShortageAtDeadline);
            Assert.AreEqual(3, result.AppliedBatches.Count);
            AssertApplied(result.AppliedBatches[0], "P-SUP", 180L, 25L, 55L);
            AssertApplied(result.AppliedBatches[1], "P-TYK", 240L, 15L, 70L);
            AssertApplied(result.AppliedBatches[2], "P-ZAB", 300L, 20L, 90L);
        }

        [Test]
        public void SameMinuteBatchesCountTogetherOnDeadlineBoundary()
        {
            var models = new[] { new ChairModel("KRZ-SKL", 10L) };
            var stock = new[] { new StockLine("KRZ-SKL", 10L) };
            var batches = new[]
            {
                Batch("B-LATE", "KRZ-SKL", 40L, 480L, 501L),
                Batch("B-Z", "KRZ-SKL", 22L, 450L, 500L),
                Batch("B-A", "KRZ-SKL", 18L, 440L, 500L)
            };
            var request = new Request("KRZ-SKL", 40L, 400L, 500L);

            Result together = EventHireReuse.Evaluate(models, stock, batches, request);
            Assert.AreEqual(Outcome.Ready, together.Status);
            Assert.AreEqual(500L, together.EarliestMinute);
            Assert.AreEqual(0L, together.InitialPool);
            Assert.AreEqual(40L, together.AvailableAtEarliest);
            Assert.AreEqual(40L, together.AvailableAtDeadline);
            Assert.AreEqual(2, together.AppliedBatches.Count);
            AssertApplied(together.AppliedBatches[0], "B-A", 500L, 18L, 18L);
            AssertApplied(together.AppliedBatches[1], "B-Z", 500L, 22L, 40L);

            var onlyOne = new[]
            {
                Batch("B-A", "KRZ-SKL", 18L, 440L, 500L),
                Batch("B-LATE", "KRZ-SKL", 40L, 480L, 501L)
            };
            Result missing = EventHireReuse.Evaluate(models, stock, onlyOne, request);
            Assert.AreEqual(Outcome.NoSolution, missing.Status);
            Assert.AreEqual(ValidationError.None, missing.Error);
            Assert.IsNull(missing.EarliestMinute);
            Assert.AreEqual(18L, missing.AvailableAtDeadline);
            Assert.AreEqual(22L, missing.ShortageAtDeadline);
            Assert.AreEqual(1, missing.AppliedBatches.Count);
            Assert.AreEqual("B-A", missing.AppliedBatches[0].BatchId);
        }

        [Test]
        public void StockAfterReserveCanSatisfyImmediatelyAndPastBatchesJoinFromMinute()
        {
            var requestNow = new Request("KRZ-BIALE", 30L, 90L, 200L);
            Result immediate = EventHireReuse.Evaluate(
                Models(),
                Stock(),
                new[] { Batch("P-NEXT", "KRZ-BIALE", 10L, 100L, 120L) },
                requestNow);
            Assert.AreEqual(Outcome.Ready, immediate.Status);
            Assert.AreEqual(90L, immediate.EarliestMinute);
            Assert.AreEqual(30L, immediate.AvailableAtEarliest);
            Assert.AreEqual(40L, immediate.AvailableAtDeadline);
            Assert.AreEqual(0, immediate.AppliedBatches.Count);

            var past = new[]
            {
                Batch("P-OLD-B", "KRZ-BIALE", 6L, 10L, 40L),
                Batch("P-OLD-A", "KRZ-BIALE", 4L, 5L, 40L)
            };
            var needPast = new Request("KRZ-BIALE", 40L, 90L, 90L);
            Result fromPast = EventHireReuse.Evaluate(Models(), Stock(), past, needPast);
            Assert.AreEqual(Outcome.Ready, fromPast.Status);
            Assert.AreEqual(90L, fromPast.EarliestMinute);
            Assert.AreEqual(40L, fromPast.AvailableAtEarliest);
            Assert.AreEqual(2, fromPast.AppliedBatches.Count);
            AssertApplied(fromPast.AppliedBatches[0], "P-OLD-A", 40L, 4L, 34L);
            AssertApplied(fromPast.AppliedBatches[1], "P-OLD-B", 40L, 6L, 40L);
        }

        [Test]
        public void InsufficientSupplyByDeadlineIsNoSolutionNotInvalid()
        {
            var batches = new[]
            {
                Batch("P-ONE", "KRZ-BIALE", 10L, 100L, 150L)
            };
            var request = new Request("KRZ-BIALE", 80L, 100L, 200L);

            Result result = EventHireReuse.Evaluate(Models(), Stock(), batches, request);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.IsNull(result.EarliestMinute);
            Assert.AreEqual(40L, result.AvailableAtDeadline);
            Assert.AreEqual(40L, result.ShortageAtDeadline);
            Assert.AreEqual(1, result.AppliedBatches.Count);
            AssertApplied(result.AppliedBatches[0], "P-ONE", 150L, 10L, 40L);
        }

        [Test]
        public void RejectsInvalidDataAndDistinguishesFromNoSolution()
        {
            var models = Models();
            var stock = Stock();
            var batches = new[] { Batch("P-1", "KRZ-BIALE", 10L, 10L, 20L) };
            var request = new Request("KRZ-BIALE", 10L, 0L, 30L);

            AssertInvalid(EventHireReuse.Evaluate(null, stock, batches, request), ValidationError.NullInput);
            AssertInvalid(EventHireReuse.Evaluate(models, null, batches, request), ValidationError.NullInput);
            AssertInvalid(EventHireReuse.Evaluate(models, stock, null, request), ValidationError.NullInput);

            AssertInvalid(
                EventHireReuse.Evaluate(models, stock, batches, new Request("KRZ-BIALE", 0L, 0L, 30L)),
                ValidationError.InvalidRequest);
            AssertInvalid(
                EventHireReuse.Evaluate(models, stock, batches, new Request(" KRZ-BIALE", 10L, 0L, 30L)),
                ValidationError.InvalidRequest);
            AssertInvalid(
                EventHireReuse.Evaluate(models, stock, batches, new Request("KRZ-BIALE", 10L, -1L, 30L)),
                ValidationError.InvalidRequest);
            AssertInvalid(
                EventHireReuse.Evaluate(models, stock, batches, new Request("KRZ-BIALE", 10L, 40L, 30L)),
                ValidationError.InvalidRequest);
            AssertInvalid(
                EventHireReuse.Evaluate(models, stock, batches, new Request("KRZ-BRAK", 10L, 0L, 30L)),
                ValidationError.InvalidRequest);

            AssertInvalid(
                EventHireReuse.Evaluate(
                    new[] { new ChairModel("", 1L) },
                    stock,
                    batches,
                    request),
                ValidationError.InvalidModel);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    new[] { new ChairModel("KRZ-BIALE", -1L) },
                    stock,
                    batches,
                    request),
                ValidationError.InvalidModel);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    new[] { new ChairModel("KRZ-BIALE", 1L), new ChairModel("KRZ-BIALE", 2L) },
                    stock,
                    batches,
                    request),
                ValidationError.DuplicateModelId);

            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    new[] { new StockLine("KRZ-BIALE", -1L) },
                    batches,
                    request),
                ValidationError.InvalidStock);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    new[] { new StockLine("KRZ-OBCY", 4L) },
                    batches,
                    request),
                ValidationError.UnknownStockModel);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    new[] { new StockLine("KRZ-BIALE", 4L), new StockLine("KRZ-BIALE", 5L) },
                    batches,
                    request),
                ValidationError.DuplicateStockModel);

            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[] { Batch("P-1", "KRZ-BIALE", 0L, 10L, 20L) },
                    request),
                ValidationError.InvalidBatch);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[] { Batch("P-1 ", "KRZ-BIALE", 4L, 10L, 20L) },
                    request),
                ValidationError.InvalidBatch);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[] { Batch("P-1", "KRZ-BIALE", 4L, 20L, 20L) },
                    request),
                ValidationError.InvalidBatch);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[] { Batch("P-1", "KRZ-BIALE", 4L, -1L, 20L) },
                    request),
                ValidationError.InvalidBatch);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[]
                    {
                        Batch("P-1", "KRZ-BIALE", 4L, 10L, 20L),
                        Batch("P-1", "KRZ-BANK", 3L, 11L, 21L)
                    },
                    request),
                ValidationError.DuplicateBatchId);
            AssertInvalid(
                EventHireReuse.Evaluate(
                    models,
                    stock,
                    new[] { Batch("P-X", "KRZ-OBCY", 4L, 10L, 20L) },
                    request),
                ValidationError.UnknownBatchModel);

            AssertInvalid(
                EventHireReuse.Evaluate(
                    new[] { new ChairModel("KRZ-MAX", 0L) },
                    new[] { new StockLine("KRZ-MAX", long.MaxValue) },
                    new[] { Batch("P-OV", "KRZ-MAX", 1L, 0L, 1L) },
                    new Request("KRZ-MAX", 1L, 0L, 2L)),
                ValidationError.ArithmeticOverflow);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var models = Models();
            var stock = Stock();
            var batches = new[]
            {
                Batch("p-z", "KRZ-BIALE", 12L, 100L, 160L),
                Batch("P-A", "KRZ-BIALE", 12L, 110L, 160L),
                Batch("P-M", "KRZ-BANK", 9L, 90L, 140L)
            };
            var request = new Request("KRZ-BIALE", 50L, 100L, 200L);

            var modelsSnapshot = (ChairModel[])models.Clone();
            var stockSnapshot = (StockLine[])stock.Clone();
            var batchesSnapshot = (CleanedBatch[])batches.Clone();

            Result first = EventHireReuse.Evaluate(models, stock, batches, request);
            Result second = EventHireReuse.Evaluate(models, stock, batches, request);

            Assert.AreEqual(Outcome.Ready, first.Status);
            Assert.AreEqual(160L, first.EarliestMinute);
            Assert.AreEqual(54L, first.AvailableAtEarliest);
            Assert.AreEqual(2, first.AppliedBatches.Count);
            Assert.AreEqual("P-A", first.AppliedBatches[0].BatchId);
            Assert.AreEqual("p-z", first.AppliedBatches[1].BatchId);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Error, second.Error);
            Assert.AreEqual(first.EarliestMinute, second.EarliestMinute);
            Assert.AreEqual(first.AvailableAtEarliest, second.AvailableAtEarliest);
            Assert.AreEqual(first.AvailableAtDeadline, second.AvailableAtDeadline);
            Assert.AreEqual(first.AppliedBatches.Count, second.AppliedBatches.Count);
            for (int i = 0; i < first.AppliedBatches.Count; i++)
            {
                Assert.AreEqual(first.AppliedBatches[i].BatchId, second.AppliedBatches[i].BatchId);
                Assert.AreEqual(first.AppliedBatches[i].ReadyMinute, second.AppliedBatches[i].ReadyMinute);
                Assert.AreEqual(first.AppliedBatches[i].Quantity, second.AppliedBatches[i].Quantity);
                Assert.AreEqual(first.AppliedBatches[i].PoolAfter, second.AppliedBatches[i].PoolAfter);
            }

            CollectionAssert.AreEqual(modelsSnapshot, models);
            CollectionAssert.AreEqual(stockSnapshot, stock);
            CollectionAssert.AreEqual(batchesSnapshot, batches);
        }

        [Test]
        public void ReserveHoleMustBeFilledBeforeRequiredCount()
        {
            var models = new[] { new ChairModel("KRZ-SKL", 15L) };
            var stock = new[] { new StockLine("KRZ-SKL", 10L) };
            var batches = new[]
            {
                Batch("P-FILL", "KRZ-SKL", 8L, 10L, 30L),
                Batch("P-NEED", "KRZ-SKL", 12L, 20L, 50L)
            };
            var request = new Request("KRZ-SKL", 12L, 0L, 80L);

            Result result = EventHireReuse.Evaluate(models, stock, batches, request);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(-5L, result.InitialPool);
            Assert.AreEqual(50L, result.EarliestMinute);
            Assert.AreEqual(15L, result.AvailableAtEarliest);
            Assert.AreEqual(2, result.AppliedBatches.Count);
            AssertApplied(result.AppliedBatches[0], "P-FILL", 30L, 8L, 3L);
            AssertApplied(result.AppliedBatches[1], "P-NEED", 50L, 12L, 15L);
        }

        private static void AssertInvalid(Result result, ValidationError expectedError)
        {
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(expectedError, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.IsNull(result.ModelId);
            Assert.IsNull(result.EarliestMinute);
            Assert.AreEqual(0, result.AppliedBatches.Count);
        }

        private static void AssertApplied(
            AppliedBatch actual,
            string expectedBatchId,
            long expectedReadyMinute,
            long expectedQuantity,
            long expectedPoolAfter)
        {
            Assert.AreEqual(expectedBatchId, actual.BatchId);
            Assert.AreEqual(expectedReadyMinute, actual.ReadyMinute);
            Assert.AreEqual(expectedQuantity, actual.Quantity);
            Assert.AreEqual(expectedPoolAfter, actual.PoolAfter);
        }
    }
}
