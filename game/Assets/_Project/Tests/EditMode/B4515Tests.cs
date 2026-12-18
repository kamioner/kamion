using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraHire;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario times, prices and quantities.
    public class B4515Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Batch Stands(string id = "Z", long early = 1470, long late = 1471)
            => new Batch(id, 3, 1380, 60, 30, 500, 20, early, late);

        [Test]
        public void ComparesBatchesAcrossMidnightAndChargesTripOnce()
        {
            var input = new[] { Stands("a"), new Batch("Z", 2, 0, 10, 5, 100, 7, 10, 21) };
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration, input, 80);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual(2, plan.Lines.Count);
            Assert.AreEqual("Z", plan.Lines[0].Id);
            Assert.AreEqual(100L, plan.Lines[0].Early.TotalGrosze);
            Assert.AreEqual(142L, plan.Lines[0].Late.TotalGrosze);
            Assert.AreEqual("a", plan.Lines[1].Id);
            Assert.AreEqual(560L, plan.Lines[1].Early.TotalGrosze);
            Assert.AreEqual(620L, plan.Lines[1].Late.TotalGrosze);
            Assert.AreEqual(660L, plan.EarlyHireGrosze);
            Assert.AreEqual(762L, plan.LateHireGrosze);
            Assert.AreEqual(22L, plan.NetSavingGrosze);
        }

        [Test]
        public void CountsOnlyStartedUnits()
        {
            var line = Compare(Pallets, new[] { Stands("A", 1440, 1441) }, 0).Plan.Lines[0];
            Assert.AreEqual(0L, line.Early.Units);
            Assert.AreEqual(1L, line.Late.Units);
            line = Compare(Pallets, new[] { Stands() }, 0).Plan.Lines[0];
            Assert.AreEqual(1L, line.Early.Units);
            Assert.AreEqual(2L, line.Late.Units);
        }

        [Test]
        public void KeepsZeroAndNegativeSavings()
        {
            var data = new[] { Stands() };
            Assert.AreEqual(0L, Compare(Pallets, data, 60).Plan.NetSavingGrosze);
            Assert.AreEqual(-1L, Compare(Pallets, data, 61).Plan.NetSavingGrosze);
        }

        [Test]
        public void SkipsPricingWithoutPalletSupport()
        {
            var unknown = Compare(null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var rejected = Compare(CargoFit.Feature.None, new[] { Stands() }, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, 0));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Array.Empty<Batch>(), 0));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Stands(" ") }, 0));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { Stands(), Stands() }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { Stands() }, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { Stands(early: 1379) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { Stands(late: 1469) }, 0));
            var invalid = new Batch("A", 1, 0, 0, 0, 0, 1, 0, 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => Compare(Pallets, new[] { invalid }, 0));
        }

        [Test]
        public void HandlesMaximumMinuteAndRejectsMoneyOverflow()
        {
            var max = new Batch("A", 1, 0, 0, 1, 0, 1, 0, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Compare(Pallets, new[] { max }, 0).Plan.NetSavingGrosze);
            var pair = new Batch("B", 2, 0, 0, 1, 0, long.MaxValue, 0, 1);
            Assert.Throws<OverflowException>(() => Compare(Pallets, new[] { pair }, 0));
            Assert.Throws<OverflowException>(() => Compare(Pallets, new[] { max, Stands() }, 0));
        }
    }
}
