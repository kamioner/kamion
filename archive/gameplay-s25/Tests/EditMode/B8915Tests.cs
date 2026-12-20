using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageMargin;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic scenarios in grosze and millilitres.
    public class B8915Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly long[] Empty = Array.Empty<long>();
        private static readonly (string, long)[] Rates = { ("A", 20), ("a", 30), ("B", 90) };

        [Test]
        public void ReportsEveryComponentAndPreservesEvents()
        {
            var ids = new[] { "a", "A", "a" };
            var legs = new long[] { 750, 500 };
            var fees = new long[] { 40, 10 };
            var result = Calculate(Pallets, 1000, Rates, ids, fees, legs, 600);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan.Value;
            Assert.AreEqual(1000, plan.BaseGr);
            Assert.AreEqual(50, plan.BonusesGr);
            Assert.AreEqual(1050, plan.RevenueGr);
            Assert.AreEqual(50, plan.FeesGr);
            Assert.AreEqual(1250, plan.FuelMl);
            Assert.AreEqual(750, plan.FuelGr);
            Assert.AreEqual(250, plan.MarginGr);
            Assert.AreEqual(result, Calculate(Pallets, 1000, Rates, ids, fees, legs, 600));
            CollectionAssert.AreEqual(new[] { "a", "A", "a" }, ids);
            CollectionAssert.AreEqual(new long[] { 750, 500 }, legs);
            CollectionAssert.AreEqual(new long[] { 40, 10 }, fees);
        }

        [Test]
        public void DuplicatePaysOnceAndTwoLegsReachHalfAGrosz()
        {
            var first = Calculate(Pallets, 0, Rates, new[] { "A" }, new long[] { 20 },
                new long[] { 2 }, 100).Plan.Value;
            var final = Calculate(Pallets, 0, Rates, new[] { "A", "A" }, new long[] { 20 },
                new long[] { 2, 3 }, 100).Plan.Value;
            Assert.AreEqual(20, first.RevenueGr);
            Assert.AreEqual(first.RevenueGr, final.RevenueGr);
            Assert.AreEqual(0, first.FuelGr);
            Assert.AreEqual(1, final.FuelGr);
            Assert.AreEqual(-1, final.MarginGr);
        }

        [Test]
        public void ChecksPalletsBeforeAccounting()
        {
            var unknown = Calculate(null, 0, null, null, null, null, 0);
            var blocked = Calculate(CargoFit.Feature.None, 0, null, null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsBadDefinitionsAndReferences()
        {
            var ids = Array.Empty<string>();
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0,
                new[] { ("A", 1L), ("A", 2L) }, ids, Empty, Empty, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0,
                new[] { (" ", 0L) }, ids, Empty, Empty, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0,
                Rates, new[] { "C" }, Empty, Empty, 1));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0,
                Rates, null, Empty, Empty, 1));
        }

        [Test]
        public void RejectsNegativeInputsEvenWhenUnused()
        {
            var ids = Array.Empty<string>();
            var bad = new long[] { 2, -1 };
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, Rates, ids, Empty, Empty, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, Rates, ids, Empty, Empty, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, Rates, ids, bad, Empty, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, Rates, ids, Empty, bad, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0,
                new[] { ("A", -1L) }, ids, Empty, Empty, 1));
        }

        [Test]
        public void HandlesWideProductAndRejectsOverflow()
        {
            var ids = Array.Empty<string>();
            var max = new[] { long.MaxValue };
            var excess = new[] { long.MaxValue, 1L };
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, Rates, ids, Empty, max, 1000).Plan.Value.FuelGr);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, Rates, ids, Empty, max, 1001));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, Rates, ids, Empty, excess, 1));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, Rates, ids, excess, Empty, 1));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, Rates, new[] { "A" }, Empty, Empty, 1));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, Rates, ids, max, new long[] { 2 }, 1000));
        }
    }
}
