using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeStairTurn;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate and workshop clearances, all in mm.
    public class B5405Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CourseAcceptsExactWidthAndDiagonal()
        {
            var route = new[] {
                new Section("a", Kind.Straight, 300),
                new Section("A", Kind.SquareLanding, 500),
                new Section("exit", Kind.Straight, 301)
            };
            var result = Check(Pallets | CargoFit.Feature.LooseBulk, 300, 400, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Clear, result.Operation.Value.Status);
            Assert.AreEqual(null, result.Operation.Value.FirstObstacleId);
        }

        [Test]
        public void FirstFailureFollowsRouteAndRepeatsWithoutMutation()
        {
            var route = new[] {
                new Section("entry", Kind.Straight, 300),
                new Section("z", Kind.SquareLanding, 499),
                new Section("a", Kind.Straight, 299)
            };
            var copy = (Section[])route.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Check(Pallets, 300, 400, route).Operation.Value;
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.AreEqual("z", result.FirstObstacleId);
                for (int j = 0; j < route.Length; j++)
                    Assert.AreEqual(copy[j], route[j]);
            }
        }

        [Test]
        public void StraightOneMillimetreTooNarrow()
        {
            var route = new[] { new Section("door", Kind.Straight, 299) };
            var result = Check(Pallets, 300, 400, route).Operation.Value;
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.AreEqual("door", result.FirstObstacleId);
        }

        [Test]
        public void SquaredDifferenceOfOneAtIntLimit()
        {
            var route = new[] { new Section("top", Kind.SquareLanding, int.MaxValue) };
            Assert.AreEqual(Outcome.Blocked, Check(Pallets, 1, int.MaxValue, route).Operation.Value.Status);
            Assert.AreEqual(Outcome.Blocked, Check(Pallets, int.MaxValue, int.MaxValue, route).Operation.Value.Status);
            Assert.AreEqual(Outcome.Clear, Check(Pallets, 1, int.MaxValue - 1, route).Operation.Value.Status);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)8 | Pallets, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Gate(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, 0, 0, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(false, result.Operation.HasValue);
        }

        [Test]
        public void InvalidCrateOrMissingRoute()
        {
            var valid = new[] { new Section("s", Kind.Straight, 300) };
            Invalid(0, 400, valid);
            Invalid(300, -1, valid);
            Invalid(300, 400, null);
            Invalid(300, 400, new Section[0]);
        }

        [Test]
        public void InvalidDefinitionAfterObstacleInvalidatesCourse()
        {
            var blocked = new Section("s", Kind.Straight, 299);
            foreach (var id in new[] { null, "", " ", " x", "s" })
                Invalid(300, 400, new[] { blocked, new Section(id, Kind.SquareLanding, 500) });
            Invalid(300, 400, new[] { blocked, new Section("x", (Kind)99, 500) });
            Invalid(300, 400, new[] { blocked, new Section("x", Kind.Straight, 0) });
            Invalid(300, 400, new[] { blocked, new Section("x", Kind.SquareLanding, -1) });
        }

        private static void Invalid(int width, int length, Section[] route)
        {
            var result = Check(Pallets, width, length, route).Operation.Value;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.FirstObstacleId);
        }
    }
}
