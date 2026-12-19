using System;
using Game.Gameplay;
using NUnit.Framework;
using Batch = Game.Gameplay.DairyHaulPick.Batch;
using Pick = Game.Gameplay.DairyHaulPick;

namespace Game.Tests.EditMode
{
    // Fictional dairy haul carton counts and minutes (WORKING_VALUE).
    public sealed class B8701Tests
    {
        private const CargoFit.Feature Required =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        private const string Product = "jogurt-400";

        private static Batch[] TypicalStock() => new[]
        {
            new Batch("lot-c", Product, 4, 780),
            new Batch("lot-a", Product, 3, 750),
            new Batch("lot-b", Product, 5, 750),
            new Batch("lot-x", Product, 8, 720),
            new Batch("lot-s", "smietana-18", 20, 740),
            new Batch("lot-z", Product, 0, 800)
        };

        [Test]
        public void TypicalPickTakesShortestRemainingExpiryThenOrdinalId()
        {
            var stock = TypicalStock();
            var result = Pick.Pick(Required, Product, 10, 720, stock);

            Assert.AreEqual(Pick.Outcome.Complete, result.Status);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.IsNotNull(result.Output);
            Assert.AreEqual(Product, result.Output.ProductId);
            Assert.AreEqual(10, result.Output.RequestedCartons);
            Assert.AreEqual(10, result.Output.PickedCartons);
            Assert.AreEqual(0, result.Output.Shortage);
            Assert.AreEqual(3, result.Output.Picks.Count);
            Assert.AreEqual("lot-a", result.Output.Picks[0].BatchId);
            Assert.AreEqual(3, result.Output.Picks[0].Cartons);
            Assert.AreEqual(750L, result.Output.Picks[0].ExpiryMinute);
            Assert.AreEqual(30L, result.Output.Picks[0].RemainingMinutes);
            Assert.AreEqual("lot-b", result.Output.Picks[1].BatchId);
            Assert.AreEqual(5, result.Output.Picks[1].Cartons);
            Assert.AreEqual(30L, result.Output.Picks[1].RemainingMinutes);
            Assert.AreEqual("lot-c", result.Output.Picks[2].BatchId);
            Assert.AreEqual(2, result.Output.Picks[2].Cartons);
            Assert.AreEqual(780L, result.Output.Picks[2].ExpiryMinute);
            Assert.AreEqual(60L, result.Output.Picks[2].RemainingMinutes);
        }

        [Test]
        public void BatchExpiringAtPickupStaysInWarehouse()
        {
            var stock = new[] { new Batch("lot-x", Product, 8, 720) };

            var atExpiry = Pick.Pick(Required, Product, 8, 720, stock);
            Assert.AreEqual(Pick.Outcome.Shortage, atExpiry.Status);
            Assert.AreEqual(0, atExpiry.Output.PickedCartons);
            Assert.AreEqual(8, atExpiry.Output.Shortage);
            Assert.AreEqual(0, atExpiry.Output.Picks.Count);

            var beforeExpiry = Pick.Pick(Required, Product, 8, 719, stock);
            Assert.AreEqual(Pick.Outcome.Complete, beforeExpiry.Status);
            Assert.AreEqual(8, beforeExpiry.Output.PickedCartons);
            Assert.AreEqual(0, beforeExpiry.Output.Shortage);
            Assert.AreEqual(1, beforeExpiry.Output.Picks.Count);
            Assert.AreEqual("lot-x", beforeExpiry.Output.Picks[0].BatchId);
            Assert.AreEqual(1L, beforeExpiry.Output.Picks[0].RemainingMinutes);
        }

        [Test]
        public void PartialShortageKeepsFefoPicksAndZeroRequestIsComplete()
        {
            var stock = TypicalStock();
            var partial = Pick.Pick(Required, Product, 20, 720, stock);
            Assert.AreEqual(Pick.Outcome.Shortage, partial.Status);
            Assert.AreEqual(12, partial.Output.PickedCartons);
            Assert.AreEqual(8, partial.Output.Shortage);
            Assert.AreEqual(3, partial.Output.Picks.Count);
            Assert.AreEqual("lot-a", partial.Output.Picks[0].BatchId);
            Assert.AreEqual("lot-b", partial.Output.Picks[1].BatchId);
            Assert.AreEqual("lot-c", partial.Output.Picks[2].BatchId);
            Assert.AreEqual(4, partial.Output.Picks[2].Cartons);

            var zero = Pick.Pick(Required, Product, 0, 720, stock);
            Assert.AreEqual(Pick.Outcome.Complete, zero.Status);
            Assert.AreEqual(0, zero.Output.PickedCartons);
            Assert.AreEqual(0, zero.Output.Shortage);
            Assert.AreEqual(0, zero.Output.Picks.Count);
        }

