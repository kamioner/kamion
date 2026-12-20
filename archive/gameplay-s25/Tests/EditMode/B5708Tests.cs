using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneServiceLift;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie dane przykładowe, masy w gramach.
    public class B5708Tests
    {
        [Test]
        public void PreservesQueueAcrossWeightSplitsAndSkips()
        {
            var queue = new[] { new Pallet("z", 60), new Pallet("A", 50),
                new Pallet("x", 101), new Pallet("a", 50) };
            var original = (Pallet[])queue.Clone();
            for (int i = 0; i < 2; i++)
            {
                var plan = Plan(Feature.Pallets | Feature.Refrigeration, 3, 120, 20, queue);
                Assert.AreEqual(Verdict.Compatible, plan.Status);
                Assert.AreEqual(2, plan.Result.Trips.Count);
                CollectionAssert.AreEqual(new[] { original[0] }, plan.Result.Trips[0]);
                CollectionAssert.AreEqual(new[] { original[1], original[3] }, plan.Result.Trips[1]);
                CollectionAssert.AreEqual(new[] { original[2] }, plan.Result.SetAside);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void FullCabinStartsNextTripEvenWithSpareCapacity()
        {
            var queue = new[] { new Pallet("c", 1), new Pallet("b", 1), new Pallet("a", 1) };
            var result = Plan(Feature.Pallets, 2, 10, 0, queue).Result;
            Assert.AreEqual(2, result.Trips.Count);
            CollectionAssert.AreEqual(new[] { queue[0], queue[1] }, result.Trips[0]);
            CollectionAssert.AreEqual(new[] { queue[2] }, result.Trips[1]);
            Assert.IsEmpty(result.SetAside);
        }

        [Test]
        public void SkipsHeavyFirstPalletWithoutEmptyTrip()
        {
            var queue = new[] { new Pallet("z", 91), new Pallet("b", 90), new Pallet("a", 92) };
            var result = Plan(Feature.Pallets, 1, 100, 10, queue).Result;
            Assert.AreEqual(1, result.Trips.Count);
            CollectionAssert.AreEqual(new[] { queue[1] }, result.Trips[0]);
            CollectionAssert.AreEqual(new[] { queue[0], queue[2] }, result.SetAside);
        }

        [TestCase(10)]
        [TestCase(11)]
        public void CartLeavesNoPayload(int cart)
        {
            var queue = new[] { new Pallet("a", 1) };
            var result = Plan(Feature.Pallets, 1, 10, cart, queue).Result;
            Assert.IsEmpty(result.Trips);
            CollectionAssert.AreEqual(queue, result.SetAside);
        }

        [Test]
        public void EmptyQueue()
        {
            var result = Plan(Feature.Pallets, 1, 10, 0, Array.Empty<Pallet>()).Result;
            Assert.IsEmpty(result.Trips);
            Assert.IsEmpty(result.SetAside);
        }

        [Test]
        public void MassSumBeyondLongRangeStartsNewTrip()
        {
            var queue = new[] { new Pallet("a", long.MaxValue), new Pallet("b", 1) };
            var result = Plan(Feature.Pallets, int.MaxValue, long.MaxValue, 0, queue).Result;
            Assert.AreEqual(2, result.Trips.Count);
            CollectionAssert.AreEqual(new[] { queue[0] }, result.Trips[0]);
            CollectionAssert.AreEqual(new[] { queue[1] }, result.Trips[1]);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)128, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void GatePrecedesValidation(object declaration, Verdict expected)
        {
            var plan = Plan((Feature?)declaration, 0, 0, -1, null);
            Assert.AreEqual(expected, plan.Status);
            Assert.IsNull(plan.Result);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("a")]
        public void RejectsMissingOrRepeatedIdEvenOnHeavyPallet(string id)
        {
            Assert.Throws<ArgumentException>(() => Plan(Feature.Pallets, 1, 1, 0,
                new[] { new Pallet("a", 1), new Pallet(id, 2) }));
        }

        [Test]
        public void RejectsNullQueue()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(Feature.Pallets, 1, 1, 0, null));
        }

        [TestCase(0, 1, 0, 1)]
        [TestCase(-1, 1, 0, 1)]
        [TestCase(1, 0, 0, 1)]
        [TestCase(1, -1, 0, 1)]
        [TestCase(1, 1, -1, 1)]
        [TestCase(1, 1, 0, 0)]
        [TestCase(1, 1, 0, -1)]
        public void RejectsInvalidRanges(int slots, int capacity, int cart, int mass)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets,
                slots, capacity, cart, new[] { new Pallet("a", mass) }));
        }
    }
}
