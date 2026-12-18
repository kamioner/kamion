using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardLoadAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic door order and club IDs.
    public class B6008Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static Crate[] Load() => new[]
        {
            new Crate("z", "C"), new Crate("1", "A"), new Crate("a", "B"),
            new Crate("2", "A"), new Crate("3", "D")
        };

        [Test]
        public void SameBlockerAtTwoStops()
        {
            var result = Evaluate(P, Load(), new[] { "A", "B" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Plan.Status);
            CollectionAssert.AreEqual(new[] { "A", "B" }, result.Plan.Visits.Select(v => v.ClubId));
            CollectionAssert.AreEqual(new[] { "z", "a" }, result.Plan.Visits[0].Blockers);
            CollectionAssert.AreEqual(new[] { "z" }, result.Plan.Visits[1].Blockers);
            CollectionAssert.AreEqual(new[] { "z", "3" }, result.Plan.Remaining.Select(c => c.Id));
        }

        [Test]
        public void DoorAndLastPosition()
        {
            var plan = Evaluate(P, Load(), new[] { "C", "D" }).Plan;
            Assert.AreEqual(0, plan.Visits[0].Blockers.Count);
            CollectionAssert.AreEqual(new[] { "1", "a", "2" }, plan.Visits[1].Blockers);
        }

        [Test]
        public void MissingConsignmentStopsRoute()
        {
            var plan = Evaluate(P, Load(), new[] { "A", "A", "B" }).Plan;
            Assert.AreEqual(Outcome.Infeasible, plan.Status);
            Assert.AreEqual(1, plan.Visits.Count);
            CollectionAssert.AreEqual(new[] { "z", "a", "3" }, plan.Remaining.Select(c => c.Id));
        }

        [Test]
        public void ValidateBeforeUnloading()
        {
            var route = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(P, null, route).Plan.Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(P, Load(), null).Plan.Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(P, new[] { new Crate(" ", "A") }, route).Plan.Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(P, new[] { new Crate("x", null) }, route).Plan.Status);
            var duplicate = new[] { new Crate("x", "A"), new Crate("x", "B") };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(P, duplicate, route).Plan.Status);
            var invalid = Evaluate(P, Load(), new[] { "A", " B" }).Plan;
            Assert.AreEqual(Outcome.InvalidData, invalid.Status);
            Assert.AreEqual(0, invalid.Visits.Count);
        }

        [Test]
        public void RepeatWithoutMutatingInputs()
        {
            var row = Load();
            var route = new[] { "B", "A" };
            var first = Evaluate(P, row, route).Plan;
            var second = Evaluate(P, row, route).Plan;
            CollectionAssert.AreEqual(Load(), row);
            CollectionAssert.AreEqual(new[] { "B", "A" }, route);
            CollectionAssert.AreEqual(first.Remaining, second.Remaining);
            CollectionAssert.AreEqual(first.Visits[0].Blockers, second.Visits[0].Blockers);
            CollectionAssert.AreEqual(first.Visits[1].Blockers, second.Visits[1].Blockers);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Plan);
            var unsupported = Evaluate((CargoFit.Feature)8, Load(), new[] { "A" });
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Fit);
            Assert.IsNull(unsupported.Plan);
            var denied = Evaluate(CargoFit.Feature.None, Load(), new[] { "A" });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Fit);
            Assert.IsNull(denied.Plan);
        }
    }
}
