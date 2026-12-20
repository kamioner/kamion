using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuppetRearUnload;

namespace Game.Tests.EditMode
{
    // Fictional scenario data: WORKING_VALUE.
    public sealed class B11011Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesVisitOrderAndRestoresEachRow()
        {
            var rows = new[] { new Row("a", "C", "D"), new Row("Z", "X", "A", "B", "Y") };
            var stops = new[] { new Stop("two", "D", "A"), new Stop("one", "B") };
            var result = Check(Pallets, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            var plan = result.Result;
            Assert.AreEqual(3L, plan.TemporaryCount);
            Assert.AreEqual(2, plan.Stops.Count);
            Assert.AreEqual("two", plan.Stops[0].StopId);
            Assert.AreEqual(new[] { "X", "C" }, plan.Stops[0].Blockers);
            Assert.AreEqual("one", plan.Stops[1].StopId);
            Assert.AreEqual(new[] { "X" }, plan.Stops[1].Blockers);
            Assert.AreEqual(2, plan.Remaining.Count);
            Assert.AreEqual("Z", plan.Remaining[0].Id);
            Assert.AreEqual(new[] { "X", "Y" }, plan.Remaining[0].Crates);
            Assert.AreEqual("a", plan.Remaining[1].Id);
            Assert.AreEqual(new[] { "C" }, plan.Remaining[1].Crates);
        }

        [Test]
        public void SharedBlockerCountsOnceAndInputIsReusable()
        {
            var rows = new[] { new Row("r", "Z", "B", "A", "D") };
            var stops = new[] { new Stop("s", "D", "B") };
            for (int run = 0; run < 2; run++)
            {
                var plan = Check(Pallets, rows, stops).Result;
                Assert.AreEqual(2L, plan.TemporaryCount);
                Assert.AreEqual(new[] { "Z", "A" }, plan.Stops[0].Blockers);
                Assert.AreEqual(new[] { "Z", "A" }, plan.Remaining[0].Crates);
                Assert.AreEqual(new[] { "Z", "B", "A", "D" }, rows[0].Crates);
                Assert.AreEqual(new[] { "D", "B" }, stops[0].Deliveries);
            }
        }

        [Test]
        public void TwoDeliveriesBehindOneCrate()
        {
            var plan = Check(Pallets, new[] { new Row("r", "X", "A", "B") },
                new[] { new Stop("s", "A", "B") }).Result;
            Assert.AreEqual(1L, plan.TemporaryCount);
            Assert.AreEqual(new[] { "X" }, plan.Stops[0].Blockers);
            Assert.AreEqual(new[] { "X" }, plan.Remaining[0].Crates);
        }

        [Test]
        public void InvalidManifestOrReference()
        {
            var rows = new[] { new Row("r", "A") };
            var stops = new[] { new Stop("s", "A") };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, rows, new[] { new Stop("s", "a") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, rows, new[] { new Stop("s", "A", "A") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, rows, new[] { stops[0], stops[0] }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { rows[0], new Row("r") }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { new Row("r", " ") }, stops).Status);
            var duplicate = Check(Pallets, new[] { rows[0], new Row("b", "A") }, stops);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Result);
        }

        [Test]
        public void AlreadyDeliveredIsInfeasibleWithoutPartialPlan()
        {
            var result = Check(Pallets, new[] { new Row("r", "A") },
                new[] { new Stop("s", "A"), new Stop("t", "A") });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.FitRejected, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitRejected, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }
    }
}
