using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RegattaClubBackhaul;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional pallets and club routes.
    public class B9313Tests
    {
        private const CargoFit.Feature Equipped = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesForeignOrderAndInputsAcrossRuns()
        {
            var load = new[] { new Pallet("1", "B"), new Pallet("2", "Z"),
                new Pallet("3", "a"), new Pallet("4", "Z"), new Pallet("5", "B"),
                new Pallet("6", "a") };
            var original = (Pallet[])load.Clone();
            var route = new[] { "Z", "B", "a" };
            var first = Plan(load, route, Equipped);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Success, first.Status);
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, first.TemporaryCounts);
            CollectionAssert.AreEqual(first.TemporaryCounts, Plan(load, route, Equipped).TemporaryCounts);
            CollectionAssert.AreEqual(original, load);
            CollectionAssert.AreEqual(new[] { "Z", "B", "a" }, route);
        }

        [Test]
        public void OneForeignPalletBetweenTwoOwnPallets()
        {
            var load = new[] { new Pallet("1", "A"), new Pallet("2", "a"), new Pallet("3", "A") };
            CollectionAssert.AreEqual(new[] { 1, 0 }, Plan(load, new[] { "A", "a" }, Equipped).TemporaryCounts);
        }

        [Test]
        public void RejectsBadIdsAndReferences()
        {
            var load = new[] { new Pallet("1", "A") };
            var route = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Plan(null, route, Equipped).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(load, null, Equipped).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new[] { load[0], load[0] }, route, Equipped).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new[] { new Pallet(" ", "A") }, route, Equipped).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(new[] { new Pallet("1", null) }, route, Equipped).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(load, new[] { "A", "A" }, Equipped).Status);
            var unknown = Plan(load, new[] { "B" }, Equipped);
            Assert.AreEqual(Outcome.InvalidData, unknown.Status);
            Assert.IsNull(unknown.TemporaryCounts);
        }

        [Test]
        public void MissingDestinationGivesNoPartialPlan()
        {
            var result = Plan(new[] { new Pallet("1", "A"), new Pallet("2", "B") },
                new[] { "B" }, Equipped);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.TemporaryCounts);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.BlockedByFit, unknown.Status);
            Assert.IsNull(unknown.TemporaryCounts);
            var incompatible = Plan(null, null, CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.BlockedByFit, incompatible.Status);
            Assert.IsNull(incompatible.TemporaryCounts);
        }
    }
}
