using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs, quantities and simulation minutes.
    public class B5801Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharesStockAcrossDistrictsByMinuteThenOrdinalId()
        {
            var orders = new[]
            {
                new Order("0", "L1", "So", "P", 1440, 3),
                new Order("a", "L2", "So", "P", 1439, 5),
                new Order("Z", "L1", "So", "P", 1439, 4)
            };
            var stock = new[] { new Stock("So", "P", 6) };
            var run = Allocate(Pallets | CargoFit.Feature.Refrigeration, orders, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var rows = run.Result.Allocations;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual((orders[2], 4L, 0L), rows[0]);
            Assert.AreEqual((orders[1], 2L, 3L), rows[1]);
            Assert.AreEqual((orders[0], 0L, 3L), rows[2]);
            var totals = run.Result.Totals;
            Assert.AreEqual(2, totals.Count);
            Check(totals[0], "L1", "So", "P", 7, 4, 3);
            Check(totals[1], "L2", "So", "P", 5, 2, 3);
            Assert.AreEqual("0", orders[0].Id);
            Assert.AreEqual(6, stock[0].Quantity);
            CollectionAssert.AreEqual(rows, Allocate(Pallets, orders, stock).Result.Allocations);
            Array.Reverse(orders);
            CollectionAssert.AreEqual(rows, Allocate(Pallets, orders, stock).Result.Allocations);
        }

        private static void Check(Demand d, string district, string species, string origin,
            long requested, long allocated, long shortage)
        {
            Assert.AreEqual((district, species, origin), (d.DistrictId, d.SpeciesId, d.OriginId));
            Assert.AreEqual((requested, allocated, shortage), (d.Requested, d.Allocated, d.Shortage));
        }

        [Test]
        public void SurplusOfAnotherOriginOrSpeciesCannotCoverMissingStock()
        {
            var plan = Allocate(Pallets, new[]
            {
                new Order("A", "L", "So", "P", 0, 2),
                new Order("B", "L", "So", "p", 0, 1),
                new Order("C", "L", "Db", "P", 0, 1)
            }, new[] { new Stock("So", "p", 5), new Stock("Db", "P", 5) }).Result;
            Assert.AreEqual(3, plan.Totals.Count);
            Check(plan.Totals[0], "L", "So", "P", 2, 0, 2);
            Check(plan.Totals[1], "L", "So", "p", 1, 1, 0);
            Check(plan.Totals[2], "L", "Db", "P", 1, 1, 0);
        }

        [Test]
        public void ExactSupplyAtMaximum()
        {
            var order = new Order("A", "L", "So", "P", long.MaxValue, long.MaxValue);
            var plan = Allocate(Pallets, new[] { order }, new[] { new Stock("So", "P", long.MaxValue) }).Result;
            Assert.AreEqual((order, long.MaxValue, 0L), plan.Allocations[0]);
            Check(plan.Totals[0], "L", "So", "P", long.MaxValue, long.MaxValue, 0);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Plan)null), Allocate(null, null, null));
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Plan)null), Allocate((CargoFit.Feature)9, null, null));
            Assert.AreEqual((CargoFit.Verdict.Incompatible, (Plan)null), Allocate(CargoFit.Feature.None, null, null));
        }

        [TestCase(null, "L", "So", "P")]
        [TestCase(" ", "L", "So", "P")]
        [TestCase("A", "", "So", "P")]
        [TestCase("A", "L", null, "P")]
        [TestCase("A", "L", "So", " ")]
        public void MissingId(string id, string district, string species, string origin)
        {
            var order = new Order(id, district, species, origin, 0, 1);
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { order }, Array.Empty<Stock>()));
        }

        [TestCase(-1L, 1L)]
        [TestCase(0L, 0L)]
        [TestCase(0L, -1L)]
        public void InvalidRange(long minute, long quantity)
        {
            var order = new Order("A", "L", "So", "P", minute, quantity);
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { order }, Array.Empty<Stock>()));
        }

        [Test]
        public void EmptyAndInvalidDefinitions()
        {
            var empty = Array.Empty<Order>();
            var stock = new Stock("So", "P", 0);
            var order = new Order("A", "L", "So", "P", 0, 1);
            Assert.IsEmpty(Allocate(Pallets, empty, Array.Empty<Stock>()).Result.Totals);
            Assert.AreEqual(1, Allocate(Pallets, new[] { order }, new[] { stock }).Result.Allocations[0].Shortage);
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, Array.Empty<Stock>()));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { order, order }, Array.Empty<Stock>()));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, empty, new[] { stock, stock }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, empty, new[] { new Stock(null, "P", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, empty, new[] { new Stock("So", "", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, empty, new[] { new Stock("So", "P", -1) }));
        }

        [Test]
        public void DemandOverflowEvenWithoutStock()
        {
            var orders = new[] { new Order("A", "L", "So", "P", 0, long.MaxValue),
                                 new Order("B", "L", "So", "P", 1, 1) };
            Assert.Throws<OverflowException>(() => Allocate(Pallets, orders, Array.Empty<Stock>()));
        }
    }
}
