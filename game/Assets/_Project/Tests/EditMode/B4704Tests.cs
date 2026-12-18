using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.KayakRackSlots;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rail and boat definitions.
    public class B4704Tests
    {
        [Test]
        public void BacktracksAndReleasesBothHoles()
        {
            var boats = new[] { new Boat("B", (1, 2)), new Boat("A", (1, 2), (4, 3)) };
            var result = Solve(Pallets | Refrigeration, 4, boats);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", 3, 4), ("B", 1, 2) }, result.Plan);
            Assert.AreEqual("B", boats[0].Id);
            Assert.AreEqual((4, 3), boats[1].Allowed[1]);
        }

        [Test]
        public void BreaksTiesByOrdinalIdThenNumericPair()
        {
            var a = new Boat("a", (3, 4), (1, 2));
            var z = new Boat("Z", (4, 3), (2, 1));
            var expected = new[] { ("Z", 1, 2), ("a", 3, 4) };
            CollectionAssert.AreEqual(expected, Solve(Pallets, 4, new[] { a, z }).Plan);
            CollectionAssert.AreEqual(expected, Solve(Pallets, 4, new[] { z, a }).Plan);
            Assert.AreEqual((4, 3), z.Allowed[0]);
        }

        [Test]
        public void NoPartialPlan()
        {
            var result = Solve(Pallets, 4, new[] { new Boat("A", (1, 2), (3, 4)), new Boat("B", (2, 3)) });
            Assert.AreEqual(Outcome.Impossible, result.Status);
            Assert.IsEmpty(result.Plan);
            Assert.AreEqual(Outcome.Impossible, Solve(Pallets, 2, new[] { new Boat("A") }).Status);
            Assert.AreEqual(Outcome.Impossible, Solve(Pallets, 3,
                new[] { new Boat("A", (1, 2)), new Boat("B", (2, 3)) }).Status);
        }

        [Test]
        public void EmptyAndMaximumRail()
        {
            var empty = Solve(Pallets, 0, new Boat[0]);
            Assert.AreEqual(Outcome.Planned, empty.Status);
            Assert.IsEmpty(empty.Plan);
            CollectionAssert.AreEqual(new[] { ("A", 1, int.MaxValue) },
                Solve(Pallets, int.MaxValue, new[] { new Boat("A", (int.MaxValue, 1)) }).Plan);
        }

        [Test]
        public void InvalidDefinitionsTakePriorityOverImpossible()
        {
            Invalid(-1, new Boat[0]);
            Invalid(2, null);
            Invalid(2, default(Boat));
            Invalid(2, new Boat("", (1, 2)));
            Invalid(2, new Boat(" ", (1, 2)));
            Invalid(2, new Boat("A", null));
            Invalid(2, new Boat("A"), new Boat("A", (1, 2)));
            Invalid(2, new Boat("A", (1, 2), (2, 1)));
            Invalid(2, new Boat("A", (1, 1)));
            Invalid(2, new Boat("A", (0, 2)));
            Invalid(2, new Boat("A", (1, 3)));
            Invalid(2, new Boat("A", (int.MinValue, int.MaxValue)));
        }

        static void Invalid(int holes, params Boat[] boats)
        {
            var result = Solve(Pallets, holes, boats);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsEmpty(result.Plan);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(None, CargoFit.Verdict.Incompatible);
            Blocked(Refrigeration, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Solve(declared, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.NotChecked, result.Status);
            Assert.IsEmpty(result.Plan);
        }
    }
}
