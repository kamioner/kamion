using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballBladeLots;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // Fictional tournament data (WORKING_VALUE).
    public class B9906Tests
    {
        [Test]
        public void UsesCurrentStockThenOrdinalIdInRegistrationOrder()
        {
            var lots = new[] { new Lot("a", "red", 7), new Lot("Z", "red", 7),
                new Lot("B", "blue", 5), new Lot("L", "red", 10), new Lot("S", "red", 3) };
            var orders = new[] { new Order("T9", "red", 5), new Order("T1", "red", 2),
                new Order("T8", "green", 1), new Order("T2", "blue", 5),
                new Order("T3", "red", 11) };

            var result = Allocate(Pallets | Refrigeration, lots, orders);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("T9", "Z"), ("T1", "Z"), ("T2", "B") },
                result.Allocation.Issued);
            CollectionAssert.AreEqual(new[] { orders[2], orders[4] }, result.Allocation.Unfilled);
        }

        [Test]
        public void FailedReservationLeavesBothLotsIntact()
        {
            var lots = new[] { new Lot("X", "r", 4), new Lot("Y", "r", 3) };
            var orders = new[] { new Order("A", "r", 7), new Order("B", "r", 4),
                new Order("C", "r", 3), new Order("D", "r", 1) };
            var result = Allocate(Pallets, lots, orders).Allocation;
            CollectionAssert.AreEqual(new[] { ("B", "X"), ("C", "Y") }, result.Issued);
            CollectionAssert.AreEqual(new[] { orders[0], orders[3] }, result.Unfilled);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var rejected = Allocate(None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Allocation);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var l = new Lot("L", "r", 2);
            var o = new Order("T", "r", 1);
            var lots = new[] { l };
            var orders = new[] { o };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, orders));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { l, l }, orders));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { o, o }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot(" ", "r", 1) }, orders));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Order(null, "r", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Order("T", " ", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("L", null, 2) }, orders));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("L", "r", 0) }, orders));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Order("T", "r", int.MinValue) }));
        }

        [Test]
        public void RepeatsWithoutMutatingOrSummingStock()
        {
            var l = new Lot("L", "r", int.MaxValue);
            var o = new Order("T", "r", int.MaxValue);
            var lots = new[] { l, new Lot("M", "r", int.MaxValue) };
            var orders = new[] { o, new Order("U", "R", 1) };
            var first = Allocate(Pallets, lots, orders).Allocation;
            var second = Allocate(Pallets, lots, orders).Allocation;
            CollectionAssert.AreEqual(new[] { ("T", "L") }, first.Issued);
            CollectionAssert.AreEqual(new[] { orders[1] }, first.Unfilled);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            CollectionAssert.AreEqual(first.Unfilled, second.Unfilled);
            CollectionAssert.AreEqual(new[] { l, new Lot("M", "r", int.MaxValue) }, lots);
            CollectionAssert.AreEqual(new[] { o, new Order("U", "R", 1) }, orders);
        }
    }
}
