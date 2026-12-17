using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritPartialReceipt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario IDs, kg and minutes.
    public class B3512Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void PartialLastOrderStaysOpen()
        {
            var orders = new[]
            {
                new Order("A", "B", "F", 20, 100, 10, true),
                new Order("Z", "B", "F", 10, 100, 60, true)
            };
            var result = Allocate(Bulk, "B", "F", 70, orders);
            Assert.AreEqual(Outcome.Allocated, result.Status);
            Assert.AreEqual(2, result.Allocations.Count);
            var first = result.Allocations[0];
            var last = result.Allocations[1];
            Assert.AreEqual("Z", first.OrderId);
            Assert.AreEqual(40L, first.AssignedKg);
            Assert.IsTrue(first.ClosesOrder);
            Assert.AreEqual("A", last.OrderId);
            Assert.AreEqual(30L, last.AssignedKg);
            Assert.AreEqual(60L, last.RemainingKg);
            Assert.IsFalse(last.ClosesOrder);
            Assert.AreEqual(0L, result.SurplusKg);
            Assert.AreEqual("A", orders[0].Id);
            Assert.AreEqual(10L, orders[0].DeliveredKg);
        }

        [Test]
        public void OrdinalTieAndSurplus()
        {
            var result = Allocate(Bulk | CargoFit.Feature.Pallets, "B", "F", 11, new[]
            {
                new Order("a", "B", "F", 5, 6, 0, true),
                new Order("Z", "B", "F", 5, 3, 0, true)
            });
            Assert.AreEqual("Z", result.Allocations[0].OrderId);
            Assert.AreEqual("a", result.Allocations[1].OrderId);
            Assert.IsTrue(result.Allocations[1].ClosesOrder);
            Assert.AreEqual(2L, result.SurplusKg);
        }

        [Test]
        public void NoEligibleOrderKeepsWholeReceipt()
        {
            var result = Allocate(Bulk, "B", "F", 9, new[]
            {
                new Order("1", "b", "F", 0, 9, 0, true),
                new Order("2", "B", "f", 0, 9, 0, true),
                new Order("3", "B", "F", 0, 9, 0, false),
                new Order("4", "B", "F", 0, 9, 9, true)
            });
            Assert.AreEqual(Outcome.NoAllocation, result.Status);
            Assert.AreEqual(0, result.Allocations.Count);
            Assert.AreEqual(9L, result.SurplusKg);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Allocate(null, "", "", -1, null);
            var incompatible = Allocate(CargoFit.Feature.None, "", "", -1, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.IsNull(unknown.SurplusKg);
            Assert.IsNull(incompatible.SurplusKg);
            Assert.AreEqual(0, unknown.Allocations.Count);
            Assert.AreEqual(0, incompatible.Allocations.Count);
        }

        [Test]
        public void InvalidInputNeverProducesPartialResults()
        {
            var valid = new Order("X", "B", "F", 1, 1, 0, true);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Bulk, "B", "F", -1, new[] { valid }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Bulk, " ", "F", 1, new[] { valid }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Bulk, "B", null, 1, new[] { valid }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Bulk, "B", "F", 1, null).Status);
            foreach (var invalid in new[]
            {
                valid,
                new Order("", "B", "F", 1, 1, 0, true),
                new Order("Y", null, "F", 1, 1, 0, true),
                new Order("Y", "B", " ", 1, 1, 0, true),
                new Order("Y", "B", "F", -1, 1, 0, true),
                new Order("Y", "B", "F", 1, -1, 0, true),
                new Order("Y", "B", "F", 1, 1, -1, true),
                new Order("Y", "B", "F", 1, 1, 2, true)
            })
            {
                var result = Allocate(Bulk, "B", "F", 1, new[] { valid, invalid });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Allocations.Count);
                Assert.IsNull(result.SurplusKg);
            }
        }

        [Test]
        public void DemandCanExceedLongMaxValue()
        {
            var orders = new[]
            {
                new Order("A", "B", "F", 0, long.MaxValue, 1, true),
                new Order("B", "B", "F", long.MaxValue, long.MaxValue, 0, true)
            };
            var result = Allocate(Bulk, "B", "F", long.MaxValue, orders);
            Assert.AreEqual(long.MaxValue - 1, result.Allocations[0].AssignedKg);
            Assert.AreEqual(1L, result.Allocations[1].AssignedKg);
            Assert.AreEqual(0L, result.SurplusKg);
            Assert.AreEqual(Outcome.NoAllocation, Allocate(Bulk, "B", "F", 0, orders).Status);
        }
    }
}
