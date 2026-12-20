using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PetanqueGravelLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional court, gravel and stock data.
    public class B10404Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesRemainingStockAndOrdinalTieBreakInRequestOrder()
        {
            var lots = new[] { new Lot("a", "F", 5, 6), new Lot("Z", "F", 5, 6),
                new Lot("B", "F", 5, 3), new Lot("C", "G", 5, 4), new Lot("D", "F", 6, 4) };
            var requests = new[] { new Request("Y", "F", 5, 4), new Request("X", "F", 5, 2),
                new Request("A", "F", 5, 3), new Request("W", "F", 5, 7),
                new Request("B", "F", 5, 6), new Request("C", "F", 5, 1) };
            var result = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("Y", "Z"), ("X", "Z"), ("A", "B"), ("B", "a") },
                result.Order.Assignments);
            CollectionAssert.AreEqual(new[] { "W", "C" }, result.Order.Unfulfilled);
        }

        [Test]
        public void FailedRequestConsumesNeitherLot()
        {
            var lots = new[] { new Lot("P", "F", 0, 3), new Lot("Q", "F", 0, 2) };
            var order = Allocate(Pallets, lots, new[] { new Request("Z", "F", 0, 5),
                new Request("A", "F", 0, 3), new Request("B", "F", 0, 2) }).Order;
            CollectionAssert.AreEqual(new[] { "Z" }, order.Unfulfilled);
            CollectionAssert.AreEqual(new[] { ("A", "P"), ("B", "Q") }, order.Assignments);
        }

        [Test]
        public void ChecksPalletsBeforeReadingData()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Order);
            var blocked = Allocate(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Order);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var lot = new Lot("P", "F", 0, 1);
            var request = new Request("A", "F", 0, 1);
            var lots = new[] { lot };
            var requests = new[] { request };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, requests));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lot, lot }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { request, request }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { default(Lot) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("A", " ", 0, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Lot("P", "F", -1, 1) }, requests));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, lots, new[] { new Request("A", "F", 101, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Lot("P", "F", 0, -1) }, requests));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, lots, new[] { new Request("A", "F", 0, 0) }));
        }

        [Test]
        public void RepeatsWithoutChangingInputsOrSummingLargeStocks()
        {
            var lots = new[] { new Lot("Z", "F", 100, int.MaxValue), new Lot("A", "F", 100, int.MaxValue) };
            var requests = new[] { new Request("Y", "F", 100, int.MaxValue), new Request("B", "F", 100, 1) };
            var originalLots = (Lot[])lots.Clone();
            var originalRequests = (Request[])requests.Clone();
            var first = Allocate(Pallets, lots, requests).Order;
            var second = Allocate(Pallets, lots, requests).Order;
            CollectionAssert.AreEqual(new[] { ("Y", "A"), ("B", "Z") }, first.Assignments);
            CollectionAssert.AreEqual(first.Assignments, second.Assignments);
            CollectionAssert.AreEqual(first.Unfulfilled, second.Unfulfilled);
            CollectionAssert.AreEqual(originalLots, lots);
            CollectionAssert.AreEqual(originalRequests, requests);
        }
    }
}
