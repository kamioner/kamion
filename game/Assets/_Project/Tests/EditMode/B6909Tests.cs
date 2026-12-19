using System;
using Game.Gameplay;
using NUnit.Framework;
using Lot = Game.Gameplay.FlaxOilLots.Lot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stock and continuous simulation minutes.
    public class B6909Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SplitsByExpiryThenOrdinalWithoutChangingStock()
        {
            var stock = new[] { new Lot("a", 6, 1502), new Lot("A", 9, 1503),
                new Lot("Z", 2, 1502), new Lot("x", 1, 1501) };
            var original = (Lot[])stock.Clone();
            var expected = new[] { stock[3], stock[2], new Lot("a", 2, 1502) };
            var first = FlaxOilLots.Reserve(Pallets | CargoFit.Feature.Refrigeration, stock, 5, 1500);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(0L, first.Reservation.MissingCartons);
            CollectionAssert.AreEqual(expected, first.Reservation.Reserved);
            CollectionAssert.AreEqual(original, stock);
            Array.Reverse(stock);
            CollectionAssert.AreEqual(expected, FlaxOilLots.Reserve(Pallets, stock, 5, 1500).Reservation.Reserved);
        }

        [Test]
        public void ShortageExcludesExpiredAndReleasesAllCartons()
        {
            var stock = new[] { new Lot("before", 7, 1499), new Lot("equal", 7, 1500),
                new Lot("empty", 0, 1501), new Lot("after", 3, 1501) };
            var result = FlaxOilLots.Reserve(Pallets, stock, 5, 1500).Reservation;
            Assert.AreEqual(2L, result.MissingCartons);
            Assert.AreEqual(0, result.Reserved.Count);
            CollectionAssert.AreEqual(new[] { stock[3] }, FlaxOilLots.Reserve(Pallets, stock, 3, 1500).Reservation.Reserved);
        }

        [Test]
        public void EmptyStockReturnsFullShortage()
        {
            var result = FlaxOilLots.Reserve(Pallets, Array.Empty<Lot>(), 1, 0).Reservation;
            Assert.AreEqual(1L, result.MissingCartons);
            Assert.AreEqual(0, result.Reserved.Count);
        }

        [Test]
        public void StockCanExceedLongRange()
        {
            var stock = new[] { new Lot("A", 1, 1), new Lot("B", long.MaxValue, long.MaxValue) };
            var result = FlaxOilLots.Reserve(Pallets, stock, long.MaxValue, 0).Reservation;
            Assert.AreEqual(0L, result.MissingCartons);
            Assert.AreEqual(long.MaxValue - 1, result.Reserved[1].Cartons);
            Assert.AreEqual(1L, FlaxOilLots.Reserve(Pallets, stock, 1, long.MaxValue).Reservation.MissingCartons);
        }

        [Test]
        public void MissingOrUndefinedDeclarationIsUnknown()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var trip = FlaxOilLots.Reserve(feature, new[] { new Lot("A", 1, 1) }, 1, 0);
                Assert.AreEqual(CargoFit.Verdict.Unknown, trip.Verdict);
                Assert.IsNull(trip.Reservation);
            }
        }

        [Test]
        public void ExplicitlyMissingPalletsBlocksTrip()
        {
            var trip = FlaxOilLots.Reserve(CargoFit.Feature.None, new[] { new Lot("A", 1, 1) }, 1, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, trip.Verdict);
            Assert.IsNull(trip.Reservation);
        }

        [Test]
        public void RejectsInvalidOrderAndRanges()
        {
            var empty = Array.Empty<Lot>();
            Assert.Throws<ArgumentNullException>(() => FlaxOilLots.Reserve(Pallets, null, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilLots.Reserve(Pallets, empty, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilLots.Reserve(Pallets, empty, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilLots.Reserve(Pallets, empty, 1, -1));
            foreach (var lot in new[] { new Lot("A", -1, 1), new Lot("B", 1, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => FlaxOilLots.Reserve(Pallets, new[] { lot }, 1, 0));
        }

        [Test]
        public void ChecksIdsEvenAfterEnoughStockAndOnExpiredLots()
        {
            foreach (string id in new[] { null, "", " ", " A", "A" })
            {
                var stock = new[] { new Lot("A", 1, 2), new Lot(id, 1, 0) };
                Assert.Throws<ArgumentException>(() => FlaxOilLots.Reserve(Pallets, stock, 1, 0));
            }
        }
    }
}
