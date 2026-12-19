using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragVolumeNest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract dimensions in mm.
    public class B9203Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesImmediatePredecessorAndPreservesOrder()
        {
            var input = new[]
            {
                new Volume("z", "F", 90, 60, 0),
                new Volume("a", "F", 70, 50, 20),
                new Volume("b", "F", 61, 40, 10),
                new Volume("c", "f", 40, 30, 5)
            };
            var original = (Volume[])input.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Pallets, input, 10, 100);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.Planned, result.Status);
                Assert.AreEqual(3, result.Stacks.Count);
                Assert.AreEqual(new[] { "z", "a" }, result.Stacks[0].Ids);
                Assert.AreEqual(80, result.Stacks[0].HeightMm);
                Assert.AreEqual(new[] { "b" }, result.Stacks[1].Ids);
                Assert.AreEqual(40, result.Stacks[1].HeightMm);
                Assert.AreEqual(new[] { "c" }, result.Stacks[2].Ids);
                Assert.AreEqual(30, result.Stacks[2].HeightMm);
                Assert.AreEqual(original, input);
            }
        }

        [Test]
        public void ExactLimitThenOneMoreMillimetre()
        {
            var stacks = Plan(Pallets, new[]
            {
                new Volume("X", "A", 50, 80, 0),
                new Volume("Y", "A", 40, 60, 20),
                new Volume("Z", "A", 30, 40, 1)
            }, 10, 100).Stacks;
            Assert.AreEqual(2, stacks.Count);
            Assert.AreEqual(new[] { "X", "Y" }, stacks[0].Ids);
            Assert.AreEqual(100, stacks[0].HeightMm);
            Assert.AreEqual(new[] { "Z" }, stacks[1].Ids);
            Assert.AreEqual(40, stacks[1].HeightMm);
        }

        [Test]
        public void DoesNotWrapHeightOrDiameter()
        {
            var stacks = Plan(Pallets, new[]
            {
                new Volume("x", "F", 10, int.MaxValue, 0),
                new Volume("y", "F", 9, 10, 1),
                new Volume("Y", "F", int.MaxValue, 5, 0)
            }, 1, int.MaxValue).Stacks;
            Assert.AreEqual(3, stacks.Count);
            Assert.AreEqual(int.MaxValue, stacks[0].HeightMm);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Plan(null, null, 0, 100);
            var missing = Plan(CargoFit.Feature.None, null, 0, 100);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.AreEqual(Outcome.CargoBlocked, missing.Status);
            Assert.IsNull(unknown.Stacks);
            Assert.IsNull(missing.Stacks);
        }

        [Test]
        public void InvalidDataHasNoPlan()
        {
            var item = new Volume("a", "F", 20, 10, 0);
            foreach (var result in new[]
            {
                Plan(Pallets, null, 1, 10),
                Plan(Pallets, new[] { item, item }, 1, 9),
                Plan(Pallets, new[] { item }, -1, 10),
                Plan(Pallets, new[] { item }, 1, 0),
                Plan(Pallets, new[] { new Volume(" ", "F", 1, 1, 0) }, 1, 10),
                Plan(Pallets, new[] { new Volume("a", null, 1, 1, 0) }, 1, 10),
                Plan(Pallets, new[] { new Volume("a", "F", 0, 1, 0) }, 1, 10),
                Plan(Pallets, new[] { new Volume("a", "F", 1, 0, 0) }, 1, 10),
                Plan(Pallets, new[] { new Volume("a", "F", 1, 1, -1) }, 1, 10),
                Plan(Pallets, new[] { new Volume("a", "F", 1, 1, 2) }, 1, 10)
            })
            {
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Stacks);
            }
        }

        [Test]
        public void OversizeDoesNotReturnPartialPlan()
        {
            var result = Plan(Pallets, new[]
            {
                new Volume("a", "A", 30, 10, 0),
                new Volume("b", "B", 20, 11, 0)
            }, 1, 10);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Stacks);
        }
    }
}
