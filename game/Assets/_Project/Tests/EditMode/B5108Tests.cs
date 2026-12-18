using Game.Gameplay;
using NUnit.Framework;
using C = Game.Gameplay.FencingCanopy;

namespace Game.Tests.EditMode
{
    // B-5108: WORKING_VALUE
    public class B5108Tests
    {
        private static C.Result Evaluate(params (string, int?)[] route)
        {
            var check = C.Check(CargoFit.Feature.Pallets, 1000, 100,
                new[] { ("p", 900), ("P", 1200), ("q", 800) }, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Fit);
            return check.Assessment.Value;
        }

        [TestCase(2300, C.Status.Clear, 0)]
        [TestCase(2290, C.Status.TooLow, 10)]
        public void UsesTallestPallet(int clearance, C.Status state, int missing)
        {
            var result = Evaluate(("entry", clearance));
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(2300, result.RequiredMm);
            Assert.AreEqual(missing, result.MissingMm);
            Assert.AreEqual(missing == 0 ? null : "entry", result.BeamId);
        }

        [Test]
        public void UnknownStopsBeforeLowBeam()
        {
            var result = Evaluate(("z", null), ("a", 2200));
            Assert.AreEqual(C.Status.UnknownClearance, result.State);
            Assert.AreEqual("z", result.BeamId);
            Assert.IsNull(result.MissingMm);
        }

        [Test]
        public void FirstLowBeamWinsWithoutReordering()
        {
            var route = new (string, int?)[] { ("ok", 2300), ("z", 2290), ("a", 2000), ("b", null) };
            var original = route.Clone();
            var result = Evaluate(route);
            Assert.AreEqual(C.Status.TooLow, result.State);
            Assert.AreEqual("z", result.BeamId);
            Assert.AreEqual(10, result.MissingMm);
            Assert.AreEqual(original, route);
        }

        [TestCase(0, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 0, 0)]
        [TestCase(int.MaxValue, 0, 1)]
        public void RejectsDimensions(int platform, int margin, int height)
        {
            var result = C.Check(CargoFit.Feature.Pallets, platform, margin,
                new[] { ("p", height) }, new[] { ("a", (int?)2300) }).Assessment.Value;
            Assert.AreEqual(C.Status.InvalidData, result.State);
            Assert.IsNull(result.RequiredMm);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.AreEqual(C.Status.InvalidData, Evaluate(("a", null), ("a", 1)).State);
            Assert.AreEqual(C.Status.InvalidData, Evaluate((" ", 2300)).State);
            Assert.AreEqual(C.Status.InvalidData, Evaluate(("a", -1)).State);
            Assert.AreEqual(C.Status.InvalidData, Evaluate().State);
            var duplicate = C.Check(CargoFit.Feature.Pallets, 1, 0,
                new[] { ("p", 1), ("p", 2) }, new[] { ("a", (int?)5) });
            Assert.AreEqual(C.Status.InvalidData, duplicate.Assessment.Value.State);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void CargoRefusalHasNoAssessment(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var check = C.Check(declared, 1000, 100, new[] { ("p", 1200) }, new[] { ("a", (int?)2300) });
            Assert.AreEqual(expected, check.Fit);
            Assert.IsFalse(check.Assessment.HasValue);
        }
    }
}
