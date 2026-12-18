using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeLooseRepair;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample inventory and demand.
    public class B5911Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly LooseStock[] loose = { new LooseStock("s", 90), new LooseStock("S", 3) };
        private readonly Carton[] boxes =
        {
            new Carton("a", "S"), new Carton("0", "s"),
            new Carton("Z", "S"), new Carton("A", "S")
        };

        [TestCase(0, "", 3, 0)]
        [TestCase(3, "", 0, 0)]
        [TestCase(8, "A", 0, 0)]
        [TestCase(9, "A,Z", 4, 0)]
        [TestCase(20, "A,Z,a", 0, 2)]
        public void UsesOnlyMatchingSeries(int missing, string ids, int remaining, int unmet)
        {
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, "S", missing, 5, loose, boxes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(ids, string.Join(",", plan.Repair.OpenedIds));
            Assert.AreEqual(remaining, plan.Repair.RemainingLoose);
            Assert.AreEqual(unmet, plan.Repair.Unmet);
        }

        [Test]
        public void RepeatLeavesInventoryIntact()
        {
            var before = (Carton[])boxes.Clone();
            var stock = (LooseStock[])loose.Clone();
            var first = Plan(Pallets, "S", 9, 5, loose, boxes).Repair;
            var second = Plan(Pallets, "S", 9, 5, loose, boxes).Repair;
            CollectionAssert.AreEqual(before, boxes);
            CollectionAssert.AreEqual(stock, loose);
            CollectionAssert.AreEqual(first.OpenedIds, second.OpenedIds);
            Assert.AreEqual(first.RemainingLoose, second.RemainingLoose);
            Assert.AreEqual(first.Unmet, second.Unmet);
        }

        [Test]
        public void LargeCartonDoesNotOverflow()
        {
            var result = Plan(Pallets, "S", 4, int.MaxValue, loose, boxes).Repair;
            Assert.AreEqual(int.MaxValue - 1, result.RemainingLoose);
            Assert.AreEqual(1, result.OpenedIds.Count);
            Assert.AreEqual(0, result.Unmet);
        }

        [Test]
        public void AbsentSeriesIsShortage()
        {
            var result = Plan(Pallets, "X", int.MaxValue, 5, loose, boxes).Repair;
            Assert.AreEqual(int.MaxValue, result.Unmet);
            Assert.AreEqual(0, result.RemainingLoose);
            Assert.AreEqual(0, result.OpenedIds.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var plan = Plan(declared, null, -1, 0, null, null);
            Assert.AreEqual(expected, plan.Status);
            Assert.IsNull(plan.Repair);
        }

        [Test]
        public void RejectsInvalidInventoryEvenWhenCovered()
        {
            Assert.Throws<ArgumentException>(() => Plan(Pallets, " ", 0, 5, loose, boxes));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, "S", 0, 5, null, boxes));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, "S", 0, 5, loose, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, "S", 0, 5, new[] { default(LooseStock) }, boxes));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, "S", 0, 5, new[] { loose[0], loose[0] }, boxes));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, "S", 0, 5, loose, new[] { new Carton("", "S") }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, "S", 0, 5, loose, new[] { new Carton("A", null) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, "S", 0, 5, loose, new[] { boxes[0], new Carton("a", "s") }));
        }

        [Test]
        public void RejectsInvalidCounts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, "S", -1, 5, loose, boxes));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, "S", 1, 0, loose, boxes));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, "S", 1, 5, new[] { new LooseStock("s", -1) }, boxes));
        }
    }
}
