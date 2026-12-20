using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraShuttle;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario data below.
    public class B4513Tests
    {
        static Pickup A => new Pickup("A", 2, 10, 100, 3);
        static Pickup B => new Pickup("B", 3, 0, 100, 2);
        static Leg[] Roads(int ab = 2, int ba = 20) => new[]
        {
            new Leg("D", "A", 4, 10), new Leg("A", "D", 1, 8),
            new Leg("D", "B", 2, 7), new Leg("B", "D", 6, 9),
            new Leg("A", "B", 5, ab), new Leg("B", "A", 3, ba)
        };

        static (CargoFit.Verdict Fit, Status State, Plan Route) Run(
            int capacity = 5, Pickup? a = null, Pickup? b = null, Leg[] roads = null,
            int start = 0, int unload = 4, string depot = "D") =>
            Choose(CargoFit.Feature.Pallets, depot, a ?? A, b ?? B, roads ?? Roads(),
                start, capacity, unload);

        [Test]
        public void WaitAndFinishExactlyAtClose()
        {
            var result = Run(b: new Pickup("B", 3, 0, 20, 2));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Planned, result.State);
            Assert.AreEqual(21L, result.Route.Meters);
            var v = result.Route.Visits;
            Assert.AreEqual(3, v.Count);
            Assert.AreEqual(("A", 4L, 10L, 13L, 2),
                (v[0].Id, v[0].Arrival, v[0].ServiceStart, v[0].Departure, v[0].PalletsAfter));
            Assert.AreEqual(("B", 18L, 20L, 5),
                (v[1].Id, v[1].Arrival, v[1].Departure, v[1].PalletsAfter));
            Assert.AreEqual(("D", 26L, 30L, 0),
                (v[2].Id, v[2].Arrival, v[2].Departure, v[2].PalletsAfter));
        }

        [Test]
        public void OneMinuteLateForcesReverse()
        {
            var plan = Run(b: new Pickup("B", 3, 0, 19, 2), roads: Roads(2, 8)).Route;
            Assert.AreEqual("B", plan.Visits[0].Id);
            Assert.AreEqual(23L, plan.Meters);
        }

        [Test]
        public void ShorterReverseWinsEvenWhenBothFit()
        {
            var plan = Run(roads: Roads(2, 1)).Route;
            Assert.AreEqual(16L, plan.Meters);
            Assert.AreEqual("B", plan.Visits[0].Id);
        }

        [Test]
        public void ForcedSplitResetsLoadAndUsesOrdinalTie()
        {
            var plan = Run(3, B, A).Route;
            Assert.AreEqual(true, plan.Split);
            Assert.AreEqual(34L, plan.Meters);
            var v = plan.Visits;
            Assert.AreEqual(("A", "D", "B", "D"), (v[0].Id, v[1].Id, v[2].Id, v[3].Id));
            Assert.AreEqual((14L, 18L, 0), (v[1].Arrival, v[1].Departure, v[1].PalletsAfter));
            Assert.AreEqual((20L, 3, 32L), (v[2].Arrival, v[2].PalletsAfter, v[3].Departure));
        }

        [Test]
        public void OnlyReverseSplitFitsUntilUnloadTakesOneMinuteLonger()
        {
            var a = new Pickup("A", 2, 0, 21, 3);
            var b = new Pickup("B", 3, 0, 4, 2);
            var plan = Run(3, a, b).Route;
            Assert.AreEqual(true, plan.Split);
            Assert.AreEqual("B", plan.Visits[0].Id);
            Assert.AreEqual(21L, plan.Visits[2].Departure);
            Assert.AreEqual(Status.Infeasible, Run(3, a, b, unload: 5).State);
        }

        [Test]
        public void SplitCanWinOnMetersAlone()
        {
            var plan = Run(roads: Roads(40, 40)).Route;
            Assert.AreEqual(34L, plan.Meters);
            Assert.AreEqual(true, plan.Split);
        }

        [Test]
        public void EqualDistancePreservesInputsAndPrefersCombined()
        {
            var roads = Roads(15, 19);
            var copy = (Leg[])roads.Clone();
            var plan = Run(5, B, A, roads).Route;
            Assert.AreEqual("A", plan.Visits[0].Id);
            Assert.AreEqual(false, plan.Split);
            Assert.AreEqual(copy, roads);
        }

        [Test]
        public void ImpossibleLoadOrServiceIsValidData()
        {
            var result = Run(2);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsNull(result.Route);
            Assert.AreEqual(Status.Infeasible, Run(a: new Pickup("A", 1, 10, 11, 2)).State);
            Assert.AreEqual(Status.Infeasible, Run(start: 100).State);
        }

        [Test]
        public void UnknownSkipsRouting()
        {
            var r = Choose(null, null, default, default, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Fit);
            Assert.AreEqual(Status.Blocked, r.State);
            Assert.IsNull(r.Route);
        }

        [Test]
        public void IncompatibleSkipsRouting()
        {
            var r = Choose(CargoFit.Feature.None, "D", A, B, Roads(), 0, 5, 4);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Fit);
            Assert.AreEqual(Status.Blocked, r.State);
            Assert.IsNull(r.Route);
        }

        [Test]
        public void InvalidIdsAndRanges()
        {
            Assert.AreEqual(Status.InvalidData, Run(depot: " ").State);
            Assert.AreEqual(Status.InvalidData, Run(depot: "A").State);
            Assert.AreEqual(Status.InvalidData, Run(b: A).State);
            Assert.AreEqual(Status.InvalidData, Run(a: new Pickup("", 1, 0, 1, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(a: new Pickup("A", 0, 0, 1, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(a: new Pickup("A", 1, -1, 1, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(a: new Pickup("A", 1, 2, 1, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(a: new Pickup("A", 1, 0, 1, -1)).State);
            Assert.AreEqual(Status.InvalidData, Run(0).State);
            Assert.AreEqual(Status.InvalidData, Run(start: -1).State);
            Assert.AreEqual(Status.InvalidData, Run(unload: -1).State);
        }

        [Test]
        public void RejectBrokenDirectedGraph()
        {
            var roads = Roads();
            roads[0] = roads[1];
            Assert.AreEqual(Status.InvalidData, Run(roads: roads).State);
            roads[0] = new Leg("X", "A", 1, 1);
            Assert.AreEqual(Status.InvalidData, Run(roads: roads).State);
            roads[0] = new Leg("D", "D", 1, 1);
            Assert.AreEqual(Status.InvalidData, Run(roads: roads).State);
            roads[0] = new Leg("D", "A", -1, 1);
            Assert.AreEqual(Status.InvalidData, Run(roads: roads).State);
            Assert.AreEqual(Status.InvalidData, Run(roads: Roads(-1)).State);
            Assert.AreEqual(Status.InvalidData, Run(roads: new Leg[0]).State);
            var r = Choose(CargoFit.Feature.Pallets, "D", A, B, null, 0, 5, 4);
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.IsNull(r.Route);
        }

        [Test]
        public void WideTotalsAndContinuousMinutes()
        {
            const int max = int.MaxValue;
            var roads = Roads();
            roads[0] = new Leg("D", "A", 4, max);
            roads[3] = new Leg("B", "D", max, max);
            var a = new Pickup("A", max, 0, max, 3);
            var b = new Pickup("B", 1, 0, max, 2);
            var plan = Run(max, a, b, roads, 1439).Route;
            Assert.AreEqual(true, plan.Split);
            Assert.AreEqual(2L * max + 15, plan.Meters);
            Assert.AreEqual(1459L + max, plan.Visits[3].Departure);
            Assert.AreEqual(Status.Infeasible, Run(max, a, b, start: max).State);
        }
    }
}
