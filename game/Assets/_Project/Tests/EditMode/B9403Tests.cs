using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressChaseFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public class B9403Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExactAfterQuarterTurnOnly()
        {
            var frames = new[] { new Chase("R", 24, 14) };
            var denied = Select(Pallets, 10, 20, 2, false, frames);
            Assert.AreEqual(Outcome.NoFit, denied.Status);
            Assert.IsFalse(denied.Selection.HasValue);
            var fit = Select(Pallets, 10, 20, 2, true, frames);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit.Cargo);
            Assert.AreEqual(Outcome.Fit, fit.Status);
            Assert.AreEqual("R", fit.Selection.Value.ChaseId);
            Assert.IsTrue(fit.Selection.Value.Rotated);
            Assert.AreEqual(0L, fit.Selection.Value.FreeAreaMm2);
        }

        [Test]
        public void SmallerAreaWinsEvenWithRotation()
        {
            var frames = new[] { new Chase("A", 15, 24), new Chase("B", 25, 14),
                new Chase("C", 23, 14) };
            var plan = Select(Pallets, 10, 20, 2, true, frames).Selection.Value;
            Assert.AreEqual("B", plan.ChaseId);
            Assert.AreEqual(14L, plan.FreeAreaMm2);
            Assert.IsTrue(plan.Rotated);
        }

        [Test]
        public void TiesPreferStraightThenOrdinalRegardlessOfOrder()
        {
            var frames = new[] { new Chase("a", 10, 20), new Chase("A", 20, 10),
                new Chase("Z", 10, 20) };
            var first = Select(Pallets, 10, 20, 0, true, frames);
            Assert.AreEqual("Z", first.Selection.Value.ChaseId);
            Assert.IsFalse(first.Selection.Value.Rotated);
            Assert.AreEqual(first, Select(Pallets, 10, 20, 0, true, frames));
            Assert.AreEqual("a", frames[0].Id);
            Assert.AreEqual("A", frames[1].Id);
            Assert.AreEqual("Z", frames[2].Id);
            System.Array.Reverse(frames);
            Assert.AreEqual(first, Select(Pallets, 10, 20, 0, true, frames));
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            var unknown = Select(null, 0, 0, -1, false, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.IsFalse(unknown.Selection.HasValue);
            var blocked = Select(CargoFit.Feature.LooseBulk, 0, 0, -1, false, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Cargo);
            Assert.AreEqual(Outcome.CargoBlocked, blocked.Status);
            Assert.IsFalse(blocked.Selection.HasValue);
        }

        [Test]
        public void InvalidInputCannotLeavePartialPlan()
        {
            var good = new Chase("R", 10, 20);
            foreach (var bad in new[] { good, default(Chase), new Chase(" ", 1, 1),
                new Chase("X", 0, 20), new Chase("Y", 10, -1) })
            {
                var result = Select(Pallets, 10, 20, 0, true, new[] { good, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsFalse(result.Selection.HasValue);
            }
            var empty = System.Array.Empty<Chase>();
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, 0, true, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, 0, true, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, -1, 0, true, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 1, 1, -1, true, empty).Status);
            Assert.AreEqual(Outcome.NoFit, Select(Pallets, 1, 1, 0, true, empty).Status);
        }

        [Test]
        public void ExtremeDimensionsDoNotWrap()
        {
            const int max = int.MaxValue;
            var frames = new[] { new Chase("R", max, max) };
            var huge = Select(Pallets, max, max, max, true, frames);
            Assert.AreEqual(Outcome.NoFit, huge.Status);
            Assert.IsFalse(huge.Selection.HasValue);
            var fit = Select(Pallets, 1, 1, 0, true, frames).Selection.Value;
            Assert.AreEqual(4611686014132420608L, fit.FreeAreaMm2);
            Assert.IsFalse(fit.Rotated);
        }
    }
}
