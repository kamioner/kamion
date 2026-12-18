using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicForks;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic distances in mm and masses in grams.
    public class B4406Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Threshold Near = new Threshold("near", 500, 1200000);
        static readonly Threshold Far = new Threshold("far", 600, 900000);

        [TestCase(500, 1200000, Outcome.Fits, "near")]
        [TestCase(501, 1200000, Outcome.Overweight, "far")]
        [TestCase(600, 900000, Outcome.Fits, "far")]
        [TestCase(600, 900001, Outcome.Overweight, "far")]
        [TestCase(601, 1, Outcome.NoEntry, null)]
        [TestCase(0, 1, Outcome.Fits, "near")]
        public void SelectsFirstInclusiveLimit(int mm, int grams, Outcome expected, string id)
        {
            var rows = new[] { Far, Near };
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, mm, grams, rows);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(id, result.Selected?.Id);
            Assert.AreEqual(Far, rows[0]);
            Assert.AreEqual(Near, rows[1]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Check(null, -1, 0, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Check(CargoFit.Feature.None, -1, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, -1, 0, null).Status);
        }

        [Test]
        public void DistinguishesMissingTableFromNoEntry()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, 1, null).Status);
            Assert.AreEqual(Outcome.NoEntry, Check(Pallets, 1, 1, new Threshold[0]).Status);
        }

        [Test]
        public void RejectsInvalidPallet()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, -1, 1, new[] { Near }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, 0, new[] { Near }).Status);
        }

        [TestCase(null, 600, 1)]
        [TestCase("", 600, 1)]
        [TestCase(" ", 600, 1)]
        [TestCase("near", 600, 1)]
        [TestCase("bad", 0, 1)]
        [TestCase("bad", 600, -1)]
        public void ValidatesEvenAfterMatch(string id, int mm, int grams)
        {
            var rows = new[] { Near, new Threshold(id, mm, grams) };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 500, 1, rows).Status);
        }

        [Test]
        public void OrdinalTieBreakIsIndependentOfOrderAndCapacity()
        {
            var upper = new Threshold("Z", 500, 1);
            var lower = new Threshold("a", 500, 2);
            var result = Check(Pallets, 500, 2, new[] { lower, upper });
            Assert.AreEqual(Outcome.Overweight, result.Status);
            Assert.AreEqual(upper, result.Selected);
            Assert.AreEqual(result, Check(Pallets, 500, 2, new[] { upper, lower }));
        }

        [Test]
        public void SupportsFullIntegerRange()
        {
            var rows = new[] { new Threshold("max", long.MaxValue, long.MaxValue), Near };
            Assert.AreEqual(Outcome.Fits, Check(Pallets, long.MaxValue, long.MaxValue, rows).Status);
            Assert.AreEqual(Outcome.Overweight, Check(Pallets, 1, long.MaxValue, rows).Status);
        }
    }
}
