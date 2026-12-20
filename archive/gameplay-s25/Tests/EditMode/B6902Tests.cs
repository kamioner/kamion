using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.FlaxOilPickup.Crate;

namespace Game.Tests.EditMode
{
    public class B6902Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE: gross masses 10, 7, 1 g in arrival order.
        static Crate[] Queue() => new[] { new Crate("Z", 8, 2), new Crate("a", 6, 1), new Crate("A", 1, 0) };

        [TestCase(3, 18, 3, 18)]
        [TestCase(3, 17, 2, 17)]
        [TestCase(3, 16, 1, 10)]
        [TestCase(3, 9, 0, 0)]
        [TestCase(1, 18, 1, 10)]
        [TestCase(0, 18, 0, 0)]
        [TestCase(3, 0, 0, 0)]
        public void TakesOnlyPrefix(int slots, long capacity, int count, long gross)
        {
            var queue = Queue();
            var ids = new[] { "Z", "a", "A" };
            for (int i = 0; i < 2; i++)
            {
                var plan = FlaxOilPickup.Plan(queue, slots, capacity, Pallets | CargoFit.Feature.Refrigeration);
                Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Verdict);
                CollectionAssert.AreEqual(new ArraySegment<string>(ids, 0, count), plan.Pickup.TakenIds);
                CollectionAssert.AreEqual(new ArraySegment<string>(ids, count, ids.Length - count), plan.Pickup.RemainingIds);
                Assert.AreEqual(gross, plan.Pickup.GrossG);
                CollectionAssert.AreEqual(Queue(), queue);
            }
        }

        [Test]
        public void EmptyQueue()
        {
            var result = FlaxOilPickup.Plan(Array.Empty<Crate>(), 1, 10, Pallets).Pickup;
            Assert.IsEmpty(result.TakenIds);
            Assert.IsEmpty(result.RemainingIds);
            Assert.AreEqual(0, result.GrossG);
        }

        [Test]
        public void MaximumLoadDoesNotWrap()
        {
            var queue = new[] { new Crate("X", long.MaxValue - 1, 1), new Crate("Y", 1, 0) };
            var result = FlaxOilPickup.Plan(queue, 2, long.MaxValue, Pallets).Pickup;
            Assert.AreEqual(long.MaxValue, result.GrossG);
            CollectionAssert.AreEqual(new[] { "Y" }, result.RemainingIds);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void RequiresPallets(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var plan = FlaxOilPickup.Plan(Queue(), 3, 18, declared);
            Assert.AreEqual(expected, plan.Verdict);
            Assert.IsNull(plan.Pickup);
        }

        [Test]
        public void RejectsInvalidLimitsAndMissingQueue()
        {
            Assert.Throws<ArgumentNullException>(() => FlaxOilPickup.Plan(null, 1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilPickup.Plan(Queue(), -1, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilPickup.Plan(Queue(), 1, -1, Pallets));
        }

        [TestCase(null, 1, 0)]
        [TestCase(" ", 1, 0)]
        [TestCase("Z", 1, 0)]
        [TestCase("X", 0, 1)]
        [TestCase("X", -1, 1)]
        [TestCase("X", 1, -1)]
        [TestCase("X", long.MaxValue, 1)]
        public void RejectsInvalidTail(string id, long net, long tare)
        {
            var queue = Queue();
            queue[2] = new Crate(id, net, tare);
            Assert.Catch<ArgumentException>(() => FlaxOilPickup.Plan(queue, 1, 1, Pallets));
        }
    }
}
