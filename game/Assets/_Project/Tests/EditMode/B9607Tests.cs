using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleGripLots;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament orders and lot sizes.
    public class B9607Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTiesInRegistrationOrder()
        {
            var lots = new[] { ("A", "red", 9), ("a", "red", 6), ("Z", "red", 6), ("B", "blue", 4) };
            var orders = new[] { ("T9", "red", 4), ("T8", "green", 1), ("T1", "red", 2),
                ("T2", "blue", 4), ("T3", "red", 6), ("T0", "blue", 1) };
            var result = Allocate(Pallets | Feature.Refrigeration, lots, orders);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("T9", "Z"), ("T1", "Z"), ("T2", "B"), ("T3", "a") },
                result.Value.Issued);
            CollectionAssert.AreEqual(new[] { orders[1], orders[5] }, result.Value.Unfilled);
        }

        [Test]
        public void FailedReservationLeavesBothLotsIntact()
        {
            var orders = new[] { ("Z", "red", 7), ("B", "red", 4), ("A", "red", 3) };
            var result = Allocate(Pallets, new[] { ("X", "red", 3), ("Y", "red", 4) }, orders).Value;
            CollectionAssert.AreEqual(new[] { orders[0] }, result.Unfilled);
            CollectionAssert.AreEqual(new[] { ("B", "Y"), ("A", "X") }, result.Issued);
        }

        [Test]
        public void ChecksVehicleBeforeReadingInputs()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            var missing = Allocate(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Value);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var valid = new[] { ("A", "red", 1) };
            var duplicate = new[] { valid[0], valid[0] };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, valid));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, valid, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, duplicate, valid));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, valid, duplicate));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { (" ", "red", 1) }, valid));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, valid, new[] { ("B", "", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { ("X", "red", -1) }, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, valid, new[] { ("B", "red", 0) }));
        }

        [Test]
        public void RepeatsAtIntLimitWithoutMutatingInputs()
        {
            var lots = new[] { ("X", "red", int.MaxValue) };
            var orders = new[] { ("Z", "red", int.MaxValue), ("A", "red", 1) };
            var first = Allocate(Pallets, lots, orders).Value;
            var second = Allocate(Pallets, lots, orders).Value;
            CollectionAssert.AreEqual(new[] { ("X", "red", int.MaxValue) }, lots);
            CollectionAssert.AreEqual(new[] { ("Z", "red", int.MaxValue), ("A", "red", 1) }, orders);
            CollectionAssert.AreEqual(new[] { ("Z", "X") }, first.Issued);
            CollectionAssert.AreEqual(new[] { orders[1] }, first.Unfilled);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            CollectionAssert.AreEqual(first.Unfilled, second.Unfilled);
        }
    }
}
