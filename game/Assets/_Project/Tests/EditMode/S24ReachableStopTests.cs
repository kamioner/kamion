using NUnit.Framework;
using static Game.Core.Navigation.ReachableStop;

namespace Game.Tests
{
    public class S24ReachableStopTests
    {
        // WORKING_VALUE: synthetic directed graph from Białystok via S8 and DW671 to Tykocin.
        // Each row adds one main road edge and a separate parking spur.
        static Candidate[] Route() => new[]
        {
            new Candidate(1000, 0.1m, 0.1m, true),  // S8
            new Candidate(1100, 0.1m, 0.0m, false), // opposite carriageway, no connector
            new Candidate(2000, 0.1m, 0.5m, true),  // S8 exit
            new Candidate(3000, 0.1m, 0.2m, true),  // DW671
            new Candidate(4000, 0.1m, 0.2m, true),  // Tykocin
        };

        [Test]
        public void ExactBudgetIncludesOnlyTheChosenSpur()
        {
            var route = Route();
            var costs = new Estimate[route.Length];
            int last = FindLast(route, 0.6m, costs, out int count);
            Assert.AreEqual(route.Length, count);
            for (int i = 0; i < count; i++)
            {
                TestContext.WriteLine($"WORKING_VALUE {route[i].DistanceM} m: road={costs[i].CumulativeLitres} L, " +
                    $"approach={costs[i].ApproachLitres} L, access={route[i].HasAccess}, reachable={costs[i].Reachable}");
                Assert.AreEqual((i + 1) * 0.1m, costs[i].CumulativeLitres);
                Assert.AreEqual(route[i].ApproachLitres, costs[i].ApproachLitres);
                Assert.AreEqual(i == 0 || i == 3, costs[i].Reachable);
            }
            Assert.AreEqual(3, last);
            Assert.AreEqual(0, FindLast(route, 0.599m, costs, out _));
            Assert.AreEqual(0, FindLast(route, 0.2m, costs, out _));
        }

        [Test]
        public void NoReachableStopWithCompleteData()
        {
            var route = Route();
            Assert.AreEqual(-1, FindLast(route, 0.199m, new Estimate[route.Length], out int count));
            Assert.AreEqual(route.Length, count);
            Assert.AreEqual(-1, FindLast(new Candidate[0], 1m, new Estimate[0], out count));
            Assert.AreEqual(0, count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MissingCostEndsForecastBeforeGap(bool missingRoad)
        {
            var route = Route();
            route[2] = new Candidate(2000, missingRoad ? (decimal?)null : 0.1m,
                missingRoad ? 0.5m : (decimal?)null, true);
            Assert.AreEqual(0, FindLast(route, 1m, new Estimate[route.Length], out int count));
            Assert.AreEqual(2, count);
        }
    }
}
