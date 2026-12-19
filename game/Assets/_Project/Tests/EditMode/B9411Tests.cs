using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LetterpressDryRack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data below.
    public class B9411Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestPrefixIsRepeatableAndLeavesInputUntouched()
        {
            var batches = new[] { new Batch("a", 9, 3, 5), new Batch("Z", 10, 2, 2),
                new Batch("z", 1, 2, 1), new Batch("B", 15, 1, 9) };
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Pallets, batches, 5, 20, 4);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Planned, result.Status);
                Assert.AreEqual(12, result.DepartureMinute);
                Assert.AreEqual(3, result.Picks.Count);
                Assert.AreEqual("z", result.Picks[0].BatchId);
                Assert.AreEqual(1, result.Picks[0].Copies);
                Assert.AreEqual("Z", result.Picks[1].BatchId);
                Assert.AreEqual(2, result.Picks[1].Copies);
                Assert.AreEqual("a", result.Picks[2].BatchId);
                Assert.AreEqual(1, result.Picks[2].Copies);
                Assert.AreEqual("a", batches[0].Id);
                Assert.AreEqual(5, batches[0].Copies);
            }
        }

        [Test]
        public void LastCopyAtDeadline()
        {
            var batches = new[] { new Batch("A", 1430, 5, 3), new Batch("B", 1439, 2, 1) };
            var result = Plan(Pallets, batches, 1438, 1441, 4);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(1441, result.DepartureMinute);
            Assert.AreEqual(1, result.Picks[1].Copies);
            var early = Plan(Pallets, batches, 1438, 1440, 4);
            Assert.AreEqual(Outcome.Infeasible, early.Status);
            Assert.IsNull(early.DepartureMinute);
            Assert.AreEqual(0, early.Picks.Count);
        }

        [Test]
        public void ReadyBeforeArrivalAndLargeQuantities()
        {
            var batches = new[] { new Batch("A", 0, 0, 1), new Batch("B", 1, 0, int.MaxValue) };
            var result = Plan(Pallets, batches, 9, 10, int.MaxValue);
            Assert.AreEqual(9, result.DepartureMinute);
            Assert.AreEqual(int.MaxValue - 1, result.Picks[1].Copies);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, batches, 11, 10, 1).Status);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, new Batch[0], 0, 10, 1).Status);
        }

        [Test]
        public void ValidateEvenUnusedBatches()
        {
            var first = new Batch("A", 0, 0, 1);
            foreach (var bad in new[] { new Batch("A", 20, 0, 1), new Batch(" ", 0, 1, 1),
                new Batch("B", -1, 1, 1), new Batch("B", 0, -1, 1),
                new Batch("B", 0, 1, 0), new Batch("B", int.MaxValue, 1, 1) })
            {
                var result = Plan(Pallets, new[] { first, bad }, 0, 10, 1);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.DepartureMinute);
                Assert.AreEqual(0, result.Picks.Count);
            }
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new[] { first }, -1, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new[] { first }, 0, -1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new[] { first }, 0, 1, 0).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, -1, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NoPlan, unknown.Status);
            Assert.IsNull(unknown.DepartureMinute);
            Assert.AreEqual(0, unknown.Picks.Count);
            var incompatible = Plan(CargoFit.Feature.None, null, -1, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NoPlan, incompatible.Status);
            Assert.IsNull(incompatible.DepartureMinute);
            Assert.AreEqual(0, incompatible.Picks.Count);
        }
    }
}
