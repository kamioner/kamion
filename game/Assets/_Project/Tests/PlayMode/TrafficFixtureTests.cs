using System.Collections;
using System.Reflection;
using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Layout = Game.Tests.TrafficFixture.Layout;

namespace Game.Tests
{
    public class TrafficFixtureTests
    {
        const int Seed = 103;
        TrafficFixture current;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (current != null) yield return current.Close();
            current = null;
        }

        [UnityTest]
        public IEnumerator StraightRepeatsWithoutLeaks()
        {
            int before = SceneManager.sceneCount;
            RouteGraph first = null;
            for (int run = 1; run <= 2; run++)
            {
                current = new TrafficFixture(Layout.Straight, Seed);
                var scene = current.Scene;
                var root = current.Root;
                var child = new GameObject("TrafficFixtureProbe");
                child.transform.SetParent(root.transform);
                Assert.AreEqual(scene, child.scene);
                Assert.AreEqual(Seed, current.Seed);
                Assert.AreEqual(0, current.Tick);
                current.Step();
                current.Paused = true;
                current.Step();
                Assert.AreEqual(current.StepSeconds, current.Seconds);
                Assert.IsFalse(current.TryGet<RouteGraph>(out _));
                var graph = current.Graph;
                current.Register(graph);
                Assert.IsTrue(current.TryGet<RouteGraph>(out var registered));
                Assert.AreSame(graph, registered);
                Assert.AreEqual(2, graph.NodeCount);
                Assert.AreEqual(1, graph.EdgeCount);
                CollectionAssert.AreEqual(new[] { 0, 1 }, graph.OutDirected);
                if (first != null)
                {
                    Assert.AreNotSame(first, graph);
                    foreach (var field in typeof(RouteGraph).GetFields(BindingFlags.Instance | BindingFlags.Public))
                        Assert.AreEqual(field.GetValue(first), field.GetValue(graph), field.Name);
                }
                first = graph;
                yield return current.Close();
                Assert.IsFalse(scene.isLoaded);
                Assert.IsTrue(root == null && child == null);
                Assert.AreEqual(before, SceneManager.sceneCount);
                Assert.IsFalse(current.TryGet<RouteGraph>(out _));
                Debug.Log($"TrafficFixtureTests seed={current.Seed} run={run} nodes={graph.NodeCount} " +
                          $"edges={graph.EdgeCount} remaining=0 result=PASS");
                current = null;
            }
        }

        [UnityTest]
        public IEnumerator LayoutsExposeDirectedRoutes()
        {
            current = new TrafficFixture(Layout.Junction, Seed);
            var g = current.Graph;
            Assert.AreEqual(4, g.OutStart[2] - g.OutStart[1]);
            Assert.AreEqual(RouteGraph.LaneLeft, g.LaneMask(0, false, 0));
            yield return current.Close();

            current = new TrafficFixture(Layout.Roundabout, Seed);
            g = current.Graph;
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(g.IsRoundabout(i) && g.IsOneway(i));
                Assert.AreEqual((i + 1) % 4, g.EdgeTo[i]);
                CollectionAssert.DoesNotContain(g.OutDirected, 2 * i + 1);
            }
            yield return current.Close();

            current = new TrafficFixture(Layout.Bay, Seed);
            g = current.Graph;
            Assert.AreEqual(g.EdgeFrom[1], g.EdgeFrom[3]);
            Assert.AreEqual(g.EdgeTo[3], g.EdgeFrom[4]);
            Assert.AreEqual(g.EdgeTo[4], g.EdgeFrom[5]);
            Assert.AreEqual(g.EdgeTo[1], g.EdgeTo[5]);
            Assert.IsTrue(g.IsOneway(3) && g.IsOneway(4) && g.IsOneway(5));
            yield return current.Close();

            current = new TrafficFixture(Layout.TilePair, Seed);
            var west = current.Tiles[0];
            var east = current.Tiles[1];
            Assert.AreEqual(RouteGraph.FlagNodeBoundary, west.NodeFlags[1]);
            Assert.AreEqual(RouteGraph.FlagNodeBoundary, east.NodeFlags[0]);
            Assert.AreEqual(west.PointAlong(0, west.GeomLength(0)), east.PointAlong(0, 0));
        }
    }
}
