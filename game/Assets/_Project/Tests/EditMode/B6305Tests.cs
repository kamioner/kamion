using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FoldCrateBands;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and stock are in mm.
    public class B6305Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Bundle[] bundles = { new Bundle("Z", 600, 400, 100), new Bundle("A", 300, 200, 50) };
        readonly Roll[] rolls = { new Roll("z", 1050), new Roll("a", 2200), new Roll("b", 1450) };

        [Test]
        public void TakesFirstSufficientRollAndRestartsSearchForEachCut()
        {
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, bundles, rolls, 50);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            var result = plan.Operation;
            Assert.AreEqual(null, result.FirstMissing);
            Assert.AreEqual(4, result.Completed.Count);
            var expected = new long[] { 1450, 1050, 750, 550 };
            var sources = new[] { "a", "z", "a", "b" };
            for (int i = 0; i < expected.Length; i++)
            {
                var cut = result.Completed[i];
                Assert.AreEqual(expected[i], cut.LengthMm);
                Assert.AreEqual(sources[i], cut.RollId);
                Assert.AreEqual(bundles[i / 2].Id, cut.BundleId);
                Assert.AreEqual(i % 2 == 0 ? Direction.Length : Direction.Width, cut.Axis);
            }
            Assert.AreEqual(new Roll("z", 0), result.Remainders[0]);
            Assert.AreEqual(new Roll("a", 0), result.Remainders[1]);
            Assert.AreEqual(new Roll("b", 900), result.Remainders[2]);
        }

        [Test]
        public void FragmentsExactlyCoverWidthOnlyIfJoined()
        {
            var stock = new[] { new Roll("x", 2000), new Roll("y", 500) };
            var result = Plan(Pallets, bundles, stock, 50).Operation;
            Assert.AreEqual(1, result.Completed.Count);
            var missing = result.FirstMissing.Value;
            Assert.AreEqual("Z", missing.BundleId);
            Assert.AreEqual(Direction.Width, missing.Axis);
            Assert.AreEqual(1050L, missing.LengthMm);
            Assert.AreEqual(null, missing.RollId);
            Assert.AreEqual(550L, result.Remainders[0].RemainingMm);
            Assert.AreEqual(500L, result.Remainders[1].RemainingMm);
            Assert.AreEqual(2000L, stock[0].RemainingMm);
        }

        [Test]
        public void EmptyStockAndEmptyOrder()
        {
            var empty = Plan(Pallets, Array.Empty<Bundle>(), rolls, 0).Operation;
            Assert.AreEqual(null, empty.FirstMissing);
            Assert.AreEqual(rolls[0], empty.Remainders[0]);
            var shortage = Plan(Pallets, bundles, Array.Empty<Roll>(), 0).Operation;
            Assert.AreEqual(0, shortage.Completed.Count);
            Assert.AreEqual(1400L, shortage.FirstMissing.Value.LengthMm);
            Assert.AreEqual(Direction.Length, shortage.FirstMissing.Value.Axis);
        }

        [Test]
        public void GatePrecedesOperation()
        {
            var unknown = Plan(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Operation);
            var invalid = Plan((CargoFit.Feature)128, bundles, rolls, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.AreEqual(null, invalid.Operation);
            var denied = Plan(CargoFit.Feature.None, bundles, rolls, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.AreEqual(null, denied.Operation);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenAfterShortage()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, rolls, 0));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, bundles, null, 0));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { bundles[0], bundles[0] }, Array.Empty<Roll>(), 0));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, bundles, new[] { rolls[0], rolls[0] }, 0));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { default(Bundle) }, rolls, 0));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, bundles, new[] { new Roll(" ", 1) }, 0));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, bundles, new[] { new Roll(" x", 1) }, 0));
        }

        [Test]
        public void RejectsBadRangesAndOverflow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, bundles, rolls, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, bundles, new[] { new Roll("r", -1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Bundle("b", 0, 1, 1) }, rolls, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Bundle("b", 1, -1, 1) }, rolls, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Bundle("b", 1, 1, 0) }, rolls, 0));
            Assert.Throws<OverflowException>(() => Plan(Pallets, bundles, rolls, long.MaxValue));
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { new Bundle("b", 1, long.MaxValue, 1) }, rolls, 0));
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { new Bundle("b", long.MaxValue / 2, 1, 1) }, rolls, 0));
        }

        [Test]
        public void ExactMaximumAndOrdinalIds()
        {
            var stock = new[] { new Roll("x", 0), new Roll("X", long.MaxValue) };
            var result = Plan(Pallets, new[] { new Bundle("b", 1, 1, 1) }, stock, long.MaxValue - 4).Operation;
            Assert.AreEqual("X", result.Completed[0].RollId);
            Assert.AreEqual(0L, result.Remainders[1].RemainingMm);
            Assert.AreEqual(long.MaxValue, result.FirstMissing.Value.LengthMm);
        }

        [Test]
        public void RepeatableWithoutChangingInputs()
        {
            var before = (Roll[])rolls.Clone();
            var order = (Bundle[])bundles.Clone();
            var first = Plan(Pallets, bundles, rolls, 50).Operation;
            var second = Plan(Pallets, bundles, rolls, 50).Operation;
            CollectionAssert.AreEqual(before, rolls);
            CollectionAssert.AreEqual(order, bundles);
            CollectionAssert.AreEqual(first.Completed, second.Completed);
            CollectionAssert.AreEqual(first.Remainders, second.Remainders);
        }
    }
}
