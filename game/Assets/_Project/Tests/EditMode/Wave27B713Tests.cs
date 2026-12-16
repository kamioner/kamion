using System;
using System.Collections.Generic;
using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public sealed class Wave27B713Tests
    {
        // WORKING_VALUE: portals on Szosa Knyszyńska and Kleeberga, samples halfway inside.
        const int Entry = 14, Goal = 22, Inbound = 175, Outbound = 235;
        const float Fraction = 0.5f, PointToleranceM = 0.05f;

        static List<string> Check(RouteGraph g, int[] route)
        {
            var errors = new List<string>();
            int node = Entry;
            for (int i = 0; i < route.Length; i++)
            {
                int d = route[i], e = d >> 1;
                if (g.IsOneway(e) && RouteGraph.Reversed(d))
                    errors.Add($"oneway edge={e}");
                if (g.StartNode(d) != node)
                    errors.Add($"edge={e} expected start={node}, got={g.StartNode(d)}");
                if (i > 0 && !g.TurnAllowed(route[i - 1] >> 1, node, e))
                    errors.Add($"forbidden {route[i - 1] >> 1} via={node} to={e}");
                node = g.EndNode(d);
            }
            if (node != Goal) errors.Add($"end={node} expected={Goal}");
            return errors;
        }

        [Test]
        public void KnyszynskaToKleeberga_ExitFollowsDirectedGraph()
        {
            var g = RouteGraph.Load("bialystok-knyszynska");
            Assert.That(g, Is.Not.Null);
            Assert.That(g.Version, Is.EqualTo(2), "Recheck via-way restrictions for new KRTG");
            var start = g.NodePos[Entry];
            var goal = g.NodePos[Goal];
            Assert.That(goal.x, Is.GreaterThan(start.x));
            Assert.That(goal.y, Is.LessThan(start.y));
            var sample = g.PointAlong(Inbound * 2 + 1, Fraction * g.GeomLength(Inbound));
            var target = g.PointAlong(Outbound * 2, Fraction * g.GeomLength(Outbound));
            var heading = Mathf.Atan2(sample.x - start.x, sample.y - start.y) * Mathf.Rad2Deg;
            var planner = new RoutePlanner(g) { AllowTileExit = true };
            var p = RoutePath.For(g);
            Assert.That(planner.Plan(sample, heading, target, p, start, goal), Is.EqualTo(PlanStatus.Ok));
            var route = new int[p.DirectedCount];
            Array.Copy(p.Directed, route, route.Length);
            var errors = Check(g, route);
            TestContext.WriteLine($"entry={Entry} {start} goal={Goal} {goal} directed={string.Join(",", route)}");
            TestContext.WriteLine($"maneuvers={p.ManCount} errors={errors.Count} first={(errors.Count == 0 ? "none" : errors[0])}");
            Assert.That(errors, Is.Empty, string.Join(", ", errors));
            Assert.That(route[0] >> 1, Is.EqualTo(Inbound));
            Assert.That(route[route.Length - 1] >> 1, Is.EqualTo(Outbound));

            int cursor = 0, exits = 0, flip = -1;
            for (int m = 0; m < p.ManCount; m++)
            {
                var point = p.Points[p.ManPoint[m]];
                if (p.ManType[m] == Maneuver.Arrive)
                {
                    Assert.That(m, Is.EqualTo(p.ManCount - 1));
                    Assert.That(Vector2.Distance(p.Destination, goal), Is.LessThan(PointToleranceM));
                    // The clipped portal node and the end of the road polyline differ in KRTG.
                    var end = g.Points[g.EdgeStart[Outbound + 1] - 1];
                    Assert.That(Vector2.Distance(point, end), Is.LessThan(PointToleranceM));
                    TestContext.WriteLine($"arrival offset={Vector2.Distance(point, goal)} m");
                    continue;
                }
                while (cursor < route.Length && route[cursor] != p.ManIn[m]) cursor++;
                Assert.That(cursor + 1, Is.LessThan(route.Length), $"maneuver={m} in={p.ManIn[m]}");
                int prev = route[cursor++];
                int via = g.EndNode(prev);
                Assert.That(Vector2.Distance(point, g.NodePos[via]), Is.LessThan(PointToleranceM), $"via={via}");
                if (p.ManType[m] == Maneuver.Roundabout)
                {
                    Assert.That(g.IsRoundabout(route[cursor] >> 1), Is.True);
                    while (cursor < route.Length && g.IsRoundabout(route[cursor] >> 1)) cursor++;
                    Assert.That(cursor, Is.LessThan(route.Length));
                    int node = g.StartNode(route[cursor]);
                    Assert.That(Vector2.Distance(p.Points[p.ManEndPoint[m]], g.NodePos[node]),
                        Is.LessThan(PointToleranceM), $"exit node={node}");
                    Assert.That(g.EdgeFlags[route[cursor] >> 1] & RouteGraph.FlagLink, Is.Not.Zero);
                    flip = cursor;
                    exits++;
                    TestContext.WriteLine($"exit={exits} node={node} edge={route[cursor] >> 1}");
                }
                // Same tangent span as RoutePlanner. Positive cross in (north,east) means right.
                const float span = 8f;
                var a = g.DirectionAt(prev, g.GeomLength(prev >> 1) - span, span);
                var b = g.DirectionAt(route[cursor], span, span);
                Assert.That(Mathf.Sign(p.ManTurn[m]), Is.EqualTo(Mathf.Sign(a.y * b.x - a.x * b.y)),
                    $"maneuver={m} via={via}");
            }
            Assert.That(exits, Is.Positive);
            Assert.That(p.ManType[p.ManCount - 1], Is.EqualTo(Maneuver.Arrive));
            var reversed = (int[])route.Clone();
            reversed[flip] ^= 1;
            var negative = Check(g, reversed);
            Assert.That(negative, Is.Not.Empty);
            TestContext.WriteLine($"negative errors={negative.Count} first={negative[0]}");
            Assert.That(negative, Does.Contain($"oneway edge={route[flip] >> 1}"));
        }
    }
}
