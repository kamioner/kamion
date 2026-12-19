using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BowlingPanelLot;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic inventory and lane lengths in mm.
    public class B6702Tests
    {
        [Test]
        public void MinimumExcessBeatsFewerPanels()
        {
            var result = Select(1000, new[] {
                new Series("A", 600, 2), new Series("B", 340, 5),
                new Series("C", 250, 3) }, Feature.Pallets | Feature.LooseBulk);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var lot = result.Lot.Value;
            Assert.AreEqual("B", lot.SeriesId);
            Assert.AreEqual(3, lot.Count);
            Assert.AreEqual(1020L, lot.CoveredMm);
            Assert.AreEqual(20L, lot.ExcessMm);
        }

        [Test]
        public void ExactTieUsesOrdinalIdAndPreservesStock()
        {
            var a = new Series("a", 500, 2);
            var z = new Series("Z", 250, 4);
            var stock = new[] { a, z };
            var lot = Select(1000, stock, Feature.Pallets).Lot.Value;
            Assert.AreEqual("Z", lot.SeriesId);
            Assert.AreEqual(4, lot.Count);
            Assert.AreEqual(0L, lot.ExcessMm);
            Assert.AreEqual(lot, Select(1000, stock, Feature.Pallets).Lot.Value);
            Assert.AreEqual(lot, Select(1000, new[] { z, a }, Feature.Pallets).Lot.Value);
            CollectionAssert.AreEqual(new[] { a, z }, stock);
        }

        [Test]
        public void CannotPoolSeriesOrUseEmptyStock()
        {
            var stock = new[] { new Series("A", 600, 1), new Series("B", 400, 1),
                new Series("C", 1000, 0) };
            var result = Select(1000, stock, Feature.Pallets);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Lot);
            Assert.AreEqual(Outcome.Infeasible, Select(1, new Series[0], Feature.Pallets).Status);
        }

        [Test]
        public void InvalidDefinitionsRejectEvenAnExactMatch()
        {
            var exact = new Series("A", 1, 1);
            foreach (var bad in new[] { default(Series), new Series(" ", 1, 1),
                new Series("A", 2, 0), new Series("B", 0, 1),
                new Series("B", -1, 1), new Series("B", 1, -1) })
            {
                var result = Select(1, new[] { exact, bad }, Feature.Pallets);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Lot);
            }
            Assert.AreEqual(Outcome.InvalidData, Select(1, null, Feature.Pallets).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(0, new[] { exact }, Feature.Pallets).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(-1, new[] { exact }, Feature.Pallets).Status);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.Refrigeration })
            {
                var result = Select(0, null, declaration);
                var expected = declaration == Feature.None || declaration == Feature.Refrigeration
                    ? Verdict.Incompatible : Verdict.Unknown;
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Lot);
            }
        }

        [Test]
        public void FullIntegerRangeKeepsCoverageAndCount()
        {
            var lot = Select(int.MaxValue, new[] { new Series("A", int.MaxValue - 1, 2) },
                Feature.Pallets).Lot.Value;
            Assert.AreEqual(2, lot.Count);
            Assert.AreEqual(4294967292L, lot.CoveredMm);
            Assert.AreEqual(2147483645L, lot.ExcessMm);
            Assert.AreEqual(int.MaxValue, Select(int.MaxValue,
                new[] { new Series("B", 1, int.MaxValue) }, Feature.Pallets).Lot.Value.Count);
        }
    }
}
