using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageFeedStock;

namespace Game.Tests.EditMode
{
    // Fictional scenarios: WORKING_VALUE.
    public class B8901Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CarriesStockInRouteOrderWithoutChangingInput()
        {
            var route = new[] { new Stop("Z", 4), new Stop("A", 9), new Stop("a", 3) };
            var result = Calculate(Pallets, 10, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2L, result.Load.Cartons);
            Assert.AreEqual(3, result.Load.Stops.Count);
            Assert.AreEqual(("Z", 16L), result.Load.Stops[0]);
            Assert.AreEqual(("A", 7L), result.Load.Stops[1]);
            Assert.AreEqual(("a", 4L), result.Load.Stops[2]);
            var repeat = Calculate(Pallets, 10, route);
            Assert.AreEqual(result.Load.Cartons, repeat.Load.Cartons);
            for (int i = 0; i < route.Length; i++)
            {
                Assert.AreEqual(result.Load.Stops[i], repeat.Load.Stops[i]);
                Assert.AreEqual("ZAa"[i].ToString(), route[i].Id);
                Assert.AreEqual(new[] { 4, 9, 3 }[i], route[i].Portions);
            }
        }

        [Test]
        public void TwoStopsUseExactlyOneCarton()
        {
            var plan = Calculate(Pallets, 10, new[] { new Stop("B", 6), new Stop("A", 4) }, 1).Load;
            Assert.AreEqual(1L, plan.Cartons);
            Assert.AreEqual(("B", 4L), plan.Stops[0]);
            Assert.AreEqual(("A", 0L), plan.Stops[1]);
        }

        [Test]
        public void RejectsInvalidScenarios()
        {
            var valid = new[] { new Stop("A", 1) };
            Invalid(0, valid);
            Invalid(-1, valid);
            Invalid(1, null);
            Invalid(1, new Stop[0]);
            Invalid(1, new[] { default(Stop) });
            Invalid(1, new[] { new Stop(" ", 1) });
            Invalid(1, new[] { new Stop("A", -1) });
            Invalid(1, new[] { valid[0], valid[0] });
            Invalid(1, valid, -1);
        }

        private static void Invalid(int size, Stop[] route, long? limit = null)
        {
            var result = Calculate(Pallets, size, route, limit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void RequiresPalletsBeforePlanning()
        {
            var route = new[] { new Stop("A", 1) };
            var unknown = Calculate(null, 1, route);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Unavailable, unknown.Status);
            Assert.IsNull(unknown.Load);
            var missing = Calculate(CargoFit.Feature.None, 1, route);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Unavailable, missing.Status);
            Assert.IsNull(missing.Load);
        }

        [Test]
        public void ShortageIsInfeasible()
        {
            var result = Calculate(Pallets, 10, new[] { new Stop("A", 11) }, 1);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void ZeroDemandNeedsNoStock()
        {
            var plan = Calculate(Pallets, 10, new[] { new Stop("A", 0) }, 0).Load;
            Assert.AreEqual(0L, plan.Cartons);
            Assert.AreEqual(("A", 0L), plan.Stops[0]);
        }

        [Test]
        public void CountsBeyondInt32()
        {
            var route = new[] { new Stop("A", 1), new Stop("B", int.MaxValue) };
            Assert.AreEqual(2147483648L, Calculate(Pallets, 1, route).Load.Cartons);
            var plan = Calculate(Pallets, int.MaxValue, route).Load;
            Assert.AreEqual(2L, plan.Cartons);
            Assert.AreEqual(("A", 4294967293L), plan.Stops[0]);
            Assert.AreEqual(("B", 2147483646L), plan.Stops[1]);
        }
    }
}
