using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomRelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: syntetyczne minuty i identyfikatory pracowni.
    public class B5310Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void WaitsThenCompletesExactlyAtClassStart()
        {
            var plan = Plan(Pallets | CargoFit.Feature.LooseBulk, 10,
                new[] { new Leg("B", 5, 20, 3, 23), new Leg("A", 2, 25, 4, 30) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Verdict);
            Assert.AreEqual(Outcome.OnTime, plan.Result.Status);
            Assert.AreEqual(2, plan.Result.Stops.Count);
            Check(plan.Result.Stops[0], "B", 15, 5, 23, 0);
            Check(plan.Result.Stops[1], "A", 25, 0, 29, 0);
        }

        [Test]
        public void CrossesMidnightAndLateOpeningAbsorbsDelay()
        {
            var route = new[] {
                new Leg("Z", 12, 1400, 6, 1445),
                new Leg("A", 2, 1460, 4, 1464)
            };
            var early = Plan(Pallets, 1427, route).Result;
            var late = Plan(Pallets, 1430, route).Result;
            Assert.AreEqual(Outcome.OnTime, early.Status);
            Assert.AreEqual(Outcome.Infeasible, late.Status);
            Check(late.Stops[0], "Z", 1442, 0, 1448, 3);
            Check(late.Stops[1], "A", 1450, 10, 1464, 0);
            Check(early.Stops[1], "A", 1447, 13, 1464, 0);
        }

        [Test]
        public void ImpossibleOpeningStillPropagatesActualCompletion()
        {
            var result = Plan(Pallets, 0, new[] {
                new Leg("B", 0, 10, 2, 9), new Leg("A", 3, 0, 1, 15)
            }).Result;
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Check(result.Stops[0], "B", 0, 10, 12, 3);
            Check(result.Stops[1], "A", 15, 0, 16, 1);
        }

        [Test]
        public void EqualTimesKeepInputOrderAndOrdinalIdsAcrossRuns()
        {
            var route = new[] { new Leg("a", 0, 0, 0, 0), new Leg("A", 0, 0, 0, 0) };
            var original = (Leg[])route.Clone();
            var first = Plan(Pallets, 0, route).Result;
            var again = Plan(Pallets, 0, route).Result;
            Assert.AreEqual(Outcome.OnTime, first.Status);
            Assert.AreEqual(first.Status, again.Status);
            CollectionAssert.AreEqual(original, route);
            CollectionAssert.AreEqual(first.Stops, again.Stops);
            Assert.AreEqual("a", first.Stops[0].Id);
            Assert.AreEqual("A", first.Stops[1].Id);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void CargoGatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var plan = Plan(declared, -1, null);
            Assert.AreEqual(expected, plan.Verdict);
            Assert.IsNull(plan.Result);
            Assert.IsNull(Plan(declared, 0, new[] { new Leg("A", 1, 0, 1, 2) }).Result);
        }

        [TestCase(null, 0, 0, 0, 0)]
        [TestCase(" ", 0, 0, 0, 0)]
        [TestCase(" A", 0, 0, 0, 0)]
        [TestCase("B", 0, 0, 0, 0)]
        [TestCase("A", -1, 0, 0, 0)]
        [TestCase("A", 0, -1, 0, 0)]
        [TestCase("A", 0, 0, -1, 0)]
        [TestCase("A", 0, 0, 0, -1)]
        public void InvalidLegDiscardsLatePrefix(string id, int drive, int open, int service, int deadline)
        {
            Invalid(0, new Leg("B", 1, 0, 1, 0), new Leg(id, drive, open, service, deadline));
        }

        [Test]
        public void RejectsMissingRouteAndNegativeDeparture()
        {
            Invalid(0, null);
            Invalid(0);
            Invalid(-1, new Leg("A", 0, 0, 0, 0));
        }

        [Test]
        public void ChecksBothAdditionsWithoutRejectingLastMinute()
        {
            const long max = long.MaxValue;
            Invalid(max, new Leg("A", 1, 0, 0, max));
            Invalid(0, new Leg("A", 0, max, 1, max));
            var result = Plan(Pallets, max - 2, new[] { new Leg("A", 1, 0, 1, max) }).Result;
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Check(result.Stops[0], "A", max - 1, 0, max, 0);
        }

        private static void Invalid(long start, params Leg[] legs)
        {
            var result = Plan(Pallets, start, legs).Result;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsEmpty(result.Stops);
        }

        private static void Check(Stop stop, string id, long arrival, long wait, long end, long late)
        {
            Assert.AreEqual(id, stop.Id);
            Assert.AreEqual(arrival, stop.Arrival);
            Assert.AreEqual(wait, stop.WaitMinutes);
            Assert.AreEqual(end, stop.Completion);
            Assert.AreEqual(late, stop.LateMinutes);
        }
    }
}
