using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneRailCuts;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions in mm.
    public class B5704Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReusesThresholdRemainderThenFitsExactly()
        {
            var rails = new[] { new Piece("long", 1200), new Piece("short", 1000) };
            var cuts = new[] { new Piece("z", 600), new Piece("a", 397) };
            var result = PlanCuts(Pallets | CargoFit.Feature.LooseBulk, rails, cuts, 3, 397);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            Assert.AreEqual(new[] { (cuts[0], "short"), (cuts[1], "short") }, plan.Completed);
            Assert.IsEmpty(plan.Unfulfilled);
            Assert.AreEqual(3L, plan.WasteMm);
            Assert.AreEqual(new[] { new Piece("long", 1200) }, plan.Available);
        }

        [Test]
        public void InsufficientKerfLeavesRailForLaterCut()
        {
            var cuts = new[] { new Piece("x", 98), new Piece("y", 101), new Piece("z", 97) };
            var plan = PlanCuts(Pallets, new[] { new Piece("r", 100) }, cuts, 3, 1).Plan;
            Assert.AreEqual(new[] { cuts[0], cuts[1] }, plan.Unfulfilled);
            Assert.AreEqual(new[] { (cuts[2], "r") }, plan.Completed);
            Assert.AreEqual(3L, plan.WasteMm);
            Assert.IsEmpty(plan.Available);
        }

        [Test]
        public void SkipsTooTightRailAndCountsShortEnd()
        {
            var tight = new Piece("a", 102);
            var plan = PlanCuts(Pallets, new[] { tight, new Piece("b", 107) },
                new[] { new Piece("x", 100) }, 3, 5).Plan;
            Assert.AreEqual("b", plan.Completed[0].RailId);
            Assert.AreEqual(7L, plan.WasteMm);
            Assert.AreEqual(new[] { tight }, plan.Available);
        }

        [Test]
        public void OrdinalTieAndZeroKerfAreRepeatableWithoutMutation()
        {
            var rails = new[] { new Piece("a", 20), new Piece("Z", 20) };
            var cuts = new[] { new Piece("x", 5) };
            var first = PlanCuts(Pallets, rails, cuts, 0, 1).Plan;
            var second = PlanCuts(Pallets, rails, cuts, 0, 1).Plan;
            Assert.AreEqual("Z", first.Completed[0].RailId);
            Assert.AreEqual(0L, first.WasteMm);
            Assert.AreEqual(new[] { rails[0], new Piece("Z", 15) }, first.Available);
            Assert.AreEqual(first.Completed, second.Completed);
            Assert.AreEqual(first.Available, second.Available);
            Assert.AreEqual(new[] { new Piece("a", 20), new Piece("Z", 20) }, rails);
            Assert.AreEqual(new[] { new Piece("x", 5) }, cuts);
        }

        [Test]
        public void BlocksBeforePlanning()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = PlanCuts(declared, null, null, 0, 1);
                Assert.AreEqual(expected, result.Status);
                Assert.IsNull(result.Plan);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128 | Pallets, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndRanges()
        {
            var ok = new[] { new Piece("x", 10) };
            var duplicate = new[] { ok[0], new Piece("x", 20) };
            Assert.Throws<ArgumentNullException>(() => PlanCuts(Pallets, null, ok, 0, 1));
            Assert.Throws<ArgumentNullException>(() => PlanCuts(Pallets, ok, null, 0, 1));
            Assert.Throws<ArgumentException>(() => PlanCuts(Pallets, duplicate, ok, 0, 1));
            Assert.Throws<ArgumentException>(() => PlanCuts(Pallets, ok, duplicate, 0, 1));
            Assert.Throws<ArgumentException>(() => PlanCuts(Pallets, new[] { new Piece(null, 1) }, ok, 0, 1));
            Assert.Throws<ArgumentException>(() => PlanCuts(Pallets, ok, new[] { new Piece(" ", 1) }, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanCuts(Pallets, ok, ok, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanCuts(Pallets, ok, ok, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanCuts(Pallets, new[] { new Piece("r", 0) }, ok, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanCuts(Pallets, ok, new[] { new Piece("c", -1) }, 0, 1));
        }

        [Test]
        public void LargeKerfCannotWrapAndWasteExceedsIntRange()
        {
            const int max = int.MaxValue;
            var rails = new[] { new Piece("a", max), new Piece("b", max) };
            var cuts = new[] { new Piece("x", 1), new Piece("y", 1) };
            var blocked = PlanCuts(Pallets, rails, cuts, max, 1).Plan;
            Assert.AreEqual(cuts, blocked.Unfulfilled);
            Assert.AreEqual(rails, blocked.Available);
            var plan = PlanCuts(Pallets, rails, cuts, max - 1, 1).Plan;
            Assert.AreEqual(2L * (max - 1), plan.WasteMm);
            Assert.AreEqual(2, plan.Completed.Count);
        }
    }
}
