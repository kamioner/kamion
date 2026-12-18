using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoStops;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes in simulation minutes.
    public class B6207Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void MidnightWaitAndExactClosing()
        {
            var route = new[] { new Stop("Z", 8, 1445, 1450, 5), new Stop("A", 4, 1440, 1456, 2) };
            var r = Evaluate(1430, route, Both);
            Assert.AreEqual(Outcome.Feasible, r.Status);
            Assert.AreEqual(2, r.Visits.Count);
            Assert.AreEqual(1438L, r.Visits[0].Arrival);
            Assert.AreEqual(7L, r.Visits[0].WaitMinutes);
            Assert.AreEqual(1445L, r.Visits[0].ServiceStart);
            Assert.AreEqual(1450L, r.Visits[0].Finish);
            Assert.AreEqual(1454L, r.Visits[1].Arrival);
            Assert.AreEqual(0L, r.Visits[1].WaitMinutes);
            Assert.AreEqual(1456L, r.Visits[1].Finish);
            Assert.AreEqual(null, r.FirstLateId);
            Assert.AreEqual(0L, r.LateMinutes);
        }

        [Test]
        public void FirstOverrunInRouteOrderIsRepeatable()
        {
            var route = new[] { new Stop("B", 0, 0, 4, 4), new Stop("Z", 2, 0, 8, 3),
                new Stop("A", 1, 0, 8, 2) };
            var copy = (Stop[])route.Clone();
            var r = Evaluate(0, route, Both);
            Assert.AreEqual(Outcome.Late, r.Status);
            Assert.AreEqual("Z", r.FirstLateId);
            Assert.AreEqual(1L, r.LateMinutes);
            Assert.AreEqual(12L, r.Visits[2].Finish);
            var repeat = Evaluate(0, route, Both);
            Assert.AreEqual(r.Status, repeat.Status);
            Assert.AreEqual(r.FirstLateId, repeat.FirstLateId);
            Assert.AreEqual(r.LateMinutes, repeat.LateMinutes);
            for (int i = 0; i < route.Length; i++)
            {
                Assert.AreEqual(copy[i], route[i]);
                Assert.AreEqual(r.Visits[i], repeat.Visits[i]);
            }
        }

        [Test]
        public void ArrivalAtClosingIsLate()
        {
            var r = Evaluate(5, new[] { new Stop("S", 0, 0, 5, 2) }, Both);
            Assert.AreEqual(Outcome.Late, r.Status);
            Assert.AreEqual(2L, r.LateMinutes);
        }

        [Test]
        public void CargoGatePrecedesRouteValidation()
        {
            var route = new[] { new Stop("S", 0, 0, 1, 1) };
            Assert.AreEqual(Outcome.Unknown, Evaluate(-1, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Evaluate(0, route, (CargoFit.Feature)8).Status);
            Assert.AreEqual(0, Evaluate(0, route, null).Visits.Count);
            foreach (var feature in new[] { CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration,
                CargoFit.Feature.None })
            {
                Assert.AreEqual(Outcome.Incompatible, Evaluate(-1, null, feature).Status);
                Assert.AreEqual(0, Evaluate(0, route, feature).Visits.Count);
            }
            Assert.AreEqual(Outcome.Feasible, Evaluate(0, route, Both).Status);
        }

        [Test]
        public void RejectsInvalidInputsEvenAfterLateStop()
        {
            var s = new Stop("S", 0, 0, 1, 2);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(-1, new[] { s }, Both).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(0, null, Both).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(0, new Stop[0], Both).Status);
            foreach (var bad in new[] { s, new Stop(null, 0, 0, 1, 1), new Stop(" ", 0, 0, 1, 1),
                new Stop(" x", 0, 0, 1, 1), new Stop("x", -1, 0, 1, 1), new Stop("x", 0, -1, 1, 1),
                new Stop("x", 0, 1, 1, 1), new Stop("x", 0, 2, 1, 1), new Stop("x", 0, 0, 1, 0),
                new Stop("x", 0, 0, 1, -1) })
            {
                var r = Evaluate(0, new[] { s, bad }, Both);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.AreEqual(0, r.Visits.Count);
            }
            Assert.AreEqual(Outcome.Late, Evaluate(0, new[] { s, new Stop("s", 0, 0, 4, 1) }, Both).Status);
        }

        [Test]
        public void ChecksBothAdditionsAtLongLimit()
        {
            var route = new[] { new Stop("S", 1, 0, long.MaxValue, 1) };
            Assert.AreEqual(Outcome.Feasible, Evaluate(long.MaxValue - 2, route, Both).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(long.MaxValue - 1, route, Both).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(long.MaxValue, route, Both).Status);
        }
    }
}
