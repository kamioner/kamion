using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkBackhaul;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public class B5015Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Route Direct = new Route("return", 8000, 15, 1001, 20, 0, 0);

        private static Route Via(string id, long reward = 100, long minutes = 20,
            long grams = 5000, long ml = 1102, long toll = 30) =>
            new Route(id, 9000, minutes, ml, toll, grams, reward);

        private static (Status Status, Plan? Plan) Pick(params Route[] routes) =>
            Choose(Pallets, 1430, 1450, 5000, 500, Direct, routes);

        private static void NoPlan(Status expected, (Status Status, Plan? Plan) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(false, result.Plan.HasValue);
        }

        [Test]
        public void BestProfitFitsBothLimitsAcrossMidnight()
        {
            var result = Pick(Via("expensive", 110, toll: 70), Via("best"), Via("last", 99));
            Assert.AreEqual(Status.Planned, result.Status);
            var plan = result.Plan.Value;
            Assert.AreEqual("best", plan.Selected.Id);
            Assert.AreEqual(1450L, plan.FinishMinute);
            Assert.AreEqual(551L, plan.FuelGr);
            // 100 - (551 - 501) - (30 - 20). Rounding the delta would give 39.
            Assert.AreEqual(40L, plan.ProfitGr);
        }

        [Test]
        public void RejectsOneMinuteOrGramOver()
        {
            var result = Pick(Via("late", 500, minutes: 21), Via("heavy", 500, grams: 5001),
                Via("ok", 61));
            Assert.AreEqual("ok", result.Plan.Value.Selected.Id);
            Assert.AreEqual(1L, result.Plan.Value.ProfitGr);
        }

        [Test]
        public void ZeroAndLossPreferDirectEvenWithLaterId()
        {
            var plan = Pick(Via("a", 60), Via("b", 59)).Plan.Value;
            Assert.AreEqual("return", plan.Selected.Id);
            Assert.AreEqual(0L, plan.ProfitGr);
            Assert.AreEqual(501L, plan.FuelGr);
            Assert.AreEqual("return", Pick().Plan.Value.Selected.Id);
        }

        [Test]
        public void SavingsCountAndHalfRoundsUpOnDetour()
        {
            var plan = Pick(Via("cheap", 0, ml: 999, toll: 10)).Plan.Value;
            Assert.AreEqual(500L, plan.FuelGr);
            Assert.AreEqual(11L, plan.ProfitGr);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutSortingInput()
        {
            var routes = new[] { Via("a"), Via("Z") };
            Assert.AreEqual("Z", Pick(routes).Plan.Value.Selected.Id);
            Assert.AreEqual("Z", Pick(routes).Plan.Value.Selected.Id);
            Assert.AreEqual("Z", Pick(routes[1], routes[0]).Plan.Value.Selected.Id);
            Assert.AreEqual("a", routes[0].Id);
            Assert.AreEqual("Z", routes[1].Id);
        }

        [Test]
        public void NoTimelyReturnIsInfeasible()
        {
            NoPlan(Status.Infeasible, Choose(Pallets, 1430, 1444, 5000, 500, Direct,
                new[] { Via("late") }));
        }

        [Test]
        public void CargoVerdictComesFirst()
        {
            NoPlan(Status.Unknown, Choose(null, -1, 0, 0, 0, default, null));
            NoPlan(Status.Unknown, Choose((CargoFit.Feature)8, 0, 20, 0, 0, Direct, null));
            NoPlan(Status.Incompatible, Choose(CargoFit.Feature.None, -1, 0, 0, 0, default, null));
            Assert.AreEqual(Status.Planned, Choose(Pallets | CargoFit.Feature.Refrigeration,
                0, 15, 0, 500, Direct, new Route[0]).Status);
        }

        [Test]
        public void RejectsMissingOrRepeatedDefinitionsEvenAfterWinner()
        {
            NoPlan(Status.InvalidData, Pick(null));
            NoPlan(Status.InvalidData, Pick(Via(null)));
            NoPlan(Status.InvalidData, Pick(Via(" ")));
            NoPlan(Status.InvalidData, Pick(Via("return")));
            NoPlan(Status.InvalidData, Pick(Via("x"), Via("x", minutes: 21)));
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            NoPlan(Status.InvalidData, Choose(Pallets, 3, 2, 0, 500, Direct, new Route[0]));
            NoPlan(Status.InvalidData, Choose(Pallets, 0, 20, -1, 500, Direct, new Route[0]));
            NoPlan(Status.InvalidData, Choose(Pallets, 0, 20, 0, -1, Direct, new Route[0]));
            NoPlan(Status.InvalidData, Choose(Pallets, 0, 20, 0, 500, Via("x"), new Route[0]));
            NoPlan(Status.InvalidData, Pick(new Route("x", -1, 1, 1, 1, 1, 1)));
            NoPlan(Status.InvalidData, Pick(Via("x", -1)));
            NoPlan(Status.InvalidData, Pick(Via("x", grams: 0)));
            NoPlan(Status.InvalidData, Pick(Via("x", minutes: -1)));
            NoPlan(Status.InvalidData, Pick(Via("x", toll: -1)));
            NoPlan(Status.InvalidData, Pick(Via("x", ml: -1)));
        }

        [Test]
        public void OverflowNeverWrapsIntoAPlan()
        {
            NoPlan(Status.InvalidData, Pick(Via("x", minutes: long.MaxValue)));
            NoPlan(Status.InvalidData, Pick(Via("x", long.MaxValue, ml: 0)));
            NoPlan(Status.InvalidData, Choose(Pallets, 0, 20, 5000, 1001, Direct,
                new[] { Via("x", ml: long.MaxValue) }));
        }
    }
}
