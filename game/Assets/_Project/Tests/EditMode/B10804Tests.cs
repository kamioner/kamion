using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishBaitLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional bait counts and calibers.
    public class B10804Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTiesInRequestOrder()
        {
            var lots = new[] { ("a", "X", 4, 6), ("Z", "X", 4, 6), ("L", "X", 4, 9),
                ("B", "Y", 4, 4), ("C", "X", 5, 4) };
            var requests = new[] { ("S9", "X", 4, 4), ("S1", "X", 4, 7),
                ("S3", "X", 4, 2), ("S2", "X", 4, 2), ("S5", "X", 4, 7), ("S4", "Y", 5, 1) };
            var result = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("S9", "Z"), ("S1", "L"), ("S3", "L"), ("S2", "Z") },
                result.Order.Issues);
            CollectionAssert.AreEqual(new[] { "S5", "S4" }, result.Order.Unfulfilled);
        }

        [Test]
        public void FailedRequestConsumesNothingEvenWhenCombinedStockWouldSuffice()
        {
            var result = Allocate(Pallets, new[] { ("A", "X", 1, 3), ("B", "X", 1, 2) },
                new[] { ("Z", "X", 1, 5), ("A", "X", 1, 3), ("B", "X", 1, 2) }).Order;
            CollectionAssert.AreEqual(new[] { "Z" }, result.Unfulfilled);
            CollectionAssert.AreEqual(new[] { ("A", "A"), ("B", "B") }, result.Issues);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var one = new[] { ("A", "X", 1, 1) };
            var duplicate = new[] { one[0], one[0] };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, one));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, one, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, duplicate, one));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, duplicate));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { (" ", "X", 1, 1) }, one));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { ("A", "X", 1, -1) }, one));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, new[] { ("A", "", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, new[] { ("A", "X", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, new[] { ("A", "X", 1, 0) }));
        }

        [Test]
        public void MissingDeclarationStopsBeforeValidation()
        {
            var result = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Order);
        }

        [Test]
        public void MissingPalletsStopsBeforeValidation()
        {
            var result = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Order);
        }

        [Test]
        public void RepeatsWithoutChangingInputsOrSummingLargeStocks()
        {
            var lots = new[] { ("B", "X", 1, int.MaxValue), ("A", "X", 1, int.MaxValue) };
            var requests = new[] { ("Z", "X", 1, int.MaxValue), ("A", "X", 1, int.MaxValue) };
            var beforeLots = lots.Clone();
            var beforeRequests = requests.Clone();
            var first = Allocate(Pallets, lots, requests).Order;
            var second = Allocate(Pallets, lots, requests).Order;
            CollectionAssert.AreEqual(new[] { ("Z", "A"), ("A", "B") }, first.Issues);
            CollectionAssert.AreEqual(first.Issues, second.Issues);
            Assert.IsEmpty(second.Unfulfilled);
            CollectionAssert.AreEqual((Array)beforeLots, lots);
            CollectionAssert.AreEqual((Array)beforeRequests, requests);
        }
    }
}
