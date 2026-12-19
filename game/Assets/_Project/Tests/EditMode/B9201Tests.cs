using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CragRouteKit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional route and stock counts.
    public sealed class B9201Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByBothIdsAndLeavesInputsIntact()
        {
            var recipe = new[] { new Item("r", "x", 2), new Item("r", "y", 4),
                new Item("b", "x", 1), new Item("r", "x", 1) };
            var stock = new[] { new Item("r", "x", 8), new Item("b", "x", 4),
                new Item("r", "y", 12) };
            var originalRecipe = (Item[])recipe.Clone();
            var originalStock = (Item[])stock.Clone();
            var first = Evaluate(Pallets, recipe, stock);
            var second = Evaluate(Pallets, recipe, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(Outcome.Ready, first.Status);
            Assert.AreEqual(2L, first.Plan.Copies);
            Assert.AreEqual(new[] { new Item("r", "x", 1) }, first.Plan.Missing);
            Assert.AreEqual(first.Plan.Copies, second.Plan.Copies);
            Assert.AreEqual(first.Plan.Missing, second.Plan.Missing);
            Assert.AreEqual(originalRecipe, recipe);
            Assert.AreEqual(originalStock, stock);
        }

        [Test]
        public void TwoConstraintsLeaveDifferentDeficitsInOrdinalOrder()
        {
            var result = Evaluate(Pallets,
                new[] { new Item("a", "x", 3), new Item("Z", "x", 2) },
                new[] { new Item("a", "x", 7), new Item("Z", "x", 5) });
            Assert.AreEqual(2L, result.Plan.Copies);
            Assert.AreEqual(new[] { new Item("Z", "x", 1), new Item("a", "x", 2) },
                result.Plan.Missing);
        }

        [Test]
        public void AbsentStockIsInfeasible()
        {
            var result = Evaluate(Pallets, new[] { new Item("r", "z", 1), new Item("r", "a", 2) },
                new Item[0]);
            Assert.AreEqual(Outcome.InsufficientStock, result.Status);
            Assert.AreEqual(0L, result.Plan.Copies);
            Assert.AreEqual(new[] { new Item("r", "a", 2), new Item("r", "z", 1) },
                result.Plan.Missing);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(null, unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(null, incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidRowsAndOverflow()
        {
            var one = new Item("r", "x", 1);
            var valid = new[] { one };
            Invalid(null, valid);
            Invalid(valid, null);
            Invalid(new Item[0], valid);
            Invalid(new[] { default(Item) }, valid);
            Invalid(valid, new[] { new Item("r", " ", 1) });
            Invalid(new[] { new Item("r", "x", 0) }, valid);
            Invalid(valid, new[] { new Item("r", "x", -1) });
            Invalid(valid, new[] { one, one });
            Invalid(new[] { one, new Item("r", "x", long.MaxValue) }, valid);
        }

        private static void Invalid(Item[] recipe, Item[] stock)
        {
            var result = Evaluate(Pallets, recipe, stock);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.Plan);
        }

        [Test]
        public void MaximumCopiesStillReportsNextDeficit()
        {
            var recipe = new[] { new Item("r", "x", 1) };
            var result = Evaluate(Pallets, recipe, new[] { new Item("r", "x", long.MaxValue) });
            Assert.AreEqual(long.MaxValue, result.Plan.Copies);
            Assert.AreEqual(recipe, result.Plan.Missing);
        }
    }
}
