using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: local resource IDs and completion order, no scene or network.
    public class Wave18BranchDemandTests
    {
        static BranchDemand.Request Start(BranchDemand demand, string expected)
        {
            Assert.IsTrue(demand.TryStart(out var request));
            Assert.AreEqual(expected, request.Id);
            Assert.AreEqual(demand.Revision, request.Revision);
            return request;
        }

        [Test]
        public void LateVillageDoesNotDisplaceCityOrDuplicateApproach()
        {
            var demand = new BranchDemand();
            demand.Select("dojazd", "wieś", "za wsią");
            var approach = Start(demand, "dojazd");
            var village = Start(demand, "wieś");
            demand.Select("dojazd", "miasto", "za miastem");
            Assert.Less(village.Revision, demand.Revision);
            Assert.IsTrue(demand.Complete(village, true));
            Assert.IsTrue(demand.IsReady("wieś"));
            Assert.IsFalse(demand.IsReady("miasto"));
            Start(demand, "miasto");
            Assert.IsTrue(demand.Complete(approach, true));
            Start(demand, "za miastem");
            Assert.IsFalse(demand.TryStart(out _));
        }

        [Test]
        public void ReturnBeforeFirstDownloadFinishesReusesOriginalRequest()
        {
            var demand = new BranchDemand();
            demand.Select("wieś", "za wsią");
            var village = Start(demand, "wieś");
            demand.Select("miasto", "za miastem");
            var city = Start(demand, "miasto");
            demand.Select("wieś", "za wsią");
            Assert.Less(city.Revision, demand.Revision);
            Assert.IsTrue(demand.Complete(city, true));
            Assert.IsFalse(demand.IsReady("wieś"));
            Start(demand, "za wsią");
            Assert.IsTrue(demand.Complete(village, true));
            Assert.IsTrue(demand.IsReady("wieś"));
            Assert.IsFalse(demand.TryStart(out _));
        }

        [Test]
        public void DuplicateCallbackCannotFinishRetry()
        {
            var demand = new BranchDemand();
            demand.Select("S8");
            var first = Start(demand, "S8");
            Assert.IsTrue(demand.Complete(first, false));
            var retry = Start(demand, "S8");
            Assert.IsFalse(demand.Complete(first, true));
            Assert.IsFalse(demand.IsReady("S8"));
            Assert.IsTrue(demand.Complete(retry, true));
            demand.Evict("S8");
            Start(demand, "S8");
        }

        [Test]
        public void LoopReusesBothReadyResources()
        {
            var demand = new BranchDemand();
            string[] visits = { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin", "Białystok", "S8" };
            for (int i = 0; i < visits.Length; i++)
            {
                string id = visits[i];
                Assert.IsTrue(RouteLinks.Applies(id, id));
                demand.Select(id);
                Assert.AreEqual(i + 1, demand.Revision);
                if (i < 5) Assert.IsTrue(demand.Complete(Start(demand, id), true));
                Assert.IsTrue(demand.IsReady(id));
                Assert.IsFalse(demand.TryStart(out _));
                TestContext.WriteLine($"{i} {id} {(i < 5 ? "pobranie" : "gotowe")}");
            }
        }
    }
}
