using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletRedirect;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B7714Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        private static Plant Site(string id = "B", long payout = 100, long cost = 30) =>
            new Plant
            {
                Id = id, ColorIds = new[] { "green", "clear" }, CapacityG = 500,
                TravelMinutes = 7, WaitMinutes = 3, UnloadMinutes = 5,
                OpenMinute = 1440, CloseMinute = 1448,
                PayoutGr = payout, DetourCostGr = cost
            };

        private static (CargoFit.Verdict Fit, Status State, Plan? Result) Select(params Plant[] sites) =>
            Choose(Bulk, "R", "green", 500, 1430, sites);

        [Test]
        public void ExactCapacityAndClosingAcrossMidnight()
        {
            var result = Select(Site("R", 500), Site("A", 150, 100), Site());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Selected, result.State);
            var plan = result.Result.Value;
            Assert.AreEqual("B", plan.PlantId);
            Assert.AreEqual(1437L, plan.ArrivalMinute);
            Assert.AreEqual(1443L, plan.StartMinute);
            Assert.AreEqual(1448L, plan.EndMinute);
            Assert.AreEqual(70L, plan.NetGr);
        }

        [Test]
        public void LeastLossWins()
        {
            var plan = Select(Site("A", 0, long.MaxValue), Site("B", 3, 5)).Result.Value;
            Assert.AreEqual("B", plan.PlantId);
            Assert.AreEqual(-2L, plan.NetGr);
        }

        [Test]
        public void EarlierEndThenOrdinalIsRepeatable()
        {
            var late = Site("A");
            late.TravelMinutes = 11;
            late.CloseMinute++;
            var sites = new[] { late, Site("a"), Site("Z") };
            var first = Select(sites).Result.Value;
            Assert.AreEqual("Z", first.PlantId);
            Assert.AreEqual(first, Select(sites).Result.Value);
            Assert.AreEqual(first, Select(sites[2], sites[0], sites[1]).Result.Value);
            Assert.AreEqual(late, sites[0]);
            Assert.AreEqual("a", sites[1].Id);
            Assert.AreEqual("green", sites[2].ColorIds[0]);
        }

        [Test]
        public void NoAlternativeFits()
        {
            var heavy = Site("H");
            heavy.CapacityG--;
            var wrong = Site("W");
            wrong.ColorIds = new[] { "Green" };
            var late = Site("L");
            late.WaitMinutes++;
            var result = Select(heavy, wrong, late, Site("R"));
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual(null, result.Result);
            Assert.AreEqual(Status.Infeasible, Select().State);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Choose(declared, null, null, 0, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Status.CargoBlocked, result.State);
            Assert.AreEqual(null, result.Result);
        }

        [Test]
        public void RejectsBadRequest()
        {
            Assert.AreEqual(Status.InvalidData, Select(null).State);
            Assert.AreEqual(Status.InvalidData, Choose(Bulk, " ", "green", 1, 0, new Plant[0]).State);
            Assert.AreEqual(Status.InvalidData, Choose(Bulk, "R", "", 1, 0, new Plant[0]).State);
            Assert.AreEqual(Status.InvalidData, Choose(Bulk, "R", "green", 0, 0, new Plant[0]).State);
            Assert.AreEqual(Status.InvalidData, Choose(Bulk, "R", "green", 1, -1, new Plant[0]).State);
        }

        [Test]
        public void ValidWinnerCannotHideInvalidDefinitions()
        {
            Invalid(null);
            Invalid(Site());
            Invalid(Site(" "));
            Invalid(Site("X", -1));
            Invalid(Site("X", 1, -1));
            var duplicate = Site("X");
            duplicate.ColorIds = new[] { "green", "green" };
            Invalid(duplicate);
            var bad = Site("X");
            bad.UnloadMinutes = 0;
            Invalid(bad);
            var empty = Site("X");
            empty.CloseMinute = empty.OpenMinute;
            Invalid(empty);
        }

        [Test]
        public void OverflowAtEachTimeAddition()
        {
            var travel = Site("T");
            travel.TravelMinutes = long.MaxValue;
            Invalid(travel);
            var queue = Site("Q");
            queue.WaitMinutes = long.MaxValue;
            Invalid(queue);
            var unload = Site("U");
            unload.UnloadMinutes = long.MaxValue;
            Invalid(unload);
        }

        private static void Invalid(Plant plant)
        {
            var result = Select(Site(), plant);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(null, result.Result);
        }
    }
}
