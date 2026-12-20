using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReliefMapSpacer;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional plate and crate dimensions in mm.
    public class B8804Tests
    {
        const CargoFit.Feature Accepted = CargoFit.Feature.Pallets;
        readonly (string, int, int)[] plates = { ("p", 3, 5), ("q", 4, 6), ("r", 2, 8) };
        readonly (string, int)[] frames = { ("a", 8), ("H", 10), ("Z", 8), ("S", 6) };

        [Test]
        public void MinimumReusableFramesAndExactFit()
        {
            var result = Plan(Accepted, plates, frames, 2, 35);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Fits, result.Status);
            Assert.AreEqual(35L, result.HeightMm);
            Assert.AreEqual(new[] { "Z", "Z", "H" }, result.FrameIds);
        }

        [Test]
        public void LidFrameTakesTheLastTenMillimetres()
        {
            var result = Plan(Accepted, plates, frames, 2, 34);
            Assert.AreEqual(Outcome.InsufficientSpace, result.Status);
            Assert.AreEqual(35L, result.HeightMm);
            Assert.AreEqual("H", result.FrameIds[2]);
        }

        [Test]
        public void MissingSizeHasNoPartialPlan()
        {
            var result = Plan(Accepted, plates, frames, 3, 100);
            Assert.AreEqual(Outcome.MissingSize, result.Status);
            Assert.AreEqual(null, result.HeightMm);
            Assert.AreEqual(0, result.FrameIds.Count);
            Assert.AreEqual(Outcome.MissingSize, Plan(Accepted, plates, new (string, int)[0], 0, 100).Status);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Plan(null, null, null, -1, 0);
            var denied = Plan(CargoFit.Feature.None, null, null, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Verdict);
            Assert.AreEqual(Outcome.NotEvaluated, denied.Status);
        }

        [Test]
        public void RejectsInvalidInputBeforeSelection()
        {
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, null, frames, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, plates, null, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, plates, frames, -1, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, plates, frames, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, new[] { plates[0], plates[0] }, frames, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, plates, new[] { ("x", 1), ("x", 2) }, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, new[] { (" ", 1, 1) }, frames, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, new[] { ("p", 1, -1) }, frames, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, new[] { ("p", 0, 1) }, frames, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Accepted, plates, new[] { ("x", 0) }, 0, 10).Status);
        }

        [Test]
        public void WideArithmetic()
        {
            const int max = int.MaxValue;
            var stack = new[] { ("p", max, max) };
            var sizes = new[] { ("x", max) };
            Assert.AreEqual(Outcome.MissingSize, Plan(Accepted, stack, sizes, 1, max).Status);
            var result = Plan(Accepted, stack, sizes, 0, max);
            Assert.AreEqual(2L * max, result.HeightMm);
            Assert.AreEqual(Outcome.InsufficientSpace, result.Status);
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var original = Plan(Accepted, plates, frames, 2, 35);
            var repeated = Plan(Accepted, plates, frames, 2, 35);
            Assert.AreEqual(original.FrameIds, repeated.FrameIds);
            Assert.AreEqual(original.HeightMm, repeated.HeightMm);
            Assert.AreEqual(new[] { ("a", 8), ("H", 10), ("Z", 8), ("S", 6) }, frames);
            Assert.AreEqual(new[] { ("p", 3, 5), ("q", 4, 6), ("r", 2, 8) }, plates);
        }
    }
}
