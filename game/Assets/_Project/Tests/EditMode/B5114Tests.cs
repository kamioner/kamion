using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FencingRescue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B5114Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, int)[] Basket = { ("A", 2), ("B", 1) };

        [Test]
        public void DeadlineIncludesPickingAndTravel()
        {
            var sites = new[] { new Warehouse("near", 1, 11, 50, Basket),
                                new Warehouse("far", 2, 10, 50, Basket) };
            var result = Select(Pallets, 0, 60, Basket, sites);
            Assert.AreEqual(Status.Selected, result.Status);
            Assert.AreEqual("far", result.Offer.Value.WarehouseId);
            Assert.AreEqual(60, result.Offer.Value.ArrivalMinute);
            Assert.AreEqual(2, result.Offer.Value.DistanceMeters);
        }

        [Test]
        public void PartialStocksCannotCombine()
        {
            var sites = new[] { new Warehouse("x", 1, 0, 0, new[] { ("A", 2) }),
                                new Warehouse("y", 2, 0, 0, new[] { ("A", 1), ("B", 1) }) };
            var result = Select(Pallets, 0, 60, Basket, sites);
            Assert.AreEqual(Status.NoSolution, result.Status);
            Assert.IsFalse(result.Offer.HasValue);
        }

        [Test]
        public void DistanceThenOrdinalIdAcrossMidnight()
        {
            var sites = new[] { new Warehouse("a", 3, 0, 0, Basket),
                                new Warehouse("A", 4, 0, 0, Basket),
                                new Warehouse("Z", 3, 5, 6, new[] { ("B", 2), ("A", 2) }) };
            var result = Select(Pallets, 1439, 1450, Basket, sites);
            Assert.AreEqual("Z", result.Offer.Value.WarehouseId);
            Assert.AreEqual(1450, result.Offer.Value.ArrivalMinute);
            Assert.AreEqual("a", sites[0].Id);
            Assert.AreEqual("B", sites[2].Stock[0].Code);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        public void RefusalHasNoOffer(CargoFit.Feature? declared, Status expected)
        {
            var result = Select(declared, 0, 60, Basket, new[] { new Warehouse("x", 1, 0, 0, Basket) });
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Offer.HasValue);
        }

        [TestCase(-1L, 0L, 0L)]
        [TestCase(0L, -1L, 0L)]
        [TestCase(0L, 0L, -1L)]
        [TestCase(0L, long.MaxValue, 0L)]
        [TestCase(0L, 1L, long.MaxValue - 1)]
        public void InvalidRouteAfterValidOffer(long meters, long picking, long travel)
        {
            var sites = new[] { new Warehouse("x", 0, 0, 0, Basket),
                                new Warehouse("y", meters, picking, travel, Basket) };
            var result = Select(Pallets, 1, long.MaxValue, Basket, sites);
            Assert.AreEqual(Status.InvalidInput, result.Status);
            Assert.IsFalse(result.Offer.HasValue);
        }

        [Test]
        public void RejectDuplicateDefinitionsAndInvalidQuantities()
        {
            var site = new Warehouse("x", 1, 0, 0, Basket);
            var duplicate = new[] { ("A", 1), ("A", 2) };
            Assert.AreEqual(Status.InvalidInput, Select(Pallets, 0, 0, Basket, new[] { site, site }).Status);
            Assert.AreEqual(Status.InvalidInput, Select(Pallets, 0, 0, duplicate, new[] { site }).Status);
            Assert.AreEqual(Status.InvalidInput, Select(Pallets, 0, 0, new[] { ("A", 0) }, new[] { site }).Status);
            Assert.AreEqual(Status.InvalidInput, Select(Pallets, 0, 0, Basket,
                new[] { new Warehouse("y", 1, 0, 1, duplicate) }).Status);
        }
    }
}
