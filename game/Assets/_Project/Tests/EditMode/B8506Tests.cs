using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RailExpoDoor;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional crate and openings in mm.
    public class B8506Tests
    {
        private static readonly Orientation[] Options =
            { new Orientation("a", true), new Orientation("Z", false) };

        private static Opening Door(string id, int width, int height = 900) =>
            new Opening(id, width, height, new[] { "a", "Z" });

        private static Result Run(params Opening[] route) =>
            Check(Feature.Pallets, 600, 500, 700, 10, Options, route).Passage.Value;

        [Test]
        public void BestMinimumAcrossRoute()
        {
            var result = Run(Door("z", 650), Door("b", 900, 810));
            Assert.AreEqual(Outcome.Passed, result.Status);
            Assert.AreEqual("a", result.OrientationId);
            Assert.AreEqual(90, result.ReserveMm);
            Assert.IsNull(result.BlockedAt);
        }

        [Test]
        public void SeparatePassesRequireTurnTogether()
        {
            var first = Door("start", 520);
            var second = new Opening("z", 620, 720, new[] { "Z" });
            Assert.AreEqual("a", Run(first).OrientationId);
            Assert.AreEqual("Z", Run(second).OrientationId);
            var result = Run(first, second, Door("a", 100));
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.AreEqual("z", result.BlockedAt);
            Assert.IsNull(result.OrientationId);
            Assert.IsNull(result.ReserveMm);
        }

        [Test]
        public void ClearanceOnBothSidesOfEachAxis()
        {
            Assert.AreEqual(0, Run(Door("x", 520, 720)).ReserveMm);
            Assert.AreEqual(Outcome.Blocked, Run(Door("x", 519, 720)).Status);
            Assert.AreEqual(Outcome.Blocked, Run(Door("x", 520, 719)).Status);
            Assert.AreEqual(Outcome.Blocked, Check(Feature.Pallets, 1, 1, 1, int.MaxValue,
                Options, new[] { Door("x", int.MaxValue, int.MaxValue) }).Passage.Value.Status);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesInputs()
        {
            var route = new[] { Door("z", 800, 730), Door("b", 640) };
            var first = Run(route);
            Assert.AreEqual("Z", first.OrientationId);
            Assert.AreEqual(10, first.ReserveMm);
            Assert.AreEqual(first, Run(route));
            Assert.AreEqual("z", route[0].Id);
            Assert.AreEqual("a", route[0].AllowedIds[0]);
            Assert.AreEqual("a", Options[0].Id);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            var route = new[] { Door("x", 800) };
            Assert.AreEqual(Outcome.Invalid, Run().Status);
            Assert.AreEqual(Outcome.Invalid, Run(Door(" ", 800)).Status);
            Assert.AreEqual(Outcome.Invalid, Run(Door("x", 1), Door("x", 800)).Status);
            Assert.AreEqual(Outcome.Invalid, Run(Door("x", 0)).Status);
            Assert.AreEqual(Outcome.Invalid, Run(new Opening("x", 800, 900, new[] { "A" })).Status);
            Assert.AreEqual(Outcome.Invalid, Run(new Opening("x", 800, 900, new[] { "a", "a" })).Status);
            Assert.AreEqual(Outcome.Invalid, Check(Feature.Pallets, 1, 1, 1, -1, Options, route).Passage.Value.Status);
            Assert.AreEqual(Outcome.Invalid, Check(Feature.Pallets, 1, 1, 1, 0,
                new[] { Options[0], new Orientation("a", false) }, route).Passage.Value.Status);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Check(null, 0, 0, 0, 0, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Passage);
            var missing = Check(Feature.None, 0, 0, 0, 0, null, null);
            Assert.AreEqual(Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Passage);
            Assert.AreEqual(Verdict.Compatible, Check(Feature.Pallets | Feature.LooseBulk,
                1, 1, 1, 0, Options, new[] { Door("x", 1, 1) }).Verdict);
        }
    }
}
