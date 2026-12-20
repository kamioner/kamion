using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingNestBoxLots;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lots, stations, diameters and quantities.
    public class B10704Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTiesInRequestOrder()
        {
            var lots = new[] {
                new Lot("big", "A", 32, 9), new Lot("a", "A", 32, 5),
                new Lot("Z", "A", 32, 5), new Lot("type", "B", 32, 3),
                new Lot("hole", "A", 31, 3)
            };
            var requests = new[] {
                new Request("s9", "A", 32, 3), new Request("s8", "A", 32, 6),
                new Request("s7", "A", 32, 3), new Request("s6", "A", 32, 2),
                new Request("s5", "A", 32, 5), new Request("s4", "A", 32, 1),
                new Request("s1", "C", 32, 1)
            };
            var result = Allocate(Pallets | CargoFit.Feature.LooseBulk, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("s9", "Z"), ("s8", "big"), ("s7", "big"),
                ("s6", "Z"), ("s5", "a") }, result.Allocation.Issued);
            CollectionAssert.AreEqual(new[] { requests[5], requests[6] }, result.Allocation.Unfulfilled);
        }

        [Test]
        public void FailureLeavesBothLotsIntact()
        {
            var lots = new[] { new Lot("x", "A", 28, 2), new Lot("y", "A", 28, 3) };
            var first = new Request("z", "A", 28, 5);
            var result = Allocate(Pallets, lots, new[] { first, new Request("b", "A", 28, 3),
                new Request("a", "A", 28, 2) }).Allocation;
            CollectionAssert.AreEqual(new[] { first }, result.Unfulfilled);
            CollectionAssert.AreEqual(new[] { ("b", "y"), ("a", "x") }, result.Issued);
        }

        [Test]
        public void GatedBeforeReadingInputs()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var incompatible = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Allocation);
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var l = new Lot("L", "A", 32, 1);
            var r = new Request("S", "A", 32, 1);
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, new[] { r }));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, new[] { l }, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { l, l }, new[] { r }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { l }, new[] { r, r }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot(" ", "A", 32, 1) }, new[] { r }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { l }, new[] { new Request("S", null, 32, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Lot("L", "A", 0, 1) }, new[] { r }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { l }, new[] { new Request("S", "A", 32, -1) }));
        }

        [Test]
        public void RepeatsAtIntLimitWithoutMutatingInputs()
        {
            var lots = new[] { new Lot("X", "A", 32, int.MaxValue) };
            var requests = new[] { new Request("b", "A", 32, int.MaxValue), new Request("a", "A", 32, 1) };
            var stock = (Lot[])lots.Clone();
            var order = (Request[])requests.Clone();
            var first = Allocate(Pallets, lots, requests).Allocation;
            var second = Allocate(Pallets, lots, requests).Allocation;
            CollectionAssert.AreEqual(new[] { ("b", "X") }, first.Issued);
            CollectionAssert.AreEqual(new[] { order[1] }, first.Unfulfilled);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            CollectionAssert.AreEqual(first.Unfulfilled, second.Unfulfilled);
            CollectionAssert.AreEqual(stock, lots);
            CollectionAssert.AreEqual(order, requests);
        }
    }
}
