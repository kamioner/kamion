using System;
using Game.Gameplay;
using NUnit.Framework;
using Stock = Game.Gameplay.ShuttlePostPairs.Stock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional stock counts.
    public class B9602Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesEachStandardInOrdinalOrder()
        {
            var input = new[] { new Stock("a", 5, 2, 8), new Stock("Z", 3, 4, 6) };
            var result = ShuttlePostPairs.Match(Pallets, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsTrue(result.Plan.Feasible);
            Assert.AreEqual(5L, result.Plan.Courts);
            Assert.AreEqual(2, result.Plan.ByStandard.Count);
            Assert.AreEqual((3, new Stock("Z", 0, 1, 0)), result.Plan.ByStandard[0]);
            Assert.AreEqual((2, new Stock("a", 3, 0, 4)), result.Plan.ByStandard[1]);
        }

        [Test]
        public void OddBaseStaysWithItsStandard()
        {
            var plan = ShuttlePostPairs.Match(Pallets, new[] { new Stock("A", 4, 3, 5) }).Plan;
            Assert.AreEqual(2L, plan.Courts);
            Assert.AreEqual((2, new Stock("A", 2, 1, 1)), plan.ByStandard[0]);
        }

        [Test]
        public void CannotPoolSingleBases()
        {
            var input = new[] { new Stock("A", 1, 1, 1), new Stock("B", 1, 1, 1) };
            var plan = ShuttlePostPairs.Match(Pallets, input).Plan;
            Assert.IsFalse(plan.Feasible);
            Assert.AreEqual(0L, plan.Courts);
            Assert.AreEqual((0, input[0]), plan.ByStandard[0]);
            Assert.AreEqual((0, input[1]), plan.ByStandard[1]);
        }

        [Test]
        public void RejectsInvalidInventory()
        {
            var row = new Stock("A", 1, 1, 2);
            Assert.Throws<ArgumentNullException>(() => ShuttlePostPairs.Match(Pallets, null));
            Assert.Throws<ArgumentException>(() => ShuttlePostPairs.Match(Pallets, new[] { row, row }));
            Assert.Throws<ArgumentException>(() => ShuttlePostPairs.Match(Pallets, new[] { default(Stock) }));
            Assert.Throws<ArgumentException>(() => ShuttlePostPairs.Match(Pallets, new[] { new Stock(" ", 1, 1, 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShuttlePostPairs.Match(Pallets, new[] { new Stock("A", -1, 1, 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShuttlePostPairs.Match(Pallets, new[] { new Stock("A", 1, -1, 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShuttlePostPairs.Match(Pallets, new[] { new Stock("A", 1, 1, -1) }));
        }

        [Test]
        public void ChecksPalletsBeforeInventory()
        {
            var unknown = ShuttlePostPairs.Match(null, null);
            var incompatible = ShuttlePostPairs.Match(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RepeatsWithoutChangingInput()
        {
            var input = new[] { new Stock("B", 2, 3, 8), new Stock("A", 5, 6, 8) };
            var copy = (Stock[])input.Clone();
            var first = ShuttlePostPairs.Match(Pallets, input).Plan;
            var second = ShuttlePostPairs.Match(Pallets, input).Plan;
            CollectionAssert.AreEqual(copy, input);
            CollectionAssert.AreEqual(first.ByStandard, second.ByStandard);
            Assert.AreEqual(first.Courts, second.Courts);
            Assert.AreEqual((2, new Stock("B", 0, 1, 4)), first.ByStandard[1]);
        }

        [Test]
        public void TotalExceedsIntRange()
        {
            const int n = int.MaxValue;
            var input = new[] { new Stock("A", n, n, n), new Stock("B", n, n, n), new Stock("C", n, n, n) };
            var plan = ShuttlePostPairs.Match(Pallets, input).Plan;
            Assert.AreEqual(3L * (n / 2), plan.Courts);
            Assert.AreEqual(1, plan.ByStandard[2].Remaining.Bases);
        }
    }
}
