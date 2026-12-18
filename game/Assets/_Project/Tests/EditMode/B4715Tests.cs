using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakNextDay;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4715Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Stock A = new Stock("A", "K", 1);

        [Test]
        public void LaterSurplusDoesNotEraseFirstOrDeepestShortage()
        {
            var events = new[]
            {
                new Movement("late", "A", "K", 2879, Kind.ReadyReturn, 6),
                new Movement("morning", "A", "K", 1440, Kind.Issue, 2),
                new Movement("next", "A", "K", 1500, Kind.Issue, 3)
            };
            var result = Calculate(Pallets, 1440, 2880, new[] { A }, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Plan[0].Additional);
            Assert.AreEqual(1440L, result.Plan[0].FirstShortageMinute);
            Assert.AreEqual("late", events[0].Id);
        }

        [Test]
        public void ReadyBeforeIssueAndIndependentOrdinalRows()
        {
            var stocks = new[] { new Stock("a", "K", 0), new Stock("A", "k", 0), A };
            var events = new[]
            {
                new Movement("a", "A", "K", 5, Kind.Issue, 3),
                new Movement("z", "A", "K", 5, Kind.ReadyReturn, 2),
                new Movement("b", "A", "k", 5, Kind.Issue, 2)
            };
            var plan = Calculate(Pallets, 5, 6, stocks, events).Plan;
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual("K", plan[0].Opening.BoatTypeId);
            Assert.AreEqual(0, plan[0].Additional);
            Assert.IsNull(plan[0].FirstShortageMinute);
            Assert.AreEqual(2, plan[1].Additional);
            Assert.AreEqual("a", plan[2].Opening.LandingId);
            Assert.AreEqual(0, plan[2].Additional);
            Assert.AreEqual("a", stocks[0].LandingId);
        }

        [Test]
        public void GatePrecedesScenarioAccess()
        {
            var unknown = Calculate(null, 0, 1, null, null);
            var rejected = Calculate(CargoFit.Feature.None, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void InvalidDefinitionsAndWindow()
        {
            var empty = Array.Empty<Movement>();
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, 1, new[] { A }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { A, A }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { new Stock(" ", "K", 0) }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { new Stock("A", "", 0) }, empty));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, 1, new[] { new Stock("A", "K", -1) }, empty));
        }

        [Test]
        public void InvalidMovements()
        {
            void Reject(params Movement[] events) =>
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, 5, 6, new[] { A }, events));
            var m = new Movement("m", "A", "K", 5, Kind.Issue, 1);
            Reject(m, m);
            Reject(new Movement("", "A", "K", 5, Kind.Issue, 1));
            Reject(new Movement("m", "B", "K", 5, Kind.Issue, 1));
            Reject(new Movement("m", "A", "K", 4, Kind.Issue, 1));
            Reject(new Movement("m", "A", "K", 6, Kind.Issue, 1));
            Reject(new Movement("m", "A", "K", 5, Kind.Issue, 0));
            Reject(new Movement("m", "A", "K", 5, (Kind)99, 1));
        }

        [Test]
        public void OverflowOfDeliveryOrReplenishedPeak()
        {
            var large = new Movement("big", "A", "K", 0, Kind.Issue, int.MaxValue);
            var small = new Movement("small", "A", "K", 1, Kind.Issue, 2);
            var back = new Movement("back", "A", "K", 2, Kind.ReadyReturn, int.MaxValue);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 3, new[] { A }, new[] { large, small }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 3, new[] { A }, new[] { small, back, new Movement("extra", "A", "K", 2, Kind.ReadyReturn, 1) }));
        }
    }
}
