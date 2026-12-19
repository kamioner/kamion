using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.HandballCartLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic ball-cart queue, lift limits in grams and places.
    public class B10108Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Cart[] TypicalQueue() => new[]
        {
            new Cart("W-01", 1200L), new Cart("W-02", 1800L), new Cart("W-03", 2000L),
            new Cart("W-04", 900L), new Cart("W-05", 2600L), new Cart("W-06", 700L),
            new Cart("W-07", 1500L)
        };

        [Test]
        public void TypicalQueueSplitsIntoMaximalConsecutiveBatches()
        {
            var queue = TypicalQueue();
            var result = Plan(Pallets, queue, 3, 5000L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(-1, result.FirstBlockedIndex);
            Assert.IsNull(result.FirstBlockedId);
            Assert.AreEqual(3, result.Batches.Count);
            CollectionAssert.AreEqual(new[] { "W-01", "W-02", "W-03" }, result.Batches[0].CartIds);
            Assert.AreEqual(5000L, result.Batches[0].TotalMassG);
            CollectionAssert.AreEqual(new[] { "W-04", "W-05", "W-06" }, result.Batches[1].CartIds);
            Assert.AreEqual(4200L, result.Batches[1].TotalMassG);
            CollectionAssert.AreEqual(new[] { "W-07" }, result.Batches[2].CartIds);
            Assert.AreEqual(1500L, result.Batches[2].TotalMassG);
        }

        [Test]
        public void PlaceLimitSplitsEvenWhenMassWouldFit()
        {
            var result = Plan(Pallets, new[]
            {
                new Cart("A", 100L), new Cart("B", 200L), new Cart("C", 300L)
            }, 2, 10000L);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2, result.Batches.Count);
            CollectionAssert.AreEqual(new[] { "A", "B" }, result.Batches[0].CartIds);
            CollectionAssert.AreEqual(new[] { "C" }, result.Batches[1].CartIds);
            Assert.AreEqual(300L, result.Batches[0].TotalMassG);
            Assert.AreEqual(300L, result.Batches[1].TotalMassG);
        }

        [Test]
        public void SingleCartOverEmptyLiftLimitBlocksAtItsPosition()
        {
            var result = Plan(Pallets, new[]
            {
                new Cart("W-01", 1000L), new Cart("W-02", 2000L),
                new Cart("W-99", 3001L), new Cart("W-03", 500L)
            }, 4, 3000L);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(2, result.FirstBlockedIndex);
            Assert.AreEqual("W-99", result.FirstBlockedId);
            Assert.AreEqual(1, result.Batches.Count);
            CollectionAssert.AreEqual(new[] { "W-01", "W-02" }, result.Batches[0].CartIds);
            Assert.AreEqual(3000L, result.Batches[0].TotalMassG);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromInfeasibility()
        {
            var good = new[] { new Cart("W-01", 1000L) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, 2, 3000L).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, good, 0, 3000L).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, good, -1, 3000L).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, good, 2, 0L).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, good, 2, -5L).Status);
            foreach (var cart in new[] { default(Cart), new Cart(null, 100L), new Cart("", 100L),
                new Cart(" ", 100L), new Cart(" W-1", 100L), new Cart("W-1 ", 100L),
                new Cart("W-1", 0L), new Cart("W-1", -1L) })
                Assert.AreEqual(Outcome.InvalidData,
                    Plan(Pallets, new[] { cart }, 2, 3000L).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets,
                new[] { new Cart("W-1", 100L), new Cart("W-1", 200L) }, 2, 3000L).Status);
            // Overflow: two carts that each fit the empty lift but whose batch sum overflows long.
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new[]
            {
                new Cart("BIG-1", long.MaxValue / 2 + 1), new Cart("BIG-2", long.MaxValue / 2 + 1)
            }, int.MaxValue, long.MaxValue).Status);
        }

        [Test]
        public void EmptyQueuePlansZeroBatches()
        {
            var result = Plan(Pallets, new Cart[0], 2, 3000L);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(0, result.Batches.Count);
            Assert.AreEqual(-1, result.FirstBlockedIndex);
        }

        [Test]
        public void CargoFitVerdictsSkipWithoutResult()
        {
            var queue = TypicalQueue();
            var unknown = Plan(null, queue, 3, 5000L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Batches.Count);
            Assert.AreEqual(-1, unknown.FirstBlockedIndex);
            Assert.IsNull(unknown.FirstBlockedId);

            var incompatible = Plan(CargoFit.Feature.None, queue, 3, 5000L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Skipped, incompatible.Status);
            Assert.AreEqual(0, incompatible.Batches.Count);

            var unknownFlag = Plan((CargoFit.Feature)8, queue, 3, 5000L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Skipped, unknownFlag.Status);
            Assert.AreEqual(0, unknownFlag.Batches.Count);
        }

        [Test]
        public void RepeatableAndInputUnchanged()
        {
            var queue = TypicalQueue();
            var snapshot = new Cart[queue.Length];
            for (int i = 0; i < queue.Length; i++)
                snapshot[i] = queue[i];

            var first = Plan(Pallets, queue, 3, 5000L);
            var second = Plan(Pallets, queue, 3, 5000L);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Batches.Count, second.Batches.Count);
            for (int b = 0; b < first.Batches.Count; b++)
            {
                CollectionAssert.AreEqual(first.Batches[b].CartIds, second.Batches[b].CartIds);
                Assert.AreEqual(first.Batches[b].TotalMassG, second.Batches[b].TotalMassG);
            }

            Assert.AreEqual(snapshot.Length, queue.Length);
            for (int i = 0; i < snapshot.Length; i++)
            {
                Assert.AreEqual(snapshot[i].Id, queue[i].Id);
                Assert.AreEqual(snapshot[i].MassG, queue[i].MassG);
            }
        }
    }
}
