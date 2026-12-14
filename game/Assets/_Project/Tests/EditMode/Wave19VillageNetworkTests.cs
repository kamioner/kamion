using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Navigation;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave19VillageNetworkTests
    {
        // WORKING_VALUE: synthetic ids outside the shipped catalog, spoke layout and distances.
        readonly string[] cities = { "industrial-c", "zambrow", "grajewo", "bielsk-podlaski",
            "siemiatycze", "sokolka", "hajnowka" };
        readonly Vector2[] stops = new Vector2[7];
        readonly List<string> towns = new List<string>();

        RouteGraph Build(bool isolated)
        {
            var catalog = RegionCatalog.Load();
            Assert.NotNull(catalog);
            catalog.regions = catalog.regions.Concat(cities.Skip(1).Where(id => catalog.Find(id) == null)
                .Select(id => new RegionCatalog.Region { id = id })).ToArray();
            for (int i = 0; i < cities.Length; i++)
            {
                cities[i] = catalog.ResolveId(cities[i]);
                Assert.IsNotNull(cities[i]);
            }

            towns.Clear();
            var nodes = new List<Vector2> { Vector2.zero };
            var from = new List<int>();
            var to = new List<int>();
            for (int i = 0; i < cities.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / cities.Length;
                var step = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 500;
                int previous = 0;
                // Hub, rural gap, village, two streets in the destination town.
                string[] segments = i == 0 ? new[] { cities[0] } :
                    new[] { cities[0], null, "village-" + cities[i], cities[i], cities[i] };
                for (int j = 0; j < segments.Length; j++)
                {
                    nodes.Add(step * (j + 1));
                    if (!(isolated && i == cities.Length - 1 && j == 1))
                    {
                        from.Add(previous);
                        to.Add(nodes.Count - 1);
                        towns.Add(segments[j]);
                    }
                    previous = nodes.Count - 1;
                }
                stops[i] = nodes[previous] - step * 0.5f;
            }

            int n = towns.Count;
            var g = new RouteGraph {
                NodePos = nodes.ToArray(), NodeFlags = new byte[nodes.Count],
                EdgeFrom = from.ToArray(), EdgeTo = to.ToArray(), EdgeLength = new float[n],
                EdgeClass = new byte[n], EdgeFlags = new byte[n], EdgeName = new ushort[n],
                EdgeMaxSpeed = new byte[n], EdgeMaxSpeedOsm = new bool[n], Names = new[] { "" },
                EdgeMaxWeightC = new ushort[n], EdgeMaxAxleLoadC = new ushort[n],
                EdgeMaxHeightCm = new ushort[n], EdgeMaxLengthCm = new ushort[n],
                EdgeStart = new int[n + 1], Points = new Vector2[2 * n]
            };
            for (int i = 0; i < n; i++)
            {
                g.EdgeClass[i] = 1;
                g.EdgeStart[i] = 2 * i;
                g.Points[2 * i] = nodes[from[i]];
                g.Points[2 * i + 1] = nodes[to[i]];
                g.EdgeLength[i] = Vector2.Distance(nodes[from[i]], nodes[to[i]]);
            }
            g.EdgeStart[n] = 2 * n;
            g.BuildAdjacency();
            return g;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Reachability(bool isolated)
        {
            var g = Build(isolated);
            var planner = new RoutePlanner(g);
            for (int i = 0; i < cities.Length; i++)
            {
                string row = cities[i];
                for (int j = 0; j < cities.Length; j++)
                {
                    if (i == j) { row += " -"; continue; }
                    string pair = cities[i] + " -> " + cities[j];
                    var path = RoutePath.For(g);
                    var status = planner.Plan(stops[i], float.NaN, stops[j], path);
                    bool blocked = isolated && (i == cities.Length - 1 || j == cities.Length - 1);
                    Assert.AreEqual(blocked ? PlanStatus.NoPath : PlanStatus.Ok, status, pair);
                    row += status == PlanStatus.Ok ? " 1" : " 0";
                    if (blocked)
                    {
                        Assert.Zero(path.DirectedCount, pair);
                        Assert.Zero(path.Count, pair);
                        continue;
                    }
                    for (int k = 1; k < path.DirectedCount; k++)
                        Assert.AreEqual(g.EndNode(path.Directed[k - 1]), g.StartNode(path.Directed[k]), pair);
                    var expected = new List<string>();
                    if (i != 0) expected.AddRange(new[] { cities[i], "village-" + cities[i] });
                    expected.Add(cities[0]);
                    if (j != 0) expected.AddRange(new[] { "village-" + cities[j], cities[j] });
                    var ids = path.Directed.Take(path.DirectedCount).Select(d => towns[RouteGraph.EdgeOf(d)]);
                    CollectionAssert.AreEqual(expected, TownPassage.Visits(ids), pair);
                }
                TestContext.WriteLine(row);
            }
        }

        [Test]
        public void StaleHubExit_CannotJumpToDetachedTown()
        {
            var g = Build(true);
            // Simulate a stale adjacency entry pointing straight into the detached village.
            int village = towns.IndexOf("village-hajnowka");
            g.OutDirected[g.OutStart[0]] = 2 * village;
            var path = RoutePath.For(g);
            Assert.AreEqual(PlanStatus.NoPath,
                new RoutePlanner(g).Plan(stops[1], float.NaN, stops[6], path));
            Assert.Zero(path.DirectedCount);
        }
    }
}
