using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassRearUnload;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rows, stops and pallet IDs.
    public class B10911Tests
    {
        private const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void RouteKeepsEventOrderAndRestoresEachRow()
        {
            var rows = new[] { new Row("a", "m", "n"), new Row("Z", "z", "b", "c", "d", "e") };
            var stops = new[] { new Stop("S2", "n", "b"), new Stop("S1", "d") };
            var result = Plan(Equipment, rows, stops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2, result.Visits.Length);
            Assert.AreEqual("S2", result.Visits[0].StopId);
            CollectionAssert.AreEqual(new[] { "z", "m" }, result.Visits[0].Temporary);
            CollectionAssert.AreEqual(new[] { "b", "n" }, result.Visits[0].Delivered);
            Assert.AreEqual("S1", result.Visits[1].StopId);
            CollectionAssert.AreEqual(new[] { "z", "c" }, result.Visits[1].Temporary);
            CollectionAssert.AreEqual(new[] { "d" }, result.Visits[1].Delivered);
            Assert.AreEqual(2, result.Remaining.Length);
            Assert.AreEqual("Z", result.Remaining[0].Id);
            CollectionAssert.AreEqual(new[] { "z", "c", "e" }, result.Remaining[0].FromDoor);
            Assert.AreEqual("a", result.Remaining[1].Id);
            CollectionAssert.AreEqual(new[] { "m" }, result.Remaining[1].FromDoor);
        }

        [Test]
        public void SharedBlockerIsRemovedOnce()
        {
            var result = Plan(Equipment, new[] { new Row("R", "x", "b", "a") },
                new[] { new Stop("S", "a", "b") });
            CollectionAssert.AreEqual(new[] { "x" }, result.Visits[0].Temporary);
            CollectionAssert.AreEqual(new[] { "b", "a" }, result.Visits[0].Delivered);
            CollectionAssert.AreEqual(new[] { "x" }, result.Remaining[0].FromDoor);
        }

        [Test]
        public void RejectsMalformedManifest()
        {
            var rows = new[] { new Row("R", "p") };
            var stops = new[] { new Stop("S", "p") };
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, null, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { rows[0], new Row("R") }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, new[] { rows[0], new Row("B", "p") }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { new Stop(" ") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { new Stop("S", " p") }).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Equipment, rows, new[] { stops[0], new Stop("S") }).Status);
            var duplicate = Plan(Equipment, rows, new[] { stops[0], new Stop("T", "p") });
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Visits);
            Assert.IsNull(duplicate.Remaining);
        }

        [Test]
        public void MissingCargoPreventsPartialPlan()
        {
            var result = Plan(Equipment, new[] { new Row("R", "p") },
                new[] { new Stop("A", "p"), new Stop("B", "q") });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Visits);
            Assert.IsNull(result.Remaining);
        }

        [Test]
        public void EquipmentIsCheckedFirst()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotChecked, unknown.Status);
            Assert.IsNull(unknown.Visits);
            Assert.IsNull(unknown.Remaining);
            var incompatible = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotChecked, incompatible.Status);
            Assert.IsNull(incompatible.Visits);
            Assert.IsNull(incompatible.Remaining);
        }

        [Test]
        public void RepeatDoesNotMutateInputOrShareResults()
        {
            var rows = new[] { new Row("R", "x", "y") };
            var stops = new[] { new Stop("A"), new Stop("B", "y") };
            var first = Plan(Equipment, rows, stops);
            first.Remaining[0].FromDoor[0] = "changed";
            var second = Plan(Equipment, rows, stops);
            Assert.AreEqual(0, second.Visits[0].Temporary.Count);
            CollectionAssert.AreEqual(first.Visits[1].Temporary, second.Visits[1].Temporary);
            CollectionAssert.AreEqual(first.Visits[1].Delivered, second.Visits[1].Delivered);
            CollectionAssert.AreEqual(new[] { "x" }, second.Remaining[0].FromDoor);
            CollectionAssert.AreEqual(new[] { "x", "y" }, rows[0].FromDoor);
            CollectionAssert.AreEqual(new[] { "y" }, stops[1].Requested);
        }
    }
}
