using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragColourSwap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional route and colour set IDs.
    public class B9209Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesMaximumWhenGreedyWouldBlockB()
        {
            var result = Solve(Pallets, new[] { "x", "y" },
                new[] { new Route("A", "x", "y"), new Route("B", "x") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(2, result.Served);
            Assert.AreEqual(("A", "y"), result.Plan[0]);
            Assert.AreEqual(("B", "x"), result.Plan[1]);
        }

        [Test]
        public void OrdinalTiesAndMissingLastAreRepeatable()
        {
            var sets = new[] { "a", "Z" };
            var routes = new[] { new Route("b", sets), new Route("a", sets), new Route("Z", sets) };
            for (int i = 0; i < 2; i++)
            {
                var result = Solve(Pallets, sets, routes);
                Assert.AreEqual(Outcome.Partial, result.Status);
                Assert.AreEqual(2, result.Served);
                Assert.AreEqual(("Z", "Z"), result.Plan[0]);
                Assert.AreEqual(("a", "a"), result.Plan[1]);
                Assert.AreEqual(("b", (string)null), result.Plan[2]);
            }
            Assert.AreEqual("a", sets[0]);
            Assert.AreEqual("b", routes[0].Id);
        }

        [Test]
        public void NoAllowedSetsIsInfeasible()
        {
            var result = Solve(Pallets, new string[0], new[] { new Route("A") });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Served);
            Assert.AreEqual(null, result.Plan[0].SetId);
        }

        [Test]
        public void RejectsMalformedScenarios()
        {
            var sets = new[] { "x" };
            var route = new Route("A", "x");
            foreach (var result in new[]
            {
                Solve(Pallets, null, new[] { route }),
                Solve(Pallets, sets, null),
                Solve(Pallets, new[] { "x", "x" }, new[] { route }),
                Solve(Pallets, new[] { " " }, new Route[0]),
                Solve(Pallets, sets, new[] { route, route }),
                Solve(Pallets, sets, new[] { new Route("", "x") }),
                Solve(Pallets, sets, new[] { new Route("A", null) }),
                Solve(Pallets, sets, new[] { new Route("A", "y") }),
                Solve(Pallets, sets, new[] { new Route("A", "x", "x") })
            })
            {
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Plan);
            }
        }

        [Test]
        public void ChecksCargoBeforeScenario()
        {
            var unknown = Solve(null, null, null);
            var incompatible = Solve(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.AreEqual(null, unknown.Plan);
            Assert.AreEqual(null, incompatible.Plan);
        }
    }
}
