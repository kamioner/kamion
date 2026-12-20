using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingHideLift;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pallet masses and trolley capacities.
    public class B10708Tests
    {
        [Test]
        public void BothLimitsPreserveQueueAndRepeatExactly()
        {
            var queue = new[] { new Pallet("Z", 4), new Pallet("a", 6), new Pallet("A", 2),
                new Pallet("B", 3), new Pallet("C", 1) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var plan = Plan(Feature.Pallets | Feature.Refrigeration, queue, 10, 2);
                Assert.AreEqual(Verdict.Compatible, plan.Verdict);
                Assert.IsNull(plan.FirstImpossibleId);
                Assert.AreEqual(3, plan.Batches.Count);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, plan.Batches[0].PalletIds);
                Assert.AreEqual(10L, plan.Batches[0].MassGrams);
                CollectionAssert.AreEqual(new[] { "A", "B" }, plan.Batches[1].PalletIds);
                Assert.AreEqual(5L, plan.Batches[1].MassGrams);
                CollectionAssert.AreEqual(new[] { "C" }, plan.Batches[2].PalletIds);
                Assert.AreEqual(1L, plan.Batches[2].MassGrams);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void TooHeavyEvenAlone()
        {
            var plan = Plan(Feature.Pallets, new[] { new Pallet("P", 11) }, 10, 1);
            Assert.AreEqual(Verdict.Compatible, plan.Verdict);
            Assert.IsEmpty(plan.Batches);
            Assert.AreEqual("P", plan.FirstImpossibleId);
        }

        [Test]
        public void StopsAtFirstFailureAndKeepsPartialBatch()
        {
            var plan = Plan(Feature.Pallets, new[] { new Pallet("P", 2), new Pallet("Z", 11),
                new Pallet("Q", 1), new Pallet("A", 12) }, 10, 3);
            Assert.AreEqual("Z", plan.FirstImpossibleId);
            Assert.AreEqual(1, plan.Batches.Count);
            CollectionAssert.AreEqual(new[] { "P" }, plan.Batches[0].PalletIds);
            Assert.AreEqual(2L, plan.Batches[0].MassGrams);
        }

        [Test]
        public void WeightAloneSplitsWithoutOverflow()
        {
            var plan = Plan(Feature.Pallets, new[] { new Pallet("P", long.MaxValue - 1),
                new Pallet("Q", 2) }, long.MaxValue, int.MaxValue);
            Assert.AreEqual(2, plan.Batches.Count);
            Assert.AreEqual(long.MaxValue - 1, plan.Batches[0].MassGrams);
            Assert.AreEqual(2L, plan.Batches[1].MassGrams);
            Assert.IsNull(plan.FirstImpossibleId);
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var plan = Plan(Feature.Pallets, Array.Empty<Pallet>(), 1, 1);
            Assert.IsEmpty(plan.Batches);
            Assert.IsNull(plan.FirstImpossibleId);
        }

        [Test]
        public void CargoFitBlocksBeforeValidation()
        {
            var unknown = Plan(null, null, 0, 0);
            Assert.AreEqual(Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Batches);
            Assert.IsNull(unknown.FirstImpossibleId);
            var incompatible = Plan(Feature.None, null, 0, 0);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Batches);
            Assert.IsNull(incompatible.FirstImpossibleId);
        }

        [Test]
        public void InvalidInputIncludingSuffixRaisesArgumentErrors()
        {
            const Feature f = Feature.Pallets;
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Plan(f, null, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(f, empty, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(f, empty, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(f, new[] { new Pallet("P", 0) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Plan(f, new[] { new Pallet(" ", 1) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Plan(f, new[] { new Pallet("P", 2), new Pallet("P", 1) }, 1, 1));
        }
    }
}
