using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsStandLiftBatches;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pallet masses and lift limits.
    public class B11108Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GreedyQueueIsRepeatableAndLeavesInputIntact()
        {
            var queue = new[] { ("Z", 60000L), ("a", 50000L), ("A", 50000L),
                ("D", 10000L), ("B", 20000L), ("C", 30000L) };
            var original = queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(queue, 100000, 2, Pallets);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.IsNull(result.FirstImpossibleId);
                Assert.AreEqual(4, result.Batches.Count);
                string[] expected = { "Z", "a,A", "D,B", "C" };
                long[] masses = { 60000, 100000, 30000, 30000 };
                for (int i = 0; i < expected.Length; i++)
                {
                    Assert.AreEqual(expected[i], string.Join(",", result.Batches[i].PalletIds));
                    Assert.AreEqual(masses[i], result.Batches[i].MassGrams);
                }
                Assert.AreEqual(original, queue);
            }
        }

        [Test]
        public void OverweightOnEmptyLift()
        {
            var result = Plan(new[] { ("X", 100001L) }, 100000, 2, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual("X", result.FirstImpossibleId);
            Assert.AreEqual(0, result.Batches.Count);
        }

        [Test]
        public void StopsAtFirstBlockedPallet()
        {
            var result = Plan(new[] { ("P", 1L), ("Z", 11L), ("B", 1L), ("A", 12L) }, 10, 3, Pallets);
            Assert.AreEqual("Z", result.FirstImpossibleId);
            Assert.AreEqual(1, result.Batches.Count);
            Assert.AreEqual("P", string.Join(",", result.Batches[0].PalletIds));
        }

        [Test]
        public void RejectsBadInputEvenAfterBlockage()
        {
            var q = new[] { ("P", 1L) };
            Assert.Throws<ArgumentNullException>(() => Plan(null, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(q, 0, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(q, 1, -1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(new[] { ("P", 0L) }, 1, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Plan(new[] { (" ", 1L) }, 1, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Plan(new[] { ("P", 2L), ("P", 1L) }, 1, 1, Pallets));
        }

        [Test]
        public void CargoFitGatesCalculation()
        {
            var unknown = Plan(null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Batches);
            Assert.IsNull(unknown.FirstImpossibleId);
            var missing = Plan(null, 0, 0, CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Batches);
            Assert.IsNull(missing.FirstImpossibleId);
        }

        [Test]
        public void MassComparisonCannotOverflow()
        {
            var result = Plan(new[] { ("P", long.MaxValue), ("Q", 1L) }, long.MaxValue, int.MaxValue, Pallets);
            Assert.AreEqual(2, result.Batches.Count);
            Assert.AreEqual(long.MaxValue, result.Batches[0].MassGrams);
            Assert.AreEqual(1L, result.Batches[1].MassGrams);
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Array.Empty<(string, long)>(), 1, 1, Pallets);
            Assert.AreEqual(0, result.Batches.Count);
            Assert.IsNull(result.FirstImpossibleId);
        }
    }
}
