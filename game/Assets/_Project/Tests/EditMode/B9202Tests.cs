using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CragCratePick;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne zamówienia jednej hali.
    public class B9202Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExactPairBeatsOversizedSingle()
        {
            var result = Select(Pallets, 10, new[] { new Crate("X", 11), new Crate("B", 6), new Crate("A", 4) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            CollectionAssert.AreEqual(new[] { "A", "B" }, result.Ids);
            Assert.AreEqual(10, result.Total);
            Assert.AreEqual(0, result.Surplus);
        }

        [Test]
        public void FewerCratesWinAtEqualSurplus()
        {
            var result = Select(Pallets, 9, new[] { new Crate("A", 5), new Crate("B", 5), new Crate("Z", 10) });
            CollectionAssert.AreEqual(new[] { "Z" }, result.Ids);
            Assert.AreEqual(1, result.Surplus);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesInput()
        {
            var crates = new[] { new Crate("a", 6), new Crate("Z", 6), new Crate("A", 4) };
            var original = (Crate[])crates.Clone();
            var expected = new[] { "A", "Z" };
            CollectionAssert.AreEqual(expected, Select(Pallets, 10, crates).Ids);
            CollectionAssert.AreEqual(expected, Select(Pallets, 10, crates).Ids);
            CollectionAssert.AreEqual(original, crates);
            System.Array.Reverse(crates);
            CollectionAssert.AreEqual(expected, Select(Pallets, 10, crates).Ids);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Select(null, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsEmpty(unknown.Ids);
            var incompatible = Select(CargoFit.Feature.None, 1, new[] { new Crate("A", 1) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsEmpty(incompatible.Ids);
        }

        [Test]
        public void RejectsMalformedOrdersAndDefinitions()
        {
            var a = new Crate("A", 1);
            Assert.AreEqual(Outcome.Invalid, Select(Pallets, 1, null).Status);
            Assert.AreEqual(Outcome.Invalid, Select(Pallets, 0, new[] { a }).Status);
            Assert.AreEqual(Outcome.Invalid, Select(Pallets, 1, new[] { a, a }).Status);
            Assert.AreEqual(Outcome.Invalid, Select(Pallets, 1, new[] { new Crate(" ", 1) }).Status);
            Assert.AreEqual(Outcome.Invalid, Select(Pallets, 1, new[] { new Crate("B", 0) }).Status);
        }

        [Test]
        public void InsufficientStockHasNoPlan()
        {
            var result = Select(Pallets, 8, new[] { new Crate("A", 4) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsEmpty(result.Ids);
        }

        [Test]
        public void TotalCanExceedIntRange()
        {
            var result = Select(Pallets, int.MaxValue, new[] { new Crate("A", int.MaxValue - 1), new Crate("B", 2) });
            Assert.AreEqual(2147483648L, result.Total);
            Assert.AreEqual(1, result.Surplus);
        }
    }
}
