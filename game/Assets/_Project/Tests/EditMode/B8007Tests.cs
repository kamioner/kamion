using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerDeadline;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes for synthetic teams.
    public sealed class B8007Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void EarlierTeamLimitsDespiteLooseFinalDeadline()
        {
            var route = new[] { new Stop("Z", 10, 5, 100), new Stop("A", 20, 5, 200) };
            var r = Calculate(Pallets, 80, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Cargo);
            Assert.AreEqual(Status.Feasible, r.State);
            Assert.AreEqual(85L, r.Result.Value.LatestDepartureMinute);
            Assert.AreEqual(5L, r.Result.Value.SlackMinutes);
            Assert.AreEqual("Z", r.Result.Value.LimitingTeamId);
        }

        [Test]
        public void LastTeamCountsAllLegsAcrossMidnight()
        {
            var route = new[] { new Stop("B", 10, 5, 1500), new Stop("A", 20, 5, 1460) };
            var r = Calculate(Pallets | CargoFit.Feature.Refrigeration, 1420, route);
            Assert.AreEqual(Status.Feasible, r.State);
            Assert.AreEqual(1420L, r.Result.Value.LatestDepartureMinute);
            Assert.AreEqual(0L, r.Result.Value.SlackMinutes);
            Assert.AreEqual("A", r.Result.Value.LimitingTeamId);
        }

        [Test]
        public void LateDepartureRetainsDeficit()
        {
            var r = Calculate(Pallets, 86, new[] { new Stop("Z", 10, 5, 100) });
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.AreEqual(-1L, r.Result.Value.SlackMinutes);
            Assert.AreEqual(85L, r.Result.Value.LatestDepartureMinute);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesOrder()
        {
            var route = new[] { new Stop("a", 3, 2, 20), new Stop("Z", 4, 1, 25) };
            var r = Calculate(Pallets, 0, route);
            Assert.AreEqual("Z", r.Result.Value.LimitingTeamId);
            Assert.AreEqual(15L, r.Result.Value.LatestDepartureMinute);
            Assert.AreEqual(r, Calculate(Pallets, 0, route));
            Assert.AreEqual("a", route[0].TeamId);
            Assert.AreEqual("Z", route[1].TeamId);
            Assert.AreEqual("A", Calculate(Pallets, 0, new[] {
                new Stop("A", 0, 0, 0), new Stop("a", 0, 0, 0) }).Result.Value.LimitingTeamId);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict verdict)
        {
            var r = Calculate(declared, -1, null);
            Assert.AreEqual(verdict, r.Cargo);
            Assert.AreEqual(Status.CargoBlocked, r.State);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndTimes()
        {
            var valid = new Stop("A", 1, 1, 2);
            Invalid(0, null);
            Invalid(0);
            Invalid(-1, valid);
            Invalid(0, default(Stop));
            Invalid(0, new Stop(" ", 1, 1, 2));
            Invalid(0, new Stop(" A", 1, 1, 2));
            Invalid(0, valid, new Stop("A", 2, 2, 4));
            Invalid(0, new Stop("A", -1, 1, 2));
            Invalid(0, new Stop("A", 1, -1, 2));
            Invalid(0, new Stop("A", 1, 1, -1));
        }

        [Test]
        public void DetectsUnderflowAndAcceptsRepresentableExtremes()
        {
            Invalid(0, new Stop("A", long.MaxValue, 2, 0));
            Invalid(long.MaxValue, new Stop("A", 1, 1, 0));
            var r = Calculate(Pallets, 0, new[] { new Stop("A", long.MaxValue, 1, 0) });
            Assert.AreEqual(Status.Infeasible, r.State);
            Assert.AreEqual(long.MinValue, r.Result.Value.SlackMinutes);
            var max = Calculate(Pallets, long.MaxValue, new[] { new Stop("A", 0, 0, long.MaxValue) });
            Assert.AreEqual(Status.Feasible, max.State);
            Assert.AreEqual("A", max.Result.Value.LimitingTeamId);
        }

        static void Invalid(long now, params Stop[] route)
        {
            var r = Calculate(Pallets, now, route);
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.IsNull(r.Result);
        }
    }
}
