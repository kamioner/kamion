using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.BikeUnloadOrder.Outcome;

// WORKING_VALUE
namespace Game.Tests.EditMode
{
    public class B3007Tests
    {
        private static void Verify(Feature? declared, string[] stops, (string, string)[] row,
            Outcome expected, string stop, params string[] blockers)
        {
            var result = BikeUnloadOrder.Check(declared, stops, row);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(stop, result.StopId);
            CollectionAssert.AreEqual(blockers, result.Blockers);
        }

        [Test]
        public void Boundary()
        {
            Verify(Feature.Pallets, new[] { "A", "B" }, new[] { ("1", "A"), ("x", "B"), ("2", "A") },
                Outcome.Reload, "A", "x");
        }

        [Test]
        public void LaterStop()
        {
            Verify(Feature.Pallets, new[] { "A", "B", "C", "D" }, new[] { ("1", "A"), ("z", "D"), ("2", "B"), ("a", "C"), ("3", "B"), ("y", "D") },
                Outcome.Reload, "B", "z", "a");
        }

        [Test]
        public void ClearRow()
        {
            Verify(Feature.Pallets, new[] { "A", "B", "C" }, new[] { ("1", "A"), ("2", "A"), ("3", "C") },
                Outcome.Clear, null);
        }

        [Test]
        public void MissingStop()
        {
            Verify(Feature.Pallets, new[] { "A" }, new[] { ("1", "B") },
                Outcome.NoSolution, null);
        }

        [Test]
        public void BlankId()
        {
            Verify(Feature.Pallets, new[] { "A" }, new[] { (" ", "A") },
                Outcome.InvalidInput, null);
        }

        [Test]
        public void DuplicateRack()
        {
            Verify(Feature.Pallets, new[] { "A", "B" }, new[] { ("1", "A"), ("1", "B") },
                Outcome.InvalidInput, null);
        }

        [Test]
        public void DuplicateStop()
        {
            Verify(Feature.Pallets, new[] { "A", "A" }, new[] { ("1", "A") },
                Outcome.InvalidInput, null);
        }

        [Test]
        public void UnknownDeclaration()
        {
            Verify(null, null, null,
                Outcome.Unknown, null);
        }

        [Test]
        public void NoEquipment()
        {
            Verify(Feature.None, null, null,
                Outcome.Incompatible, null);
        }

        [Test]
        public void NullRoute()
        {
            Verify(Feature.Pallets, null, null,
                Outcome.InvalidInput, null);
        }
    }
}
