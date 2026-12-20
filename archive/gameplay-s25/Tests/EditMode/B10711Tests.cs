using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional observation posts and equipment crates.
    public sealed class B10711Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IndependentRowsFollowOrdinalIdsAndStopsFollowRoute()
        {
            var rows = new[] { new Row("a", "net", "ring"), new Row("Z", "scope", "box", "stand", "tail") };
            var stops = new[] { new Stop("west", "ring", "stand"), new Stop("east", "box") };
            var answer = Calculate(Pallets, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Fit);
            Assert.AreEqual(Outcome.Success, answer.Status);
            var visits = answer.Result.Visits;
            Assert.AreEqual(2, visits.Length);
            Assert.AreEqual("west", visits[0].StopId);
            CollectionAssert.AreEqual(new[] { "scope", "box", "net" }, visits[0].Temporary);
            CollectionAssert.AreEqual(new[] { "stand", "ring" }, visits[0].Delivered);
            Assert.AreEqual("east", visits[1].StopId);
            CollectionAssert.AreEqual(new[] { "scope" }, visits[1].Temporary);
            CollectionAssert.AreEqual(new[] { "box" }, visits[1].Delivered);
            var left = answer.Result.Remaining;
            Assert.AreEqual(2, left.Length);
            Assert.AreEqual("Z", left[0].Id);
            CollectionAssert.AreEqual(new[] { "scope", "tail" }, left[0].Crates);
            Assert.AreEqual("a", left[1].Id);
            CollectionAssert.AreEqual(new[] { "net" }, left[1].Crates);
        }

        [Test]
        public void TwoDeliveriesShareOneBlocker()
        {
            var plan = Calculate(Pallets, new[] { new Row("R", "x", "b", "a") },
                new[] { new Stop("S", "a", "b") }).Result;
            CollectionAssert.AreEqual(new[] { "x" }, plan.Visits[0].Temporary);
            CollectionAssert.AreEqual(new[] { "b", "a" }, plan.Visits[0].Delivered);
            CollectionAssert.AreEqual(new[] { "x" }, plan.Remaining[0].Crates);
        }

        [Test]
        public void InvalidManifestOrReferenceGivesNoPlan()
        {
            var rows = new[] { new Row("R", "x") };
            var stops = new[] { new Stop("S", "x") };
            void Invalid(Row[] load, Stop[] route)
            {
                var answer = Calculate(Pallets, load, route);
                Assert.AreEqual(Outcome.InvalidData, answer.Status);
                Assert.IsNull(answer.Result);
            }
            Invalid(null, stops);
            Invalid(rows, null);
            Invalid(new[] { default(Row) }, stops);
            Invalid(new[] { new Row("R", null) }, stops);
            Invalid(new[] { rows[0], new Row("R") }, stops);
            Invalid(new[] { rows[0], new Row("r", "x") }, stops);
            Invalid(new[] { new Row("R", " ") }, stops);
            Invalid(rows, new[] { default(Stop) });
            Invalid(rows, new[] { new Stop("S", null) });
            Invalid(rows, new[] { stops[0], new Stop("S") });
            Invalid(rows, new[] { new Stop("S", "X") });
            Invalid(rows, new[] { new Stop("S", "x", "x") });
        }

        [Test]
        public void AlreadyDeliveredCrateMakesRouteInfeasible()
        {
            var answer = Calculate(Pallets, new[] { new Row("R", "x") },
                new[] { new Stop("A", "x"), new Stop("B", "x") });
            Assert.AreEqual(Outcome.Infeasible, answer.Status);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Calculate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RepeatedCallsPreserveInputsAndEmptyVisit()
        {
            var rows = new[] { new Row("R", "z", "a") };
            var stops = new[] { new Stop("B"), new Stop("A", "a", "z") };
            for (int i = 0; i < 2; i++)
            {
                var plan = Calculate(Pallets, rows, stops).Result;
                Assert.AreEqual(0, plan.Visits[0].Temporary.Length);
                Assert.AreEqual(0, plan.Visits[1].Temporary.Length);
                CollectionAssert.AreEqual(new[] { "z", "a" }, plan.Visits[1].Delivered);
                Assert.AreEqual(0, plan.Remaining[0].Crates.Length);
                CollectionAssert.AreEqual(new[] { "z", "a" }, rows[0].Crates);
                CollectionAssert.AreEqual(new[] { "a", "z" }, stops[1].Deliveries);
            }
        }
    }
}
