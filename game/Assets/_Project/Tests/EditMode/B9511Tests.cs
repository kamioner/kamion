using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotteryRunSets;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional patterns, quantities and orders.
    public class B9511Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static Line Plate(long n) => new Line("A", "plate", n);
        private static Line Cup(long n) => new Line("A", "cup", n);

        [Test]
        public void PartialOrderCountsShortageAgainstOriginalStock()
        {
            var result = Calculate(Pallets, 4, new[] { Plate(5), Cup(3) }, new[] { Plate(2), Cup(1) });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Plan.Sets);
            CollectionAssert.AreEqual(new[] { Cup(1), Plate(1) }, result.Plan.Remaining);
            CollectionAssert.AreEqual(new[] { Cup(1), Plate(3) }, result.Plan.Missing);
        }

        [Test]
        public void OtherPatternCannotSupplyLastPlate()
        {
            var other = new Line("a", "plate", 50);
            var plan = Calculate(Pallets, 1, new[] { other, Plate(1) }, new[] { Plate(2) }).Plan;
            Assert.AreEqual(0, plan.Sets);
            CollectionAssert.AreEqual(new[] { Plate(1), other }, plan.Remaining);
            CollectionAssert.AreEqual(new[] { Plate(1) }, plan.Missing);
        }

        [Test]
        public void OrderCapsProduction()
        {
            var plan = Calculate(Pallets, 2, new[] { Cup(9) }, new[] { Cup(3) }).Plan;
            Assert.AreEqual(2, plan.Sets);
            CollectionAssert.AreEqual(new[] { Cup(3) }, plan.Remaining);
            Assert.AreEqual(0, plan.Missing.Count);
        }

        [Test]
        public void AbsentStockAndLargestDemand()
        {
            var plan = Calculate(Pallets, 1, Array.Empty<Line>(), new[] { Cup(long.MaxValue) }).Plan;
            Assert.AreEqual(0, plan.Sets);
            Assert.AreEqual(0, plan.Remaining.Count);
            CollectionAssert.AreEqual(new[] { Cup(long.MaxValue) }, plan.Missing);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, 0, null, null);
            var rejected = Calculate(Feature.None, 0, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndOverflow()
        {
            var one = new[] { Cup(1) };
            var duplicate = new[] { Cup(1), Cup(2) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, null, one));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, one, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, one, one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, one, Array.Empty<Line>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, duplicate, one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, one, duplicate));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, new[] { new Line(" ", "cup", 1) }, one));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, one, new[] { new Line("A", null, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new[] { Cup(-1) }, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, one, new[] { Cup(0) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 2, one, new[] { Cup(long.MaxValue) }));
        }

        [Test]
        public void PermutationsPreserveResultAndInputs()
        {
            var stock = new[] { Plate(5), Cup(3) };
            var recipe = new[] { Plate(2), Cup(1) };
            var first = Calculate(Pallets, 4, stock, recipe).Plan;
            var second = Calculate(Pallets, 4, new[] { Cup(3), Plate(5) }, new[] { Cup(1), Plate(2) }).Plan;
            CollectionAssert.AreEqual(new[] { Plate(5), Cup(3) }, stock);
            CollectionAssert.AreEqual(new[] { Plate(2), Cup(1) }, recipe);
            Assert.AreEqual(first.Sets, second.Sets);
            CollectionAssert.AreEqual(first.Remaining, second.Remaining);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
        }
    }
}
