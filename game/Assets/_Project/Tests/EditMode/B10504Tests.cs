using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoBeltLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B10504Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockExactVariantAndOrdinalTieBreak()
        {
            var lots = new[]
            {
                new Lot("a", "blue", 2400, 5), new Lot("Z", "blue", 2400, 5),
                new Lot("B", "blue", 2400, 9), new Lot("C", "red", 2400, 2),
                new Lot("D", "blue", 2200, 2)
            };
            var requests = new[]
            {
                new Request("r9", "K1", "blue", 2400, 7),
                new Request("r8", "K2", "blue", 2400, 2),
                new Request("r7", "K3", "blue", 2400, 2),
                new Request("r6", "K4", "blue", 2400, 6),
                new Request("r5", "K1", "red", 2400, 2),
                new Request("r4", "K5", "red", 2400, 1)
            };
            var first = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { ("r9", "B"), ("r8", "B"), ("r7", "Z"), ("r5", "C") },
                first.Allocation.Issued);
            CollectionAssert.AreEqual(new[] { "r6", "r4" }, first.Allocation.Unfulfilled);
            var repeat = Allocate(Pallets, lots, requests).Allocation;
            CollectionAssert.AreEqual(first.Allocation.Issued, repeat.Issued);
            CollectionAssert.AreEqual(first.Allocation.Unfulfilled, repeat.Unfulfilled);
            Assert.AreEqual(9, lots[2].Count);
            Assert.AreEqual("r9", requests[0].Id);
        }

        [Test]
        public void FailedRequestLeavesBothLotsIntact()
        {
            var result = Allocate(Pallets,
                new[] { new Lot("A", "red", 2200, 3), new Lot("B", "red", 2200, 4) },
                new[] { new Request("z", "K1", "red", 2200, 5),
                    new Request("b", "K2", "red", 2200, 4),
                    new Request("a", "K3", "red", 2200, 3) }).Allocation;
            CollectionAssert.AreEqual(new[] { "z" }, result.Unfulfilled);
            CollectionAssert.AreEqual(new[] { ("b", "B"), ("a", "A") }, result.Issued);
        }

        [Test]
        public void ChecksPalletsBeforeInput()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var denied = Allocate(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.IsNull(denied.Allocation);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var lot = new Lot("L", "red", 2200, 1);
            var request = new Request("R", "K", "red", 2200, 1);
            var lots = new[] { lot };
            var requests = new[] { request };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, requests));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lot, lot }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { request, request }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("", "red", 1, 1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("L", "red", 1, -1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("R", " ", "red", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("R", "K", null, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("R", "K", "red", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("R", "K", "red", 1, 0) }));
        }

        [Test]
        public void DoesNotSumLargeLots()
        {
            var result = Allocate(Pallets,
                new[] { new Lot("A", "red", 2200, int.MaxValue), new Lot("B", "red", 2200, int.MaxValue) },
                new[] { new Request("x", "K1", "red", 2200, int.MaxValue),
                    new Request("y", "K2", "red", 2200, int.MaxValue) }).Allocation;
            CollectionAssert.AreEqual(new[] { ("x", "A"), ("y", "B") }, result.Issued);
            Assert.IsEmpty(result.Unfulfilled);
        }
    }
}
