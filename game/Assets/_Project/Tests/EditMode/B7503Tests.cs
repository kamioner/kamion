using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialCradle;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm and masses in g.
    public class B7503Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(110, 110, 30, Outcome.Selected)]
        [TestCase(109, 110, 30, Outcome.NoFit)]
        [TestCase(110, 109, 30, Outcome.NoFit)]
        [TestCase(110, 110, 29, Outcome.NoFit)]
        public void ClearanceOnBothWalls(int width, int height, int depth, Outcome expected)
        {
            var r = Select(Pallets, 100, 20, 5, new[] { new Stand("A", width, height, depth, 10) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
            Assert.AreEqual(expected, r.Result);
            Assert.AreEqual(expected == Outcome.Selected ? "A" : null, r.Selected?.Id);
        }

        [Test]
        public void LightestFitThenOrdinalIdWithoutReordering()
        {
            var heavy = new Stand("A", 110, 110, 30, 50);
            var small = new Stand("B", 110, 110, 29, 1);
            var lower = new Stand("a", 110, 110, 30, 20);
            var upper = new Stand("Z", 120, 120, 40, 20);
            var input = new[] { heavy, small, lower, upper };
            var original = (Stand[])input.Clone();
            var r = Select(Pallets | CargoFit.Feature.Refrigeration, 100, 20, 5, input);
            Assert.AreEqual(Outcome.Selected, r.Result);
            Assert.AreEqual(upper, r.Selected);
            Assert.AreEqual(upper, Select(Pallets, 100, 20, 5, input).Selected);
            Assert.AreEqual(upper, Select(Pallets, 100, 20, 5, new[] { upper, lower, small, heavy }).Selected);
            for (int i = 0; i < input.Length; i++)
                Assert.AreEqual(original[i], input[i]);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var r = Select(declared, 0, 0, -1, null);
            Assert.AreEqual(expected, r.Verdict);
            Assert.IsNull(r.Result);
            Assert.IsNull(r.Selected);
        }

        [TestCase(0, 1, 0)]
        [TestCase(1, -1, 0)]
        [TestCase(1, 1, -1)]
        public void InvalidDial(int diameter, int thickness, int clearance)
        {
            var r = Select(Pallets, diameter, thickness, clearance, new Stand[0]);
            Assert.AreEqual(Outcome.InvalidData, r.Result);
            Assert.IsNull(r.Selected);
        }

        [TestCase(null, 1, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1, 1)]
        [TestCase(" X", 1, 1, 1, 1)]
        [TestCase("X", 1, 1, 1, 1)]
        [TestCase("Y", 0, 1, 1, 1)]
        [TestCase("Y", 1, -1, 1, 1)]
        [TestCase("Y", 1, 1, 0, 1)]
        [TestCase("Y", 1, 1, 1, 0)]
        public void InvalidEntryAfterFit(string id, int width, int height, int depth, int mass)
        {
            var stands = new[] { new Stand("X", 1, 1, 1, 1), new Stand(id, width, height, depth, mass) };
            var r = Select(Pallets, 1, 1, 0, stands);
            Assert.AreEqual(Outcome.InvalidData, r.Result);
            Assert.IsNull(r.Selected);
        }

        [Test]
        public void MissingAndEmptyCataloguesDiffer()
        {
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, 0, null).Result);
            var empty = Select(Pallets, 1, 1, 0, new Stand[0]);
            Assert.AreEqual(Outcome.NoFit, empty.Result);
            Assert.IsNull(empty.Selected);
        }

        [Test]
        public void MaximumValuesDoNotWrap()
        {
            const int max = int.MaxValue;
            var stands = new[] { new Stand("X", max, max, max, long.MaxValue) };
            Assert.AreEqual(stands[0], Select(Pallets, max, max, 0, stands).Selected);
            Assert.AreEqual(Outcome.NoFit, Select(Pallets, max, 1, 1, stands).Result);
            Assert.AreEqual(Outcome.NoFit, Select(Pallets, 1, max, 1, stands).Result);
            Assert.AreEqual(Outcome.NoFit, Select(Pallets, 1, 1, max, stands).Result);
        }
    }
}
