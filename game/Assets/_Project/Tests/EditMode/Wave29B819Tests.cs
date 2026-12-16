using System.Linq;
using Game.Core.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using Outcome = Game.World.Streaming.TileRetryGate.Outcome;

namespace Game.Tests
{
    public sealed class Wave29B819Tests
    {
        // WORKING_VALUE: synthetic metres, height restriction, retry budget and seconds.
        static RouteGraph Town()
        {
            var g = new RouteGraph
            {
                Version = 2,
                NodePos = new[] { new Vector2(0, 0), new Vector2(200, 0), new Vector2(600, 0),
                    new Vector2(400, 300), new Vector2(400, -50), new Vector2(800, 0) },
                NodeFlags = new byte[6],
                EdgeFrom = new[] { 0, 1, 1, 3, 1, 4, 2 },
                EdgeTo = new[]   { 1, 2, 3, 2, 4, 2, 5 },
                EdgeMaxHeightCm = new ushort[] { 0, 0, 0, 0, 300, 0, 0 },
                Names = new[] { "" }
            };
            int n = g.EdgeFrom.Length;
            g.EdgeClass = Enumerable.Repeat((byte)1, n).ToArray();
            g.EdgeFlags = new byte[n];
            g.EdgeName = new ushort[n];
            g.EdgeMaxSpeed = new byte[n];
            g.EdgeMaxSpeedOsm = new bool[n];
            g.EdgeMaxWeightC = new ushort[n];
            g.EdgeMaxAxleLoadC = new ushort[n];
            g.EdgeMaxLengthCm = new ushort[n];
            g.EdgeLength = new float[n];
            g.EdgeStart = new int[n + 1];
            g.Points = new Vector2[2 * n];
            for (int i = 0; i < n; i++)
            {
                g.EdgeStart[i + 1] = 2 * (i + 1);
                var a = g.Points[2 * i] = g.NodePos[g.EdgeFrom[i]];
                var b = g.Points[2 * i + 1] = g.NodePos[g.EdgeTo[i]];
                g.EdgeLength[i] = Vector2.Distance(a, b);
            }
            g.BuildAdjacency();
            return g;
        }

        [Test]
        public void RetryThenDetourThenNoPathThenRecovery()
        {
            double now = 0;
            TileRetryGate Snapshot() => TileRetryGate.WithAttemptLimit(() => now, 3, 2, 5);
            var gate = Snapshot();
            var tile = new[] { "start", "exit", "village", "village", "low", "low", "goal" };
            var graph = Town();
            var planner = new RoutePlanner(graph) { StrictCargo = true, RelaxTruckLimits = true };
            var path = RoutePath.For(graph);
            var start = new Vector2(100, 0);
            var goal = new Vector2(700, 0);

            void Check(string phase, params int[] expected)
            {
                var status = planner.Plan(start, 90, goal, path, null, null, e => !gate.IsUnavailable(tile[e]));
                var ids = path.Directed.Take(path.DirectedCount).Select(d => d >> 1).ToArray();
                TestContext.WriteLine($"WORKING_VALUE t={now} {phase} {status} " +
                    $"exitClosed={gate.IsUnavailable("exit")} villageClosed={gate.IsUnavailable("village")} " +
                    $"goal={path.Destination} {(status == PlanStatus.Ok ? "edges" : "retained")}={string.Join(",", ids)}");
                Assert.AreEqual(phase == "both" ? PlanStatus.NoPath : PlanStatus.Ok, status);
                CollectionAssert.AreEqual(expected, ids);
                Assert.AreEqual(goal, path.Destination);
                Assert.IsFalse(planner.LastUsedRelaxed);
            }

            void Read(string id, Outcome outcome)
            {
                Assert.IsTrue(gate.TryBegin(id, true));
                gate.Complete(id, outcome);
            }

            Check("before", 0, 1, 6);
            foreach (int deadline in new[] { 2, 7 })
            {
                Read("exit", Outcome.TransientReadError);
                now = deadline - 1;
                Assert.IsFalse(gate.TryBegin("exit", true));
                Assert.IsFalse(gate.IsUnavailable("exit"));
                Check("deferred", 0, 1, 6);
                now = deadline;
            }
            Read("exit", Outcome.TransientReadError);
            Assert.IsTrue(gate.IsUnavailable("exit"));
            now += 10;
            Assert.IsFalse(gate.TryBegin("exit", true));
            Check("detour", 0, 2, 3, 6);
            Read("village", Outcome.PermanentError);
            Check("both", 0, 2, 3, 6); // Failed replanning preserves the last successful path.
            gate = Snapshot();
            Read("exit", Outcome.Success);
            Check("recovered", 0, 1, 6);
        }

        [TestCase(0)]
        [TestCase(6)]
        public void ClosedEndpointCannotBeBypassed(int closed)
        {
            var g = Town();
            Assert.AreEqual(PlanStatus.NoPath, new RoutePlanner(g).Plan(new Vector2(100, 0), 90,
                new Vector2(700, 0), RoutePath.For(g), null, null, e => e != closed));
        }
    }
}
