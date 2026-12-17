using NUnit.Framework;
using Game.Gameplay;
using Clearance = Game.Gameplay.CableReelStandClearance;
using Outcome = Game.Gameplay.CableReelStandClearance.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE, wszystkie wymiary w mm.
    public class B3605Tests
    {
        [TestCase(1400, 1152, Outcome.Original)]
        [TestCase(1001, 1152, Outcome.Rotated)]
        [TestCase(1000, 1152, Outcome.NoFit)]
        [TestCase(1001, 1151, Outcome.NoFit)]
        [TestCase(1400, 1151, Outcome.NoFit)]
        public void OddDiameter(int width, int height, Outcome expected)
        {
            var result = Clearance.Check(CargoFit.Feature.Pallets, "A",
                1200, 800, 150, 1001, 1400, 501, width, height);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(1400, result.OriginalWidthMm);
            Assert.AreEqual(1001, result.RotatedWidthMm);
            Assert.AreEqual(1152, result.HeightMm);
        }

        [Test]
        public void PalletLimitsBothWidths()
        {
            var result = Clearance.Check(CargoFit.Feature.Pallets | CargoFit.Feature.LooseBulk,
                "B", 1200, 900, 100, 800, 700, 450, 900, 950);
            Assert.AreEqual(Outcome.Rotated, result.Status);
            Assert.AreEqual(1200, result.OriginalWidthMm);
            Assert.AreEqual(900, result.RotatedWidthMm);
            Assert.AreEqual(950, result.HeightMm);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void DeclarationFirst(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Clearance.Check(declared, null, 0, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.NotChecked, result.Status);
            Assert.AreEqual(0, result.HeightMm);
        }

        [TestCase("A", 500, 1001)]
        [TestCase("A", int.MaxValue, 800)]
        [TestCase("A", 501, 0)]
        [TestCase(" ", 501, 800)]
        public void InvalidStand(string id, int axle, int diameter)
        {
            var result = Clearance.Check(CargoFit.Feature.Pallets, id,
                1200, 800, 150, diameter, 1400, axle, 1500, 1500);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
        }
    }
}
