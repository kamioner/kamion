using NUnit.Framework;
using H = Game.Gameplay.HoneyAllocation;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: all sample orders, minutes and stock levels.
    public class B4111Tests
    {
        [Test]
        public void SkipsOversizedWholeOrderThenFillsAndSplitsInOrdinalOrder()
        {
            var orders = new[]
            {
                new H.Order("a", "S", 20, 5, true),
                new H.Order("Z", "S", 20, 3, false),
                new H.Order("z", "T", 10, 7, false)
            };
            var result = H.Allocate(Feature.Pallets | Feature.Refrigeration, "M", 6, orders);
            Assert.AreEqual(H.Status.Allocated, result.Status);
            Assert.AreEqual(0L, result.RemainingCases);
            Assert.AreEqual(3, result.Lines.Count);
            Assert.AreEqual(orders[2], result.Lines[0].Order);
            Assert.AreEqual(0L, result.Lines[0].Allocated);
            Assert.AreEqual(7L, result.Lines[0].Backlog);
            Assert.AreEqual(orders[1], result.Lines[1].Order);
            Assert.AreEqual(3L, result.Lines[1].Allocated);
            Assert.AreEqual(0L, result.Lines[1].Backlog);
            Assert.AreEqual(orders[0], result.Lines[2].Order);
            Assert.AreEqual(3L, result.Lines[2].Allocated);
            Assert.AreEqual(2L, result.Lines[2].Backlog);
            Assert.AreEqual("a", orders[0].Id);
            Assert.AreEqual("z", orders[2].Id);
        }

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 3)]
        [TestCase(5, 3)]
        public void WholeCases(int stock, int expected)
        {
            var result = H.Allocate(Feature.Pallets, "M", stock,
                new[] { new H.Order("A", "S", 0, 3, false) });
            Assert.AreEqual(expected == 0 ? H.Status.NoAllocation : H.Status.Allocated, result.Status);
            Assert.AreEqual(stock - (long)expected, result.RemainingCases);
            Assert.AreEqual((long)expected, result.Lines[0].Allocated);
            Assert.AreEqual(3L - expected, result.Lines[0].Backlog);
        }

        [Test]
        public void EmptyOrdersKeepStock()
        {
            var result = H.Allocate(Feature.Pallets, "M", 4, new H.Order[0]);
            Assert.AreEqual(H.Status.NoAllocation, result.Status);
            Assert.AreEqual(4L, result.RemainingCases);
            Assert.AreEqual(0, result.Lines.Count);
        }

        [Test]
        public void DemandCanExceedLongRangeAcrossOrders()
        {
            var result = H.Allocate(Feature.Pallets, "M", long.MaxValue, new[]
            {
                new H.Order("A", "S", long.MaxValue, long.MaxValue, true),
                new H.Order("a", "T", 0, long.MaxValue, false)
            });
            Assert.AreEqual(H.Status.Allocated, result.Status);
            Assert.AreEqual(long.MaxValue, result.Lines[0].Allocated);
            Assert.AreEqual(long.MaxValue, result.Lines[1].Backlog);
            Assert.AreEqual(0L, result.RemainingCases);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            CheckRejected(H.Status.Unknown, H.Allocate(null, null, -1, null));
            CheckRejected(H.Status.Unknown, H.Allocate((Feature)8, null, -1, null));
            CheckRejected(H.Status.Incompatible, H.Allocate(Feature.None, null, -1, null));
        }

        [Test]
        public void InvalidBatchOrDuplicateIdReturnsNoPartialPlan()
        {
            var first = new H.Order("A", "S", 0, 1, true);
            CheckRejected(H.Status.InvalidData, H.Allocate(Feature.Pallets, "M", 1, null));
            CheckRejected(H.Status.InvalidData, H.Allocate(Feature.Pallets, " ", 1, new[] { first }));
            CheckRejected(H.Status.InvalidData, H.Allocate(Feature.Pallets, "M", -1, new[] { first }));
            CheckRejected(H.Status.InvalidData, H.Allocate(Feature.Pallets, "M", 1,
                new[] { first, new H.Order("A", "T", 1, 2, false) }));
        }

        [TestCase(null, "S", 0, 1)]
        [TestCase(" ", "S", 0, 1)]
        [TestCase("A", "", 0, 1)]
        [TestCase("A", "S", -1, 1)]
        [TestCase("A", "S", 0, 0)]
        [TestCase("A", "S", 0, -1)]
        public void InvalidOrder(string id, string store, int due, int cases)
        {
            CheckRejected(H.Status.InvalidData, H.Allocate(Feature.Pallets, "M", 1,
                new[] { new H.Order(id, store, due, cases, true) }));
        }

        private static void CheckRejected(H.Status status, H.Result result)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(null, result.RemainingCases);
            Assert.AreEqual(0, result.Lines.Count);
        }
    }
}
