using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenRoomSets;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic linen quantities and orders.
    public sealed class B3701Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Pieces[] Recipe() => new[] { new Pieces("sheet", 1), new Pieces("case", 2) };

        [Test]
        public void CapsAtOrderAndLeavesInputsIntact()
        {
            var recipe = Recipe();
            var stock = new[] { new Pieces("sheet", 6), new Pieces("case", 10) };
            var r = Check(Pallets | CargoFit.Feature.Refrigeration, 4, recipe, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Ready, r.Status);
            Assert.AreEqual(4L, r.CompleteSets);
            Assert.AreEqual(0, r.Shortages.Count);
            CollectionAssert.AreEqual(Recipe(), recipe);
            CollectionAssert.AreEqual(new[] { new Pieces("sheet", 6), new Pieces("case", 10) }, stock);
        }

        [Test]
        public void ReportsFullOrderDeficitsInOrdinalOrder()
        {
            var r = Check(Pallets, 5, Recipe(), new[] { new Pieces("sheet", 3), new Pieces("case", 5) });
            Assert.AreEqual(Outcome.InsufficientStock, r.Status);
            Assert.AreEqual(2L, r.CompleteSets);
            CollectionAssert.AreEqual(new[] { new Pieces("case", 5), new Pieces("sheet", 2) }, r.Shortages);
        }

        [Test]
        public void ExtraCasesCannotReplaceMissingSheet()
        {
            var r = Check(Pallets, 3, Recipe(), new[] { new Pieces("case", 99), new Pieces("Sheet", 3) });
            Assert.AreEqual(Outcome.InsufficientStock, r.Status);
            Assert.AreEqual(0L, r.CompleteSets);
            CollectionAssert.AreEqual(new[] { new Pieces("sheet", 3) }, r.Shortages);
        }

        [Test]
        public void EmptyStockAndZeroBalanceAreValid()
        {
            var empty = Check(Pallets, 1, Recipe(), new Pieces[0]);
            Assert.AreEqual(Outcome.InsufficientStock, empty.Status);
            CollectionAssert.AreEqual(new[] { new Pieces("case", 2), new Pieces("sheet", 1) }, empty.Shortages);
            Assert.AreEqual(Outcome.InsufficientStock, Check(Pallets, 1, Recipe(), new[] { new Pieces("case", 0) }).Status);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Check(null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Check((CargoFit.Feature)128, 1, Recipe(), Recipe()).Fit);
            var blocked = Check(CargoFit.Feature.None, 1, Recipe(), Recipe());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, blocked.Status);
            Assert.AreEqual(0L, blocked.CompleteSets);
            Assert.AreEqual(0, blocked.Shortages.Count);
        }

        [Test]
        public void ChecksProductBoundaryWithoutWrapping()
        {
            var unit = new[] { new Pieces("sheet", 1) };
            var max = new[] { new Pieces("sheet", long.MaxValue) };
            var exact = Check(Pallets, long.MaxValue, unit, max);
            Assert.AreEqual(Outcome.Ready, exact.Status);
            Assert.AreEqual(long.MaxValue, exact.CompleteSets);
            var overflow = Check(Pallets, long.MaxValue, Recipe(), unit);
            Assert.AreEqual(Outcome.InvalidData, overflow.Status);
            Assert.AreEqual(0, overflow.Shortages.Count);
        }

        [Test]
        public void RejectsInvalidOrderAndMissingInputs()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 0, Recipe(), Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, -1, Recipe(), Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, null, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, new Pieces[0], Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, Recipe(), null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndBalances()
        {
            var duplicate = new[] { new Pieces("x", 1), new Pieces("x", 2) };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, duplicate, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, Recipe(), duplicate).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, new[] { default(Pieces) }, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, new[] { new Pieces("", 1) }, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, Recipe(), new[] { new Pieces(" ", 1) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, new[] { new Pieces("x", 0) }, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, new[] { new Pieces("x", -1) }, Recipe()).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, 1, Recipe(), new[] { new Pieces("x", -1) }).Status);
        }
    }
}
