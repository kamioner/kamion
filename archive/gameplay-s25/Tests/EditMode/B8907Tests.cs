using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageRackOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rows and delivery requests.
    public class B8907Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RestoresDoorOrderAndStopsAtDeepestDelivery()
        {
            var row = new[] { "z", "B", "a", "C", "T" };
            var ids = new[] { "C", "B" };
            var stops = new[] { new Stop("Z", ids), new Stop("A", new[] { "a" }) };
            for (int run = 0; run < 2; run++)
            {
                var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, row, stops);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Planned, result.Status);
                var visits = result.Plan.Visits;
                Assert.AreEqual(2, visits.Count);
                Assert.AreEqual("Z", visits[0].StopId);
                CollectionAssert.AreEqual(new[] { "z", "a" }, visits[0].SetAsideIds);
                Assert.AreEqual(4L, visits[0].ExtraMoves);
                Assert.AreEqual("A", visits[1].StopId);
                CollectionAssert.AreEqual(new[] { "z" }, visits[1].SetAsideIds);
                Assert.AreEqual(2L, visits[1].ExtraMoves);
                Assert.AreEqual(6L, result.Plan.ExtraMoves);
                CollectionAssert.AreEqual(new[] { "z", "T" }, result.Plan.RemainingFromDoors);
                CollectionAssert.AreEqual(new[] { "z", "B", "a", "C", "T" }, row);
                CollectionAssert.AreEqual(new[] { "C", "B" }, ids);
            }
        }

        [Test]
        public void SharedBlockerMovesOutAndBackOnce()
        {
            var plan = Calculate(Pallets, new[] { "X", "A", "B" },
                new[] { new Stop("S", new[] { "A", "B" }) }).Plan;
            CollectionAssert.AreEqual(new[] { "X" }, plan.Visits[0].SetAsideIds);
            Assert.AreEqual(2L, plan.ExtraMoves);
            CollectionAssert.AreEqual(new[] { "X" }, plan.RemainingFromDoors);
        }

        [Test]
        public void EmptyVisitAndFrontDeliveryNeedNoMoves()
        {
            var plan = Calculate(Pallets, new[] { "a", "A" },
                new[] { new Stop("S", new string[0]), new Stop("s", new[] { "a" }) }).Plan;
            Assert.AreEqual(2, plan.Visits.Count);
            Assert.AreEqual(0L, plan.ExtraMoves);
            CollectionAssert.AreEqual(new[] { "A" }, plan.RemainingFromDoors);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndReferences()
        {
            var row = new[] { "A" };
            var stop = new Stop("S", row);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, null, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { "A", "A" }, new[] { stop }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, row, new[] { stop, stop }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, row, new[] { new Stop(" ", row) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, row, new[] { new Stop("S", null) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, row, new[] { new Stop("S", new[] { "A", "A" }) }).Status);
            var missing = Calculate(Pallets, row, new[] { new Stop("S", new[] { "a" }) });
            Assert.AreEqual(Outcome.InvalidData, missing.Status);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void CannotDeliverTwice()
        {
            var row = new[] { "A" };
            var result = Calculate(Pallets, row, new[] { new Stop("S", row), new Stop("T", row) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Calculate(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.BlockedByFit, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
