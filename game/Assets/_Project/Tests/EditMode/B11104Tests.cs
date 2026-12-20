using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsBoardLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B11104Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTieBreakInArrivalOrder()
        {
            var lots = new[]
            {
                new Lot("a", "W", "S", 4), new Lot("Z", "W", "S", 4),
                new Lot("L", "W", "S", 7), new Lot("D", "w", "S", 3),
                new Lot("E", "W", "s", 3)
            };
            var requests = new[]
            {
                new Request("Z", "W", "S", 3), new Request("A", "W", "S", 5),
                new Request("C", "W", "S", 2), new Request("B", "W", "S", 4),
                new Request("X", "W", "S", 2)
            };
            var result = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("Z", "Z"), ("A", "L"), ("C", "L"), ("B", "a"), ("X", (string)null) },
                result.Orders);
        }

        [Test]
        public void FailureLeavesBothLotsIntact()
        {
            var lots = new[] { new Lot("P", "W", "S", 3), new Lot("Q", "W", "S", 2) };
            var requests = new[]
            {
                new Request("Z", "W", "S", 5), new Request("B", "W", "S", 3),
                new Request("A", "W", "S", 2)
            };
            Assert.AreEqual(new[] { ("Z", (string)null), ("B", "P"), ("A", "Q") },
                Allocate(Pallets, lots, requests).Orders);
        }

        [Test]
        public void ChecksPalletsBeforeReadingData()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Orders);
            var rejected = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Orders);
        }

        [Test]
        public void RejectsMalformedDataButAllowsEmptyInventory()
        {
            var lot = new Lot("P", "W", "S", 1);
            var request = new Request("A", "W", "S", 1);
            var lots = new[] { lot };
            var requests = new[] { request };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, requests));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lot, lot }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { request, request }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot(" ", "W", "S", 1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("P", "", "S", 1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("A", "W", null, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("P", "W", "S", -1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("A", "W", "S", 0) }));
            Assert.AreEqual(("A", (string)null), Allocate(Pallets, Array.Empty<Lot>(), requests).Orders[0]);
        }

        [Test]
        public void RepeatsWithoutChangingInputsOrSummingLargeStocks()
        {
            var lots = new[] { new Lot("B", "W", "S", int.MaxValue), new Lot("A", "W", "S", int.MaxValue) };
            var requests = new[] { new Request("Z", "W", "S", int.MaxValue), new Request("A", "W", "S", 1) };
            var originalLots = (Lot[])lots.Clone();
            var originalRequests = (Request[])requests.Clone();
            var first = Allocate(Pallets, lots, requests);
            Assert.AreEqual(new[] { ("Z", "A"), ("A", "B") }, first.Orders);
            Assert.AreEqual(first.Orders, Allocate(Pallets, lots, requests).Orders);
            Assert.AreEqual(originalLots, lots);
            Assert.AreEqual(originalRequests, requests);
        }
    }
}
