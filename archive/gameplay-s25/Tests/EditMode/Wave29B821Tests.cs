using Game.Core.Navigation;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public sealed class Wave29B821Tests
    {
        // WORKING_VALUE: synthetic metres, centimetres and IDs. Westbound S8 feeds
        // gate 0 (inbound only). Gate 1 joins eastbound S8 towards the goal.
        static readonly Vector2 Parking = Vector2.zero, Goal = new Vector2(150, 40);
        static readonly int[] Gates = { 1, 2 };

        static RouteGraph Build()
        {
            const int n = 4;
            const byte one = RouteGraph.FlagOneway, link = one | RouteGraph.FlagLink;
            var g = new RouteGraph
            {
                Version = 2,
                NodePos = new[] { new Vector2(0, 2), new Vector2(24, 0), new Vector2(-40, 60),
                    new Vector2(64, 40), new Vector2(200, 60), new Vector2(200, 40) },
                NodeFlags = new byte[6], EdgeFrom = new[] { 2, 1, 4, 3 }, EdgeTo = new[] { 0, 3, 2, 5 },
                EdgeFlags = new[] { link, link, one, one }, EdgeClass = new byte[] { 1, 1, 1, 1 },
                EdgeName = new ushort[n], Names = new[] { "S8" }, EdgeMaxSpeed = new byte[n],
                EdgeMaxSpeedOsm = new bool[n], EdgeMaxWeightC = new ushort[n], EdgeMaxAxleLoadC = new ushort[n],
                EdgeMaxHeightCm = new ushort[n], EdgeMaxLengthCm = new ushort[n],
                EdgeStart = new[] { 0, 2, 4, 6, 8 }, Points = new Vector2[2 * n], EdgeLength = new float[n]
            };
            for (int i = 0; i < n; i++)
            {
                var a = g.Points[2 * i] = g.NodePos[g.EdgeFrom[i]];
                var b = g.Points[2 * i + 1] = g.NodePos[g.EdgeTo[i]];
                g.EdgeLength[i] = Vector2.Distance(a, b);
            }
            g.BuildAdjacency();
            return g;
        }

        [Test]
        public void NearGateIsInboundOnly_ClosingFarGateClearsPreviousPlan()
        {
            var g = Build();
            var exit = new ParkingExit(g);
            var path = RoutePath.For(g);
            foreach (bool closed in new[] { false, true })
            {
                if (closed) g.EdgeFlags[1] |= RouteGraph.FlagNoTruck;
                var baseline = new RoutePlanner(g).Plan(Parking, float.NaN, Goal, RoutePath.For(g));
                int nearest = g.Snap(Parking, RoutePlanner.SnapStartM, out _, out _, out float metres);
                var result = exit.Plan(Parking, Gates, TruckLimits.Default, Goal, path);
                int first = path.DirectedCount > 0 ? path.Directed[0] : -1;
                TestContext.WriteLine($"closed={closed} before snap={nearest} distance={metres} plan={baseline} after={result} firstDirected={first} edge={(first >> 1)}");
                Assert.That(nearest, Is.Zero);
                Assert.That(baseline, Is.EqualTo(PlanStatus.NoPath));
                Assert.That(result, Is.EqualTo(closed ? ParkingExit.Result.TruckRestricted : ParkingExit.Result.Ok));
                Assert.That(path.HasRoute, Is.EqualTo(!closed));
                Assert.That(path.DirectedCount, Is.EqualTo(closed ? 0 : 2));
                Assert.That(first, Is.EqualTo(closed ? -1 : 2));
                if (!closed) Assert.That(path.Directed[1], Is.EqualTo(6));
            }
        }

        [Test]
        public void HeightLimitUsesActualTruckAndAllowsEquality()
        {
            var g = Build();
            var exit = new ParkingExit(g);
            var truck = TruckLimits.Default;
            var path = RoutePath.For(g);
            g.EdgeMaxHeightCm[1] = 380;
            truck.HeightCm = 381;
            Assert.That(exit.Plan(Parking, Gates, truck, Goal, path), Is.EqualTo(ParkingExit.Result.TruckRestricted));
            truck.HeightCm = 380;
            Assert.That(exit.Plan(Parking, Gates, truck, Goal, path), Is.EqualTo(ParkingExit.Result.Ok));
            Assert.That(exit.Plan(Parking, new[] { 1 }, truck, Goal, path), Is.EqualTo(ParkingExit.Result.WrongDirection));
        }
    }
}
