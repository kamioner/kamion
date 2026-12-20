using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ParquetPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample deliveries and requests.
    public class B4903Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesDeliveryOrderAndReportsUnusedStock()
        {
            var input = new[] { new Batch("Z", 5, 2), new Batch("A", 3, 6), new Batch("a", 1, 1) };
            var snapshot = (Batch[])input.Clone();
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, 4, input);
            Assert.AreEqual(Status.Complete, plan.Outcome);
            Assert.AreEqual(0L, plan.MissingPairs);
            Assert.AreEqual(3, plan.Rows.Count);
            CheckRow(plan.Rows[0], "Z", 2, 2, 3, 0);
            CheckRow(plan.Rows[1], "A", 3, 2, 1, 4);
            CheckRow(plan.Rows[2], "a", 1, 0, 1, 1);
            var repeat = Plan(Pallets | CargoFit.Feature.Refrigeration, 4, input);
            CollectionAssert.AreEqual(plan.Rows, repeat.Rows);
            CollectionAssert.AreEqual(snapshot, input);
        }

        static void CheckRow(Allocation row, string id, long available, long assigned, long left, long right)
        {
            Assert.AreEqual(id, row.Id);
            Assert.AreEqual(available, row.AvailablePairs);
            Assert.AreEqual(assigned, row.AssignedPairs);
            Assert.AreEqual(left, row.LeftRemaining);
            Assert.AreEqual(right, row.RightRemaining);
        }

        [Test]
        public void OppositeSurplusesCannotFormPairs()
        {
            var plan = Plan(Pallets, 3, new[] { new Batch("A", 5, 1), new Batch("B", 0, 4) });
            Assert.AreEqual(Status.InsufficientPairs, plan.Outcome);
            Assert.AreEqual(2L, plan.MissingPairs);
            CheckRow(plan.Rows[0], "A", 1, 1, 4, 0);
            CheckRow(plan.Rows[1], "B", 0, 0, 0, 4);
        }

        [Test]
        public void ZeroRequestLeavesBothSides()
        {
            var plan = Plan(Pallets, 0, new[] { new Batch("A", 2, 3) });
            Assert.AreEqual(Status.Complete, plan.Outcome);
            CheckRow(plan.Rows[0], "A", 2, 0, 2, 3);
        }

        [Test]
        public void EmptyStockIsShort()
        {
            var plan = Plan(Pallets, 1, Array.Empty<Batch>());
            Assert.AreEqual(Status.InsufficientPairs, plan.Outcome);
            Assert.AreEqual(1L, plan.MissingPairs);
        }

        [Test]
        public void ExactLimitWithoutSummingStock()
        {
            const long max = long.MaxValue;
            var plan = Plan(Pallets, max, new[] { new Batch("A", 1, 1), new Batch("B", max, max) });
            Assert.AreEqual(Status.Complete, plan.Outcome);
            CheckRow(plan.Rows[1], "B", max, max - 1, 1, 1);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckRejected(null, Status.Unknown);
            CheckRejected((CargoFit.Feature)8 | Pallets, Status.Unknown);
            CheckRejected(CargoFit.Feature.None, Status.Incompatible);
            CheckRejected(CargoFit.Feature.LooseBulk, Status.Incompatible);
        }

        static void CheckRejected(CargoFit.Feature? declared, Status expected)
        {
            var plan = Plan(declared, -1, null);
            Assert.AreEqual(expected, plan.Outcome);
            Assert.AreEqual(0, plan.Rows.Count);
        }

        [Test]
        public void InvalidInputDiscardsEarlierAllocations()
        {
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, null).Outcome);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, -1, Array.Empty<Batch>()).Outcome);
            var first = new Batch("A", 1, 1);
            foreach (var bad in new[] { first, default(Batch), new Batch(" ", 0, 0),
                         new Batch("B", -1, 0), new Batch("B", 0, -1) })
            {
                var plan = Plan(Pallets, 1, new[] { first, bad });
                Assert.AreEqual(Status.InvalidData, plan.Outcome);
                Assert.AreEqual(0, plan.Rows.Count);
            }
        }
    }
}
