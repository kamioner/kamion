using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintDeparture;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic route times in simulation minutes.
    public sealed class B4008Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MidnightAndRepeatedPointKeepOnlyTightBounds()
        {
            var route = new[]
            {
                new Visit("1", "early", 5, 5, 1450),
                new Visit("2", "a", 10, 5, 1455),
                new Visit("3", "Z", 5, 5, 1465),
                new Visit("4", "a", 2, 3, 1470),
                new Visit("5", "late", 7, 3, 1510)
            };
            var original = (Visit[])route.Clone();
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, 1430, route);
            Assert.AreEqual(Decision.Feasible, result.Status);
            Assert.AreEqual(1430L, result.LatestStartMinute);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.BindingPointIds);
            CollectionAssert.AreEqual(original, route);
        }

        [Test]
        public void PrintOneMinuteLateKeepsTheoreticalLimit()
        {
            var result = Plan(Pallets, 1431, new[] { new Visit("1", "A", 15, 5, 1450) });
            Assert.AreEqual(Decision.Infeasible, result.Status);
            Assert.AreEqual(1430L, result.LatestStartMinute);
            CollectionAssert.AreEqual(new[] { "A" }, result.BindingPointIds);
        }

        [Test]
        public void NegativeBoundIsInfeasible()
        {
            var result = Plan(Pallets, 0, new[] { new Visit("1", "A", long.MaxValue, 0, 0) });
            Assert.AreEqual(Decision.Infeasible, result.Status);
            Assert.AreEqual(-long.MaxValue, result.LatestStartMinute);
        }

        [Test]
        public void MaximumDeadlineWithZeroDuration()
        {
            var result = Plan(Pallets, 0, new[] { new Visit("1", "A", 0, 0, long.MaxValue) });
            Assert.AreEqual(Decision.Feasible, result.Status);
            Assert.AreEqual(long.MaxValue, result.LatestStartMinute);
            CollectionAssert.AreEqual(new[] { "A" }, result.BindingPointIds);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            AssertNoPlan(Decision.Unknown, Plan(null, -1, null));
            AssertNoPlan(Decision.Unknown, Plan((CargoFit.Feature)9, -1, null));
            AssertNoPlan(Decision.Incompatible, Plan(CargoFit.Feature.None, -1, null));
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, null));
        }

        [Test]
        public void InvalidRouteAndDuplicateVisit()
        {
            var first = new Visit("1", "A", 1, 0, 0);
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, -1, new[] { first }));
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, new Visit[0]));
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, new[] { first, new Visit("1", "B", 0, 0, 1) }));
        }

        [TestCase("", "A", 0, 0, 0)]
        [TestCase("1", " ", 0, 0, 0)]
        [TestCase(null, "A", 0, 0, 0)]
        [TestCase("1", "A", -1, 0, 0)]
        [TestCase("1", "A", 0, -1, 0)]
        [TestCase("1", "A", 0, 0, -1)]
        public void InvalidVisit(string id, string point, int drive, int service, int deadline)
        {
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, new[] { new Visit(id, point, drive, service, deadline) }));
        }

        [Test]
        public void OverflowInVisitOrAcrossVisits()
        {
            var first = new Visit("1", "A", long.MaxValue, 0, 0);
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, new[] { new Visit("1", "A", long.MaxValue, 1, 0) }));
            AssertNoPlan(Decision.InvalidData, Plan(Pallets, 0, new[] { first, new Visit("2", "A", 1, 0, 0) }));
        }

        static void AssertNoPlan(Decision expected, Result result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.LatestStartMinute);
            Assert.IsEmpty(result.BindingPointIds);
        }
    }
}
