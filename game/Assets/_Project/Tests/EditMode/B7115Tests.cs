using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileBalance;

namespace Game.Tests.EditMode
{
    public class B7115Tests
    {
        // WORKING_VALUE: all fixture IDs, quantities and prices.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Pieces[] Recipe = { new Pieces("bok", 2), new Pieces("L", 1) };

        static Order Sample(params Pieces[] accepted) => new Order("z", 3, 125, Recipe, accepted);

        [Test]
        public void PartialReceiptsAreScopedToOrderAndRepeatable()
        {
            var receipts = new[] { new Pieces("bok", 2), new Pieces("L", 2), new Pieces("bok", 3) };
            var orders = new[] { Sample(receipts), new Order("a", 1, 50, Recipe, Recipe) };
            var first = Calculate(Pallets | CargoFit.Feature.LooseBulk, orders);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(2, first.Results.Count);
            var row = first.Results[0];
            Assert.AreEqual("z", row.OrderId);
            Assert.AreEqual(2, row.Sets);
            Assert.AreEqual(250, row.ValueGrosze);
            CollectionAssert.AreEqual(new[] { new Pieces("L", 0), new Pieces("bok", 1) }, row.Remaining);
            Assert.AreEqual("a", first.Results[1].OrderId);
            Assert.AreEqual(50, first.Results[1].ValueGrosze);
            var again = Calculate(Pallets, orders).Results[0];
            Assert.AreEqual(row.Sets, again.Sets);
            Assert.AreEqual(row.ValueGrosze, again.ValueGrosze);
            CollectionAssert.AreEqual(row.Remaining, again.Remaining);
            CollectionAssert.AreEqual(new[] { new Pieces("bok", 2), new Pieces("L", 2), new Pieces("bok", 3) }, receipts);
            Assert.AreEqual("bok", Recipe[0].TileId);
            Assert.AreEqual("z", orders[0].Id);
        }

        [Test]
        public void MissingComponentLeavesAllPieces()
        {
            var row = Calculate(Pallets, new[] { Sample(new Pieces("bok", 8)) }).Results[0];
            Assert.AreEqual(0, row.Sets);
            Assert.AreEqual(0, row.ValueGrosze);
            CollectionAssert.AreEqual(new[] { new Pieces("L", 0), new Pieces("bok", 8) }, row.Remaining);
        }

        [Test]
        public void FourthSetRemainsUnbilled()
        {
            var row = Calculate(Pallets, new[] { Sample(new Pieces("bok", 8), new Pieces("L", 4)) }).Results[0];
            Assert.AreEqual(3, row.Sets);
            Assert.AreEqual(375, row.ValueGrosze);
            CollectionAssert.AreEqual(new[] { new Pieces("L", 1), new Pieces("bok", 2) }, row.Remaining);
        }

        [Test]
        public void CargoGatePrecedesOrderValidation()
        {
            var unknown = Calculate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Results);
            var incompatible = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Results);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Calculate((CargoFit.Feature)128, null).Status);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReceipts()
        {
            void Invalid(params Order[] orders) =>
                Assert.Catch<ArgumentException>(() => Calculate(Pallets, orders));

            Invalid(null);
            Invalid((Order)null);
            Invalid(Sample(), Sample());
            Invalid(new Order(" ", 1, 1, Recipe, Recipe));
            Invalid(new Order("a", 0, 1, Recipe, Recipe));
            Invalid(new Order("a", 1, -1, Recipe, Recipe));
            Invalid(new Order("a", 1, 1, null, Recipe));
            Invalid(new Order("a", 1, 1, Array.Empty<Pieces>(), Recipe));
            Invalid(new Order("a", 1, 1, new[] { Recipe[0], Recipe[0] }, Recipe));
            Invalid(new Order("a", 1, 1, new[] { new Pieces("L", 0) }, Recipe));
            Invalid(new Order("a", 1, 1, new[] { new Pieces(null, 1) }, Recipe));
            Invalid(Sample(null));
            Invalid(Sample(new Pieces("l", 1)));
            Invalid(Sample(new Pieces("L", -1)));
            Invalid(Sample(new Pieces(" ", 1)));
        }

        [Test]
        public void ChecksReceiptAndPriceOverflowAfterApplyingCap()
        {
            var huge = new Pieces("L", long.MaxValue);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { Sample(huge, Recipe[1]) }));
            Order Limit(long sets) => new Order("a", sets, long.MaxValue, new[] { Recipe[1] }, new[] { huge });
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { Limit(2) }));
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, new[] { Limit(1) }).Results[0].ValueGrosze);
        }
    }
}
