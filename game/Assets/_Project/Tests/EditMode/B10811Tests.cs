using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IcefishRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rows and route, each row starts at the doors.
    public sealed class B10811Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RouteUsesRowIdsAndRestoresBlockersBetweenVisits()
        {
            var rows = new[] { new Row("a", "C", "D"), new Row("Z", "Y", "B", "A", "E", "F") };
            var stops = new[] { new Stop("second", "D", "A"), new Stop("first", "E", "B") };
            var outcome = Evaluate(Pallets, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(Status.Success, outcome.State);
            var visits = outcome.Result.Visits;
            Assert.AreEqual(2, visits.Length);
            Assert.AreEqual("second", visits[0].StopId);
            Assert.AreEqual(new[] { "Y", "B", "C" }, visits[0].Temporary);
            Assert.AreEqual(new[] { "A", "D" }, visits[0].Delivered);
            Assert.AreEqual("first", visits[1].StopId);
            Assert.AreEqual(new[] { "Y" }, visits[1].Temporary);
            Assert.AreEqual(new[] { "B", "E" }, visits[1].Delivered);
            var rest = outcome.Result.Remaining;
            Assert.AreEqual(2, rest.Length);
            Assert.AreEqual("Z", rest[0].Id);
            Assert.AreEqual(new[] { "Y", "F" }, rest[0].FromDoors);
            Assert.AreEqual("a", rest[1].Id);
            Assert.AreEqual(new[] { "C" }, rest[1].FromDoors);
        }

        [Test]
        public void TwoDeliveriesShareOneBlocker()
        {
            var plan = Evaluate(Pallets, new[] { new Row("R", "X", "B", "A") },
                new[] { new Stop("S", "A", "B") }).Result;
            Assert.AreEqual(new[] { "X" }, plan.Visits[0].Temporary);
            Assert.AreEqual(new[] { "B", "A" }, plan.Visits[0].Delivered);
            Assert.AreEqual(new[] { "X" }, plan.Remaining[0].FromDoors);
        }

        [Test]
        public void InvalidManifestHasNoPlan()
        {
            void Invalid(Row[] rows, Stop[] stops)
            {
                var outcome = Evaluate(Pallets, rows, stops);
                Assert.AreEqual(Status.InvalidData, outcome.State);
                Assert.IsNull(outcome.Result);
            }
            var load = new[] { new Row("R", "A") };
            var route = new[] { new Stop("S", "A") };
            Invalid(null, route);
            Invalid(load, null);
            Invalid(new[] { new Row("R"), new Row("R") }, route);
            Invalid(new[] { new Row("R", "A"), new Row("T", "A") }, route);
            Invalid(new[] { new Row("R", " ") }, route);
            Invalid(load, new[] { new Stop("S"), new Stop("S") });
            Invalid(load, new[] { new Stop("S", "A"), new Stop("T", "A") });
            Invalid(load, new[] { new Stop("S", "") });
        }

        [Test]
        public void MissingStockPreventsPartialPlan()
        {
            var outcome = Evaluate(Pallets, new[] { new Row("R", "A") },
                new[] { new Stop("S", "A"), new Stop("T", "B") });
            Assert.AreEqual(Status.Infeasible, outcome.State);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.NotEvaluated, unknown.State);
            Assert.IsNull(unknown.Result);
            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Status.NotEvaluated, incompatible.State);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RepeatedEvaluationPreservesInputs()
        {
            var rows = new[] { new Row("R", "X", "A", "B") };
            var stops = new[] { new Stop("S", "B", "A") };
            var first = Evaluate(Pallets, rows, stops).Result;
            var again = Evaluate(Pallets, rows, stops).Result;
            Assert.AreEqual(first.Visits[0].Temporary, again.Visits[0].Temporary);
            Assert.AreEqual(first.Visits[0].Delivered, again.Visits[0].Delivered);
            Assert.AreEqual(first.Remaining[0].FromDoors, again.Remaining[0].FromDoors);
            Assert.AreEqual(new[] { "X", "A", "B" }, rows[0].FromDoors);
            Assert.AreEqual(new[] { "B", "A" }, stops[0].Requested);
        }
    }
}
