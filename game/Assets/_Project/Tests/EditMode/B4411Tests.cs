using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicCoverage;

namespace Game.Tests
{
    // WORKING_VALUE: all sample identifiers, dimensions, quantities and areas.
    public class B4411Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Variant Sample = new Variant("P", "A", "K");

        static Result Floor(long area, params Lot[] lots) =>
            Check(Pallets, Sample, 300, 200, 4, area, lots);

        [Test]
        public void ForeignStockCannotReplaceOneMissingPiece()
        {
            var stock = new[]
            {
                new Lot("a", Sample, 5),
                new Lot("b", new Variant("P", "a", "K"), 100),
                new Lot("c", new Variant("p", "A", "K"), 100),
                new Lot("d", new Variant("P", "A", "k"), 100),
                new Lot("A", Sample, 2)
            };
            var result = Floor(480000, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.NeedsCartons, result.Status);
            Assert.AreEqual(420000L, result.AvailableMm2);
            Assert.AreEqual(60000L, result.MissingMm2);
            Assert.AreEqual(1L, result.AdditionalCartons);
            Assert.AreEqual("a", stock[0].Id);
            Assert.AreEqual(5L, stock[0].GoodPieces);
            Assert.AreEqual(420000L, Floor(480000, stock).AvailableMm2);
        }

        [Test]
        public void ExactCoverageAndSurplus()
        {
            var lot = new Lot("a", Sample, 8);
            var result = Floor(480000, lot);
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(0L, result.MissingMm2);
            Assert.AreEqual(0L, result.AdditionalCartons);
            Assert.AreEqual(480000L, Floor(1, lot).AvailableMm2);
            Assert.AreEqual(0L, Floor(1, lot).MissingMm2);
            Assert.AreEqual(Outcome.Covered, Floor(0).Status);
        }

        [Test]
        public void RoundsOnlyAboveFullCarton()
        {
            Assert.AreEqual(1L, Floor(240000).AdditionalCartons);
            Assert.AreEqual(2L, Floor(240001).AdditionalCartons);
            Assert.AreEqual(3L, Floor(540001, new Lot("a", Sample, 1)).AdditionalCartons);
        }

        [Test]
        public void CannotOrderStillReportsShortfall()
        {
            var result = Check(Pallets, Sample, 300, 200, 4, 480000,
                new[] { new Lot("a", Sample, 7) }, false);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(60000L, result.MissingMm2);
            Assert.IsNull(result.AdditionalCartons);
        }

        [Test]
        public void MissingDeclarationSkipsValidation()
        {
            var result = Check(null, default, 0, 0, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotCalculated, result.Status);
            Assert.IsNull(result.AdditionalCartons);
        }

        [Test]
        public void WithoutPalletsSkipsValidation()
        {
            var result = Check(CargoFit.Feature.None, default, 0, 0, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotCalculated, result.Status);
            Assert.IsNull(result.AdditionalCartons);
        }

        [Test]
        public void RejectsInvalidQuantitiesAndUnits()
        {
            var empty = Array.Empty<Lot>();
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Sample, 0, 1, 1, 1, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Sample, 1, -1, 1, 1, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Sample, 1, 1, 0, 1, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(-1).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, new Lot("x", Sample, -1)).Status);
        }

        [Test]
        public void RejectsEmptyIdsAndRepeatedLotEvenAfterCoverage()
        {
            var lot = new Lot("x", Sample, 1);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, lot, lot).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, new Lot(" ", Sample, 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, new Lot("x", new Variant("", "A", "K"), 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, new Lot("x", new Variant("P", null, "K"), 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new Variant("P", "A", " "), 1, 1, 1, 1, Array.Empty<Lot>()).Status);
        }

        [Test]
        public void RejectsOverflowOfProductAndSum()
        {
            var max = new Lot("x", Sample, long.MaxValue);
            Assert.AreEqual(Outcome.InvalidData, Floor(1, max).Status);
            var lots = new[] { max, new Lot("y", Sample, 1) };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Sample, 1, 1, 1, 1, lots).Status);
        }

        [Test]
        public void FullRangeWithoutIntermediateOverflow()
        {
            var empty = Array.Empty<Lot>();
            Assert.AreEqual(long.MaxValue, Check(Pallets, Sample, 1, 1, 1, long.MaxValue, empty).AdditionalCartons);
            Assert.AreEqual(1L, Check(Pallets, Sample, int.MaxValue, int.MaxValue, 4, long.MaxValue, empty).AdditionalCartons);
        }
    }
}
