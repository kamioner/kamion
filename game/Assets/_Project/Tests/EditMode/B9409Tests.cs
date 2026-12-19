using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LetterpressFormRelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B9409Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        private static Workshop[] Route(long secondOpen) => new[]
        {
            new Workshop("Z", 5, 20, 10, 7, 2),
            new Workshop("A", secondOpen, 46, 6, 4, 1),
            new Workshop("a", 30, 50, 9, 3, 8)
        };

        [Test]
        public void EndsAtBoundaryAndKeepsInputOrder()
        {
            var route = Route(25);
            var legs = new long[] { 3, 2 };
            var result = Plan(Load, 10, route, legs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual(new long[] { 10, 29, 41 }, result.Starts);
            Assert.AreEqual(null, result.FirstMissedId);
            Assert.AreEqual(0L, result.LateMinutes);
            Assert.AreEqual(result.Starts, Plan(Load, 10, route, legs).Starts);
            Assert.AreEqual(Route(25), route);
            Assert.AreEqual(new long[] { 3, 2 }, legs);
        }

        [Test]
        public void WaitingAtSecondConsumesThirdWindow()
        {
            var result = Plan(Load, 10, Route(40), new long[] { 3, 2 });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(new long[] { 10, 40, 52 }, result.Starts);
            Assert.AreEqual("a", result.FirstMissedId);
            Assert.AreEqual(11L, result.LateMinutes);
        }

        [Test]
        public void ReportsFirstMissEvenIfNextIsWorse()
        {
            var result = Plan(Load, 11, Route(40), new long[] { 3, 2 });
            Assert.AreEqual("Z", result.FirstMissedId);
            Assert.AreEqual(1L, result.LateMinutes);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            var unknown = Plan(null, -1, null, null);
            var incompatible = Plan(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Cargo);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.AreEqual(Outcome.CargoRejected, incompatible.Status);
            Assert.AreEqual(0, unknown.Starts.Count);
            Assert.AreEqual(0, incompatible.Starts.Count);
        }

        [Test]
        public void InvalidInputDiscardsPartialPlan()
        {
            var route = Route(25);
            Assert.AreEqual(Outcome.InvalidData, Plan(Load, 0, route, new long[1]).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Load, 0, route, new long[] { 1, -1 }).Status);
            route[2] = route[0];
            var duplicate = Plan(Load, 11, route, new long[2]);
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.AreEqual(0, duplicate.Starts.Count);
            route[2] = new Workshop("B", 8, 8, 1, 0, 0);
            Assert.AreEqual(Outcome.InvalidData, Plan(Load, 0, route, new long[2]).Status);
        }

        [Test]
        public void RejectsOverflowInTransferAndShow()
        {
            var legs = new long[] { long.MaxValue, 0 };
            Assert.AreEqual(Outcome.InvalidData, Plan(Load, 0, Route(25), legs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Load, long.MaxValue, Route(25), new long[2]).Status);
        }
    }
}
