using System.Collections.Generic;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class TrafficRouteTests
    {
        const int Seed = 10304;
        const byte One = RouteGraph.FlagOneway;

        // WORKING_VALUE: synthetic fork 0->1->3, bypass via 2, return only 3->1.
        static RouteGraph Fork()
        {
            int offset = new System.Random(Seed).Next(5, 15);
            var g = new RouteGraph {
                Version = 2,
                NodePos = new[] { new Vector2(-10, 0), Vector2.zero,
                    new Vector2(5, offset), new Vector2(10, 0) },
                NodeFlags = new byte[4],
                EdgeFrom = new[] { 0, 1, 1, 2, 3 },
                EdgeTo = new[] { 1, 3, 2, 3, 1 },
                EdgeFlags = new byte[] { One, One | RouteGraph.FlagNoTruck, One, One, One },
                EdgeStart = new int[6], Points = new Vector2[10], EdgeLength = new float[5]
            };
            for (int e = 0; e < g.EdgeCount; e++)
            {
                g.EdgeStart[e + 1] = 2 * e + 2;
                g.Points[2 * e] = g.NodePos[g.EdgeFrom[e]];
                g.Points[2 * e + 1] = g.NodePos[g.EdgeTo[e]];
                g.EdgeLength[e] = Vector2.Distance(g.Points[2 * e], g.Points[2 * e + 1]);
            }
            g.BuildAdjacency();
            return g;
        }

        [Test]
        public void ForkRespectsTruckBanClosureAndDirection()
        {
            var g = Fork();
            Assert.IsTrue(TrafficRoute.TryFind(g, 1, 0, 3, TrafficProfiles.Car, out var car));
            Assert.IsTrue(TrafficRoute.TryFind(g, 1, 0, 3, TrafficProfiles.Truck, out var truck));
            CollectionAssert.AreEqual(new[] { 0, 2 }, car.Directed);
            CollectionAssert.AreEqual(new[] { 0, 4, 6 }, truck.Directed);
            Assert.IsTrue(truck.IsCurrent(g, 1));
            Assert.IsFalse(truck.IsCurrent(g, 2));
            Assert.IsFalse(truck.IsCurrent(Fork(), 1));
            bool found = TrafficRoute.TryFind(g, 2, 0, 3, TrafficProfiles.Truck,
                out var blocked, new HashSet<int> { 6 });
            Assert.IsFalse(found);
            Assert.IsNull(blocked);
            Debug.Log($"TrafficRouteTests seed={Seed} car={string.Join(",", car.Directed)} " +
                $"truck={string.Join(",", truck.Directed)} closedFound={found} PASS");
        }

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        public void TurnRestrictionForcesBypass(int kind, int target)
        {
            var g = Fork();
            g.RestrFrom = new[] { 0 };
            g.RestrVia = new[] { 1 };
            g.RestrTo = new[] { target };
            g.RestrKind = new[] { (byte)kind };
            Assert.IsTrue(TrafficRoute.TryFind(g, 1, 0, 3, TrafficProfiles.Car, out var route));
            CollectionAssert.AreEqual(new[] { 0, 4, 6 }, route.Directed);
        }

        [Test]
        public void TruckFitsAtLimitButNotAboveIt()
        {
            var g = Fork();
            var columns = new[] { g.EdgeMaxLengthCm, g.EdgeMaxHeightCm,
                g.EdgeMaxWeightC, g.EdgeMaxAxleLoadC };
            ushort[] exact = { 1650, 400, 4000, 1150 };
            for (int i = 0; i < columns.Length; i++)
            {
                columns[i][3] = exact[i];
                Assert.IsTrue(TrafficRoute.TryFind(g, 1, 0, 3, TrafficProfiles.Truck, out _));
                columns[i][3]--;
                Assert.IsFalse(TrafficRoute.TryFind(g, 2, 0, 3, TrafficProfiles.Truck, out _));
                columns[i][3] = 0;
            }
        }
    }
}
