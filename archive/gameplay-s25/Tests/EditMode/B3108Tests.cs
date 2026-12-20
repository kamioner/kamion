using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IceCreamDoorBudget;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times, limits and door identifiers.
    public class B3108Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void DeclarationGatesCalculation()
        {
            var doors = new[] { new Opening("A", 0, 10), new Opening("B", 0, 10) };
            Assert.AreEqual((Outcome.Unknown, 0L, 0L), Calculate(null, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Unknown, 0L, 0L), Calculate((Feature)8, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L), Calculate(Feature.None, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L), Calculate(Feature.Pallets, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L), Calculate(Feature.Refrigeration, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Success, 10L, 6L), Calculate(Both, 0, 10, 4, doors));
            Assert.AreEqual((Outcome.Unknown, 0L, 0L), Calculate(null, 2, 1, -1, null));
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L), Calculate(Feature.None, 2, 1, -1, null));
        }

        [Test]
        public void ClipsMergesAndPreservesInput()
        {
            var doors = new[]
            {
                new Opening("B", 30, 45), new Opening("A", 5, 15),
                new Opening("B", 12, 20), new Opening("A", 13, 14),
                new Opening("A", 20, 22)
            };
            var original = (Opening[])doors.Clone();
            Assert.AreEqual((Outcome.Success, 22L, 2L), Calculate(Both, 10, 40, 20, doors));
            Assert.AreEqual((Outcome.Success, 22L, 0L), Calculate(Both, 10, 40, 22, doors));
            Assert.AreEqual((Outcome.Success, 22L, 0L), Calculate(Both, 10, 40, 23, doors));
            CollectionAssert.AreEqual(original, doors);
            var full = new[] { new Opening("A", int.MinValue, int.MaxValue) };
            Assert.AreEqual((Outcome.Success, 4294967295L, 4294967295L),
                Calculate(Both, int.MinValue, int.MaxValue, 0, full));
        }

        [Test]
        public void DistinguishesInvalidInputFromEmptyIntersection()
        {
            var empty = new Opening[0];
            var invalid = (Outcome.InvalidInput, 0L, 0L);
            Assert.AreEqual(invalid, Calculate(Both, 0, 10, 0, null));
            Assert.AreEqual(invalid, Calculate(Both, 10, 0, 0, empty));
            Assert.AreEqual(invalid, Calculate(Both, 0, 10, -1, empty));
            Assert.AreEqual(invalid, Calculate(Both, 0, 10, 0, new[] { new Opening(" ", 1, 2) }));
            Assert.AreEqual(invalid, Calculate(Both, 0, 10, 0, new[] { new Opening("A", 14, 12) }));
            Assert.AreEqual((Outcome.NoSolution, 0L, 0L), Calculate(Both, 0, 10, 0, empty));
            var outside = new[] { new Opening("A", -1, 0), new Opening("B", 10, 11), new Opening("A", 4, 4) };
            Assert.AreEqual((Outcome.NoSolution, 0L, 0L), Calculate(Both, 0, 10, 0, outside));
        }
    }
}
