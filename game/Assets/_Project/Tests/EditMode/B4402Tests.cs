using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicShade;

namespace Game.Tests
{
    // All examples and carton counts are WORKING_VALUE.
    public class B4402Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MissingDeclarationSkipsValidation()
        {
            var r = Select(null, null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Outcome.NotChecked, r.Status);
        }

        [Test]
        public void MissingPalletsSkipsValidation()
        {
            var r = Select(CargoFit.Feature.Refrigeration, null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Outcome.NotChecked, r.Status);
        }

        [Test]
        public void SmallestSufficientPairAcrossLots()
        {
            var lots = new[] {
                new Lot("z", "P", "B", "1", 4), new Lot("a", "P", "B", "1", 5),
                new Lot("b", "P", "A", "1", 12), new Lot("c", "P", "B", "2", 7),
                new Lot("d", "p", "B", "1", long.MaxValue)
            };
            var r = Select(Pallets | CargoFit.Feature.Refrigeration, "P", 8, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Selected, r.Status);
            Assert.AreEqual("B", r.Shade);
            Assert.AreEqual("1", r.Caliber);
            Assert.AreEqual(9L, r.PairCartons);
            Assert.AreEqual(28L, r.TotalCartons);
            Assert.AreEqual(0L, r.MissingCartons);
            Assert.AreEqual(false, r.OnlyMixWouldFit);
            Assert.AreEqual("z", lots[0].Id);
        }

        [Test]
        public void ExactTieUsesOrdinalShadeThenCaliberInEitherOrder()
        {
            var lots = new[] { new Lot("1", "P", "a", "0", 8),
                new Lot("2", "P", "Z", "2", 8), new Lot("3", "P", "Z", "10", 8) };
            var r = Select(Pallets, "P", 8, lots);
            Assert.AreEqual(Outcome.Selected, r.Status);
            Assert.AreEqual("Z", r.Shade);
            Assert.AreEqual("10", r.Caliber);
            System.Array.Reverse(lots);
            Assert.AreEqual(r, Select(Pallets, "P", 8, lots));
        }

        [Test]
        public void MixtureExactlyCoversButSinglePairFallsShort()
        {
            var r = Select(Pallets, "P", 10, new[] { new Lot("1", "P", "A", "2", 5),
                new Lot("2", "P", "A", "1", 3), new Lot("3", "P", "A", "1", 2) });
            Assert.AreEqual(Outcome.Shortage, r.Status);
            Assert.AreEqual(true, r.OnlyMixWouldFit);
            Assert.AreEqual("1", r.Caliber);
            Assert.AreEqual(5L, r.MissingCartons);
        }

        [Test]
        public void InsufficientTotalStillReportsGapFromLargestPair()
        {
            var r = Select(Pallets, "P", 10, new[] { new Lot("1", "P", "A", "1", 2),
                new Lot("2", "P", "B", "1", 6) });
            Assert.AreEqual(false, r.OnlyMixWouldFit);
            Assert.AreEqual("B", r.Shade);
            Assert.AreEqual(4L, r.MissingCartons);
        }

        [Test]
        public void EmptyAndZeroStockAreValid()
        {
            var r = Select(Pallets, "P", 3, new Lot[0]);
            Assert.AreEqual(Outcome.Shortage, r.Status);
            Assert.AreEqual(3L, r.MissingCartons);
            Assert.AreEqual(r, Select(Pallets, "P", 3, new[] { new Lot("1", "P", "A", "1", 0) }));
        }

        [Test]
        public void InvalidRequest()
        {
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, " ", 1, new Lot[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", 0, new Lot[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", -1, new Lot[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", 1, null).Status);
        }

        [Test]
        public void InvalidLotFields()
        {
            foreach (var lot in new[] { new Lot("", "P", "A", "1", 1),
                new Lot("1", null, "A", "1", 1), new Lot("1", "P", " ", "1", 1),
                new Lot("1", "P", "A", "", 1), new Lot("1", "P", "A", "1", -1) })
                Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", 1, new[] { lot }).Status);
        }

        [Test]
        public void DuplicateDefinitionInvalidatesEvenSufficientStock()
        {
            var lot = new Lot("1", "P", "A", "1", 1);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", 1, new[] { lot, lot }).Status);
        }

        [Test]
        public void ProductAndPairOverflow()
        {
            var full = new Lot("1", "P", "A", "1", long.MaxValue);
            Assert.AreEqual(Outcome.Selected, Select(Pallets, "P", long.MaxValue, new[] { full }).Status);
            foreach (var shade in new[] { "A", "B" })
            {
                var lots = new[] { full, new Lot("2", "P", shade, "1", 1) };
                Assert.AreEqual(Outcome.InvalidData, Select(Pallets, "P", 1, lots).Status);
            }
        }
    }
}
