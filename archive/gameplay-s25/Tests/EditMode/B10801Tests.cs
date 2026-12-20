using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishAugerMatch;

namespace Game.Tests.EditMode
{
    // Fictional scenario values: WORKING_VALUE.
    public class B10801Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Station Site(string id = "S", int max = 150, int demand = 1) =>
            new Station { Id = id, MinMm = 100, MaxMm = max, Demand = demand, BladeType = "T" };

        private static Auger Tool(string id, int mm, string type = "T", bool damaged = false) =>
            new Auger { Id = id, DiameterMm = mm, BladeType = type, Damaged = damaged };

        [Test]
        public void ReportsExactSelectionAndRejections()
        {
            var result = Match(Pallets, new[] { Site(demand: 2) }, new[] {
                Tool("z", 101), Tool("a", 100), Tool("B", 125), Tool("d", 90, "X", true),
                Tool("x", 160, "X"), Tool("h", 151), Tool("f", 99) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(1, result.Rows.Count);
            var row = result.Rows[0];
            Assert.AreEqual("S", row.StationId);
            Assert.AreEqual(0, row.Shortage);
            Assert.AreEqual(new[] { "B", "a" }, row.Assigned);
            Assert.AreEqual(new[] { "d" }, row.Damaged);
            Assert.AreEqual(new[] { "x" }, row.WrongType);
            Assert.AreEqual(new[] { "f", "h" }, row.OutOfRange);
        }

        [Test]
        public void UpperLimitCoversDemand()
        {
            var result = Match(Pallets, new[] { Site() }, new[] { Tool("A", 150) });
            Assert.AreEqual(Outcome.Covered, result.Status);
            Assert.AreEqual(new[] { "A" }, result.Rows[0].Assigned);
            Assert.AreEqual(0, result.Rows[0].Shortage);
        }

        [Test]
        public void ReassignsRepeatablyWithoutSortingInputs()
        {
            var sites = new[] { Site("b", 100), Site("A") };
            var stock = new[] { Tool("y", 140), Tool("x", 100) };
            for (int i = 0; i < 2; i++)
            {
                var result = Match(Pallets, sites, stock);
                Assert.AreEqual(Outcome.Covered, result.Status);
                Assert.AreEqual("A", result.Rows[0].StationId);
                Assert.AreEqual(new[] { "y" }, result.Rows[0].Assigned);
                Assert.AreEqual("b", result.Rows[1].StationId);
                Assert.AreEqual(new[] { "x" }, result.Rows[1].Assigned);
                Assert.AreEqual(new[] { "y" }, result.Rows[1].OutOfRange);
            }
            Assert.AreEqual("b", sites[0].Id);
            Assert.AreEqual("y", stock[0].Id);
            Assert.AreEqual(1, sites[0].Demand);
        }

        [Test]
        public void ShortageDoesNotReuseStockOrOverflow()
        {
            var result = Match(Pallets, new[] { Site("B", demand: int.MaxValue),
                Site("A", demand: int.MaxValue) }, new[] { Tool("x", 100) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(int.MaxValue - 1, result.Rows[0].Shortage);
            Assert.AreEqual(int.MaxValue, result.Rows[1].Shortage);
            Assert.AreEqual(0, result.Rows[1].Assigned.Count);
            Assert.AreEqual(Outcome.Infeasible, Match(Pallets, new[] { Site() }, new Auger[0]).Status);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var sites = new[] { Site() };
            var stock = new[] { Tool("x", 100) };
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, null, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Site(" ") }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Site(), Site() }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Site(max: 99) }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, new[] { Site(demand: 0) }, stock).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, sites, new[] { Tool("x", 0) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Match(Pallets, sites, new[] { Tool("x", 100, "") }).Status);
            var duplicate = Match(Pallets, sites, new[] { stock[0], Tool("x", 120) });
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsNull(duplicate.Rows);
        }

        [Test]
        public void ChecksPalletsBeforeInput()
        {
            var unknown = Match(null, null, null);
            var incompatible = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Rows);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(incompatible.Rows);
        }
    }
}
