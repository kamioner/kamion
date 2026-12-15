using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Navigation;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave21RouteWorkQueueTests
    {
        // WORKING_VALUE: straight synthetic road and disconnected island, metres.
        static RouteGraph Road()
        {
            var nodes = Enumerable.Range(0, 26).Select(i => new Vector2(i * 20, 0)).ToArray();
            var edges = Enumerable.Range(0, 25).Where(i => i != 22)
                .Select(i => (i, i + 1, (byte)0, "Test")).ToArray();
            return Build(nodes, new byte[nodes.Length], edges);
        }

        static readonly Vector2 Start = new Vector2(5, 0);
        static readonly Vector2 Goal = new Vector2(415, 0);

        [UnityTest]
        public IEnumerator ChangeGoalAndReloadAfterHalfSearch()
        {
            var graph = Road();
            var planner = new RoutePlanner(graph);
            var expected = RoutePath.For(graph);
            var result = RoutePath.For(graph);
            var queue = new RouteWorkQueue(2);
            Assert.AreEqual(PlanStatus.Ok, planner.Plan(Start, 90, Goal, expected));
            int half = planner.LastExpanded / 2;
            long old = queue.Begin(Start, 90, Goal, TruckLimits.Default);
            long first = queue.PageRead;
            Assert.IsTrue(queue.Supply(old, first, graph));
            var counts = new List<int>();
            while (queue.TotalExpanded < half)
            {
                Assert.IsFalse(queue.Tick(old, first, result));
                Assert.AreEqual(queue.Limit, queue.ExpandedThisFrame);
                counts.Add(queue.ExpandedThisFrame);
                if (queue.TotalExpanded < half) yield return null;
            }
            var goal = new Vector2(315, 0);
            long current = queue.Begin(Start, 90, goal, TruckLimits.Default);
            long retry = queue.PageRead;
            Assert.IsTrue(queue.Supply(current, retry, graph));
            Assert.IsFalse(queue.Tick(current, retry, result));
            Assert.AreEqual(0, queue.TotalExpanded, "same frame, no new credit");
            yield return null;
            Assert.IsFalse(queue.Tick(current, retry, result));
            counts.Add(queue.ExpandedThisFrame);
            long read = queue.Reload(current);
            Assert.IsFalse(queue.Supply(old, first, graph));
            Assert.IsFalse(queue.Supply(current, retry, graph));
            Assert.IsTrue(queue.Supply(current, read, graph));
            Assert.IsFalse(queue.Tick(current, retry, result));
            Assert.IsFalse(queue.Tick(old, first, result));
            Assert.AreEqual(PlanStatus.Ok, planner.Plan(Start, 90, goal, expected));
            while (queue.Pending)
            {
                Assert.IsFalse(result.HasRoute);
                Assert.AreEqual(0, queue.PublishedRevision);
                yield return null;
                queue.Tick(current, read, result);
                Assert.IsFalse(queue.Tick(current, read, result));
                Assert.LessOrEqual(queue.ExpandedThisFrame, queue.Limit);
                counts.Add(queue.ExpandedThisFrame);
                Assert.Less(counts.Count, 50);
            }
            Assert.AreEqual(current, queue.PublishedRevision);
            Assert.AreEqual(expected.CostSeconds, result.CostSeconds);
            CollectionAssert.AreEqual(expected.Directed.Take(expected.DirectedCount), result.Directed.Take(result.DirectedCount));
            Debug.Log($"B545 full={planner.LastExpanded} cost={result.CostSeconds} edges={string.Join(",", result.Directed.Take(result.DirectedCount))} frames={string.Join(",", counts)} published={queue.PublishedRevision}");
        }

        [UnityTest]
        public IEnumerator MissingPageAndDisconnectedGoal()
        {
            var graph = Road();
            var path = RoutePath.For(graph);
            var queue = new RouteWorkQueue(3);
            long missing = queue.Begin(Start, 90, Goal, TruckLimits.Default);
            Assert.IsTrue(queue.Supply(missing, queue.PageRead, null));
            Assert.IsFalse(queue.Pending);
            Assert.AreEqual(PlanStatus.NoPath, queue.Status);
            Assert.IsFalse(queue.Supply(missing, queue.PageRead, graph));
            var island = new Vector2(490, 0);
            var planner = new RoutePlanner(graph);
            Assert.AreEqual(PlanStatus.NoPath, planner.Plan(Start, 90, island, path));
            long revision = queue.Begin(Start, 90, island, TruckLimits.Default);
            queue.Supply(revision, queue.PageRead, graph);
            var counts = new List<int>();
            while (queue.Pending)
            {
                queue.Tick(revision, queue.PageRead, path);
                counts.Add(queue.ExpandedThisFrame);
                Assert.LessOrEqual(queue.ExpandedThisFrame, queue.Limit);
                Assert.Less(counts.Count, 50);
                yield return null;
            }
            Assert.AreEqual(planner.LastExpanded, queue.TotalExpanded);
            Assert.AreEqual(PlanStatus.NoPath, queue.Status);
            Assert.IsFalse(path.HasRoute);
            Assert.AreEqual(0, queue.PublishedRevision);
            Debug.Log($"B545 missing=NoPath island={queue.Status} full={planner.LastExpanded} frames={string.Join(",", counts)} published=none");
        }

        static RouteGraph Build(Vector2[] nodes, byte[] nodeFlags, (int a, int b, byte flags, string name)[] edges)
        {
            var g = new RouteGraph();
            var names = new List<string> { "" };
            g.NodePos = nodes; g.NodeFlags = nodeFlags;
            int n = edges.Length;
            g.EdgeFrom = new int[n]; g.EdgeTo = new int[n]; g.EdgeLength = new float[n]; g.EdgeClass = new byte[n]; g.EdgeFlags = new byte[n];
            g.EdgeName = new ushort[n]; g.EdgeMaxSpeed = new byte[n]; g.EdgeMaxSpeedOsm = new bool[n]; g.EdgeStart = new int[n + 1];
            g.EdgeMaxWeightC = new ushort[n]; g.EdgeMaxAxleLoadC = new ushort[n]; g.EdgeMaxHeightCm = new ushort[n]; g.EdgeMaxLengthCm = new ushort[n];
            var pts = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                var (a, b, f, nm) = edges[i];
                g.EdgeFrom[i] = a; g.EdgeTo[i] = b; g.EdgeFlags[i] = f; g.EdgeClass[i] = 1;
                if (!names.Contains(nm)) names.Add(nm);
                g.EdgeName[i] = (ushort)names.IndexOf(nm);
                g.EdgeStart[i] = pts.Count;
                pts.Add(nodes[a]); pts.Add(nodes[b]);
                g.EdgeLength[i] = Vector2.Distance(nodes[a], nodes[b]);
            }
            g.EdgeStart[n] = pts.Count;
            g.Points = pts.ToArray();
            g.Names = names.ToArray();
            g.BuildAdjacency();
            return g;
        }
    }
}