        [Test]
        public void SameExpiryBreaksTiesByOrdinalIdAndLargeCountsDoNotOverflow()
        {
            var ties = new[]
            {
                new Batch("a", Product, 2, 900),
                new Batch("Z", Product, 2, 900)
            };
            var ordered = Pick.Pick(Required, Product, 3, 800, ties);
            Assert.AreEqual(Pick.Outcome.Complete, ordered.Status);
            Assert.AreEqual("Z", ordered.Output.Picks[0].BatchId);
            Assert.AreEqual(2, ordered.Output.Picks[0].Cartons);
            Assert.AreEqual("a", ordered.Output.Picks[1].BatchId);
            Assert.AreEqual(1, ordered.Output.Picks[1].Cartons);

            var huge = new[]
            {
                new Batch("late", Product, int.MaxValue, long.MaxValue),
                new Batch("early", Product, 1, long.MaxValue)
            };
            var filled = Pick.Pick(Required, Product, int.MaxValue, long.MaxValue - 1, huge);
            Assert.AreEqual(Pick.Outcome.Complete, filled.Status);
            Assert.AreEqual(0, filled.Output.Shortage);
            Assert.AreEqual("early", filled.Output.Picks[0].BatchId);
            Assert.AreEqual(1, filled.Output.Picks[0].Cartons);
            Assert.AreEqual("late", filled.Output.Picks[1].BatchId);
            Assert.AreEqual(int.MaxValue - 1, filled.Output.Picks[1].Cartons);
            Assert.AreEqual(1L, filled.Output.Picks[0].RemainingMinutes);
        }

        [Test]
        public void CargoFitVerdictsReturnNoResult()
        {
            var stock = TypicalStock();

            var unknownNull = Pick.Pick(null, null, -1, -1, null);
            Assert.AreEqual(Pick.Outcome.Unknown, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.Missing.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownBit = Pick.Pick((CargoFit.Feature)8, Product, 1, 720, stock);
            Assert.AreEqual(Pick.Outcome.Unknown, unknownBit.Status);
            Assert.IsNull(unknownBit.Output);

            var none = Pick.Pick(CargoFit.Feature.None, Product, 1, 720, stock);
            Assert.AreEqual(Pick.Outcome.Incompatible, none.Status);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration }, none.Missing);
            Assert.IsNull(none.Output);

            var onlyPallets = Pick.Pick(CargoFit.Feature.Pallets, Product, 1, 720, stock);
            Assert.AreEqual(Pick.Outcome.Incompatible, onlyPallets.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Refrigeration }, onlyPallets.Missing);
            Assert.IsNull(onlyPallets.Output);

            var onlyRefrig = Pick.Pick(CargoFit.Feature.Refrigeration, Product, 1, 720, stock);
            Assert.AreEqual(Pick.Outcome.Incompatible, onlyRefrig.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, onlyRefrig.Missing);
            Assert.IsNull(onlyRefrig.Output);

            var extra = Pick.Pick(Required | CargoFit.Feature.LooseBulk, Product, 10, 720, stock);
            Assert.AreEqual(Pick.Outcome.Complete, extra.Status);
            Assert.AreEqual(0, extra.Output.Shortage);
        }

        [Test]
        public void RejectsInvalidDataAndAllowsOrdinalDistinctIds()
        {
            var valid = new[] { new Batch("lot-a", Product, 3, 750) };

            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, " ", 1, 720, valid));
            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, " jogurt-400", 1, 720, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick.Pick(Required, Product, -1, 720, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick.Pick(Required, Product, 1, -1, valid));
            Assert.Throws<ArgumentNullException>(() => Pick.Pick(Required, Product, 1, 720, null));
            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch("lot-a", Product, 3, 750), new Batch("lot-a", Product, 1, 760) }));
            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch(" ", Product, 1, 750) }));
            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch("lot-a ", Product, 1, 750) }));
            Assert.Throws<ArgumentException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch("lot-a", "", 1, 750) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch("lot-a", Product, -1, 750) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick.Pick(Required, Product, 1, 720,
                new[] { new Batch("lot-a", Product, 1, -1) }));

            var distinct = Pick.Pick(Required, Product, 1, 720, new[]
            {
                new Batch("lot-a", Product, 1, 750),
                new Batch("Lot-a", Product, 1, 740)
            });
            Assert.AreEqual(Pick.Outcome.Complete, distinct.Status);
            Assert.AreEqual("Lot-a", distinct.Output.Picks[0].BatchId);
        }

        [Test]
        public void RepeatabilityDoesNotMutateInput()
        {
            var stock = TypicalStock();
            var snapshot = (Batch[])stock.Clone();

            var first = Pick.Pick(Required, Product, 10, 720, stock);
            var second = Pick.Pick(Required, Product, 10, 720, stock);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.PickedCartons, second.Output.PickedCartons);
            Assert.AreEqual(first.Output.Shortage, second.Output.Shortage);
            Assert.AreEqual(first.Output.Picks.Count, second.Output.Picks.Count);
            for (int i = 0; i < first.Output.Picks.Count; i++)
            {
                Assert.AreEqual(first.Output.Picks[i].BatchId, second.Output.Picks[i].BatchId);
                Assert.AreEqual(first.Output.Picks[i].Cartons, second.Output.Picks[i].Cartons);
                Assert.AreEqual(first.Output.Picks[i].ExpiryMinute, second.Output.Picks[i].ExpiryMinute);
                Assert.AreEqual(first.Output.Picks[i].RemainingMinutes, second.Output.Picks[i].RemainingMinutes);
            }
            CollectionAssert.AreEqual(snapshot, stock);
            Assert.AreEqual("lot-c", stock[0].Id);
            Assert.AreEqual(4, stock[0].Cartons);
        }
    }
}
