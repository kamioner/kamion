// Port of game/Assets/_Project/Tests/EditMode/NavRoutingTests.cs (NUnit -> xUnit) so the same cases run without Unity
// (M35, tools/nav-runner). The EditMode originals stay. Region graph is loaded from the real
// game/Assets/_Project/UI/Resources/CabDisplay/Nav/<region>_route.bytes via the Resources shim.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class NavRoutingTests
    {
        const string Region = "bialystok-industrial-c";

        [Fact]
        public void Dk6506_RoundaboutGuidanceStaysUntilExit()
        {
            var g = RouteGraph.Load("dk65-06");
            var p = RoutePath.For(g);
            var planner = new RoutePlanner(g) { AllowTileExit = true, RelaxTruckLimits = true };
            // Real trip leg, south -> west seam; anchor (767755, 604415).
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(-94.1f, -1016f), float.NaN,
                new Vector2(-1016f, 306.5f), p));
            int rb = -1;
            for (int k = 0; k < p.ManCount; k++)
                if (p.ManType[k] == Maneuver.Roundabout) { rb = k; break; }
            Assert.True(rb >= 0, "Dobrzyniewo roundabout is generated inside dk65-06");
            Assert.Equal(2, (int)p.ManExit[rb]);
            int exit = -1;
            bool onRing = false;
            for (int i = 0; i < p.DirectedCount; i++)
            {
                bool ring = g.IsRoundabout(p.Directed[i] >> 1);
                if (onRing && !ring) { exit = i; break; }
                onRing |= ring;
            }
            Assert.True(exit > 0);
            // The roundabout ends where the last ring edge ends. Edge geometry is the carriageway axis (ADR 0144), so
            // since the D94 widening the exit edge may start a few cm off the ring end (both points stay in the
            // polyline): anchor on the ring edge's own end, not on the start of the exit edge.
            Vector2 ringEnd = g.PointAlong(p.Directed[exit - 1], float.MaxValue);
            Assert.True(Vector2.Distance(ringEnd, g.PointAlong(p.Directed[exit], 0f)) < 0.5f, "exit edge leaves at the ring end");
            int end = -1;
            for (int i = p.ManPoint[rb]; i < p.Count; i++)
                if (Vector2.Distance(p.Points[i], ringEnd) < 0.1f) { end = i; break; }
            Assert.True(end > p.ManPoint[rb]);
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            tr.Update(p, p.Points[0], 0f, 0f, 0.02f, ref gd);
            Assert.Equal(rb, gd.Next);
            Assert.True(gd.NextM > 0f);
            Vector2 entry = p.Points[p.ManPoint[rb]];
            Vector2 approach = (entry - p.Points[p.ManPoint[rb] - 1]).normalized;
            tr.Update(p, entry - approach * 0.5f, 0f, 0f, 0.02f, ref gd);
            Assert.Equal(rb, gd.Next); // no gap in guidance in the last metre before entry
            for (int i = p.ManPoint[rb]; i <= end; i++)
            {
                tr.Update(p, p.Points[i], 0f, 0f, 0.02f, ref gd);
                Assert.Equal(rb, gd.Next);
                Assert.Equal(2, (int)gd.NextExit);
                Assert.True(Mathf.Abs(gd.NextM - (p.S[end] - p.S[i])) < 0.1f,
                    "on the ring the distance is to this exit");
            }
            // Stopping on the ring must keep the same guidance too.
            var stopped = new RouteTracker();
            for (int i = 0; i < 50; i++) stopped.Update(p, p.Points[end - 1], 0f, 0f, 0.1f, ref gd);
            Assert.Equal(rb, gd.Next);
            tr.Update(p, g.PointAlong(p.Directed[exit], 12f), 0f, 0f, 0.02f, ref gd);
            Assert.True(gd.Next > rb, "next manoeuvre only after leaving the roundabout");
        }

        [Fact]
        public void Tysiaclecia_StartSnapUsesHeadingBetweenParallelCarriageways()
        {
            var g = Region_();
            var start = new Vector2(-537f, -270f);
            var goal = new Vector2(-734.943f, 695.352f);
            int nearest = g.Snap(start, RoutePlanner.SnapStartM, out _, out _, out _);
            Assert.Equal(526, nearest);
            var planner = new RoutePlanner(g) { AllowTileExit = true };
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, -16.2f, goal, p));
            Assert.Equal(530, p.Directed[0] >> 1);
            AssertValid(g, p);
            for (int k = 0; k < p.ManCount; k++) Assert.NotEqual(Maneuver.UTurn, p.ManType[k]);
            Assert.True(p.Length < 1100f);
            foreach (float heading in new[] { 163.8f, float.NaN })
            {
                Assert.Equal(PlanStatus.Ok, planner.Plan(start, heading, goal, p));
                Assert.Equal(nearest, p.Directed[0] >> 1);
                bool turnsRound = false;
                for (int k = 0; k < p.ManCount; k++) turnsRound |= p.ManType[k] == Maneuver.UTurn;
                Assert.True(turnsRound);
            }
        }

        static RouteGraph Region_() { var g = RouteGraph.Load(Region); Assert.NotNull(g); return g; }

        static void AssertValid(RouteGraph g, RoutePath p)
        {
            for (int i = 0; i < p.DirectedCount; i++)
            {
                int d = p.Directed[i], e = d >> 1;
                if (RouteGraph.Reversed(d)) Assert.False(g.IsOneway(e), "one-way edge " + e + " driven backwards");
                if (i == 0) continue;
                int prev = p.Directed[i - 1];
                Assert.Equal(g.EndNode(prev), g.StartNode(d));
                Assert.True(g.TurnAllowed(prev >> 1, g.StartNode(d), e), "turn restriction respected");
            }
            for (int i = 1; i < p.Count; i++) Assert.True(Vector2.Distance(p.Points[i - 1], p.Points[i]) < 400f, "no jumps in the polyline");
            Assert.Equal(Maneuver.Arrive, p.ManType[p.ManCount - 1]);
        }

        [Fact]
        public void Region_GraphLoads()
        {
            var g = Region_();
            Assert.Equal(550, g.NodeCount);
            Assert.Equal(646, g.EdgeCount);
            Assert.Equal(7, g.RestrFrom.Length);
            int oneway = 0;
            for (int e = 0; e < g.EdgeCount; e++) if (g.IsOneway(e)) oneway++;
            Assert.Equal(277, oneway);
            Assert.Contains("Generała Władysława Andersa", g.Names);
        }

        static readonly Vector2 k_Kombatantow = new Vector2(-1.7f, -897.8f);
        static readonly Vector2 k_AndersaSE = new Vector2(-172f, -298f);
        static readonly Vector2 k_AndersaNW = new Vector2(-320f, -162f);

        [Fact]
        public void Region_KnownRoute_KombatantowToAndersa_SouthEastCarriageway()
        {
            var g = Region_();
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Kombatantow, float.NaN, k_AndersaSE, p));
            AssertValid(g, p);
            Assert.True(p.Length > Vector2.Distance(k_Kombatantow, k_AndersaSE));
            Assert.True(p.Length < 2000f, "via al. Tysiaclecia and Rondo Putry, no loop");
            Assert.True(Vector2.Distance(p.Points[p.Count - 1], p.Destination) < 0.5f);
            Assert.Equal("Generała Władysława Andersa", g.Names[p.DestinationName]);
            bool tysiaclecia = false;
            for (int k = 0; k < p.ManCount; k++) tysiaclecia |= g.Names[p.ManName[k]] == "Aleja Tysiąclecia Państwa Polskiego";
            Assert.True(tysiaclecia, "turns onto al. Tysiaclecia");

            var q = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_AndersaSE, float.NaN, k_Kombatantow, q));
            AssertValid(g, q);
        }

        [Fact]
        public void Region_KnownRoute_OtherCarriageway_TurnsAtRoundabout()
        {
            var g = Region_();
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(k_Kombatantow, float.NaN, k_AndersaNW, p));
            AssertValid(g, p);
            bool turnRound = false;
            for (int k = 0; k < p.ManCount; k++) turnRound |= p.ManType[k] == Maneuver.Roundabout && Mathf.Abs(p.ManTurn[k]) > 150f;
            Assert.True(turnRound, "turns round at a roundabout");
        }

        [Fact]
        public void Region_ManyPairs_RespectOnewayAndRestrictions()
        {
            var g = Region_();
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            int seed = g.EdgeFrom[307];
            bool[] fwd = Reach(g, seed, true), bwd = Reach(g, seed, false);
            var rnd = new System.Random(150);
            int ok = 0, tried = 0, core = 0, coreOk = 0;
            var byStatus = new int[8];
            for (int i = 0; i < 300; i++)
            {
                int ea = rnd.Next(g.EdgeCount), eb = rnd.Next(g.EdgeCount);
                if ((g.EdgeFlags[ea] & (RouteGraph.FlagNoTruck | RouteGraph.FlagRestricted)) != 0) continue;
                int sa = g.Snap(Mid(g, ea), RoutePlanner.SnapStartM, out _, out _, out _);
                int sb = g.Snap(Mid(g, eb), RoutePlanner.SnapGoalM, out _, out _, out _);
                bool inCore = sa >= 0 && sb >= 0 && InCore(g, sa, fwd, bwd) && InCore(g, sb, fwd, bwd)
                              && (g.EdgeFlags[sa] & RouteGraph.FlagNoTruck) == 0;
                tried++;
                var st = planner.Plan(Mid(g, ea), float.NaN, Mid(g, eb), p);
                byStatus[(int)st]++;
                if (st == PlanStatus.Ok) { ok++; AssertValid(g, p); }
                if (!inCore) continue;
                core++;
                if (st == PlanStatus.Ok || st == PlanStatus.AlreadyThere) coreOk++;
            }
            Assert.True(core > 100);
            Assert.True(coreOk >= core * 0.95f, $"nearly every pair of the truck core is routable ({coreOk}/{core})");
        }

        static bool InCore(RouteGraph g, int e, bool[] fwd, bool[] bwd) =>
            fwd[g.EdgeFrom[e]] && bwd[g.EdgeFrom[e]] && fwd[g.EdgeTo[e]] && bwd[g.EdgeTo[e]];

        static bool[] Reach(RouteGraph g, int start, bool forward)
        {
            var seen = new bool[g.NodeCount];
            var stack = new Stack<int>();
            stack.Push(start); seen[start] = true;
            while (stack.Count > 0)
            {
                int n = stack.Pop();
                for (int e = 0; e < g.EdgeCount; e++)
                {
                    if ((g.EdgeFlags[e] & RouteGraph.FlagNoTruck) != 0) continue;
                    bool ow = g.IsOneway(e);
                    int a = g.EdgeFrom[e], b = g.EdgeTo[e];
                    if (forward)
                    {
                        if (a == n && !seen[b]) { seen[b] = true; stack.Push(b); }
                        if (!ow && b == n && !seen[a]) { seen[a] = true; stack.Push(a); }
                    }
                    else
                    {
                        if (b == n && !seen[a]) { seen[a] = true; stack.Push(a); }
                        if (!ow && a == n && !seen[b]) { seen[b] = true; stack.Push(b); }
                    }
                }
            }
            return seen;
        }

        static Vector2 Mid(RouteGraph g, int e) => g.PointAlong(e * 2, g.GeomLength(e) * 0.5f);

        [Fact]
        public void Region_HeadingSelectsDirection()
        {
            var g = Region_();
            int e = -1;
            for (int i = 0; i < g.EdgeCount; i++)
                if (!g.IsOneway(i) && g.EdgeClass[i] >= 1 && g.GeomLength(i) > 100f && (g.EdgeFlags[i] & RouteGraph.FlagNoTruck) == 0) { e = i; break; }
            Assert.True(e >= 0);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Vector2 at = Mid(g, e), dir = g.DirectionAt(e * 2, g.GeomLength(e) * 0.5f, 5f);
            float heading = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            Vector2 behind = g.PointAlong(e * 2, 5f);
            Assert.Equal(PlanStatus.Ok, planner.Plan(at, heading, behind, p));
            AssertValid(g, p);
            Assert.Equal(e * 2, p.Directed[0]);
        }

        // ------------------------------------------------------------------ synthetic graphs

        static RouteGraph Build(Vector2[] nodes, (int a, int b, byte flags, string name)[] edges)
        {
            var g = new RouteGraph();
            var names = new List<string> { "" };
            g.NodePos = nodes; g.NodeFlags = new byte[nodes.Length];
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

        //   3 ---- 2
        //   |      |
        //   0 ---- 1 ---- 4
        static RouteGraph Square(byte flags01)
        {
            var nodes = new[] { new Vector2(0, 0), new Vector2(200, 0), new Vector2(200, 200), new Vector2(0, 200), new Vector2(400, 0) };
            return Build(nodes, new (int, int, byte, string)[]
            {
                (0, 1, flags01, "Dolna"), (1, 2, 0, "Prawa"), (2, 3, 0, "Górna"), (3, 0, 0, "Lewa"), (1, 4, 0, "Dalsza"),
            });
        }

        [Theory]
        [InlineData(1f, true)]
        [InlineData(0f, false)]
        [InlineData(-1f, false)]
        [InlineData(float.NaN, false)]
        [InlineData(float.PositiveInfinity, false)]
        public void GraphLength_ChoosesCheapestPathWithOrWithoutHeuristic(float shortcutLength, bool viaShortcut)
        {
            var g = Build(new[]
            {
                new Vector2(-100, 0), Vector2.zero, new Vector2(100, 10),
                new Vector2(200, 0), new Vector2(300, 0),
            }, new (int, int, byte, string)[]
            {
                (0, 1, 0, "Start"), (1, 3, 0, "Direct"), (1, 2, 0, "Shortcut"),
                (2, 3, 0, "Shortcut"), (3, 4, 0, "Goal"),
            });
            g.EdgeLength[1] = 20f;
            g.EdgeLength[2] = shortcutLength;
            g.EdgeLength[3] = 1f;
            // The final carriageway axis does not start at the graph node.
            g.Points[g.EdgeStart[4]] = new Vector2(200, 1);
            g.Points[g.EdgeStart[4] + 1] = new Vector2(300, 1);
            g.PointS = System.Array.Empty<float>();
            g.BuildAdjacency();

            var start = new Vector2(-10, 0);
            var goal = new Vector2(210, 1);
            var astar = RoutePath.For(g);
            var dijkstra = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(start, 90f, goal, astar));
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g, false).Plan(start, 90f, goal, dijkstra));
            int[] expected = viaShortcut ? new[] { 0, 4, 6, 8 } : new[] { 0, 2, 8 };
            Assert.Equal(expected, astar.Directed.Take(astar.DirectedCount));
            Assert.Equal(expected, dijkstra.Directed.Take(dijkstra.DirectedCount));
            float expectedCost = (10f + (viaShortcut ? 2f : 20f) + 10f) / RoutePlanner.SpeedMs(g, 0);
            Assert.Equal(expectedCost, astar.CostSeconds, 4);
            Assert.Equal(dijkstra.CostSeconds, astar.CostSeconds, 5);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void GraphLength_ScalesPartialEdgesAndKeepsGeometricDistance(bool reverse, bool sameEdge)
        {
            var g = Build(new[] { Vector2.zero, new Vector2(100, 0), new Vector2(200, 0), new Vector2(300, 0) },
                new (int, int, byte, string)[] { (0, 1, 0, ""), (1, 2, 0, ""), (2, 3, 0, "") });
            g.EdgeLength = new[] { 40f, 160f, 200f };
            float end = sameEdge ? 75f : 220f;
            var a = new Vector2(25, 0);
            var b = new Vector2(end, 0);
            var p = RoutePath.For(g);
            var start = reverse ? b : a;
            var goal = reverse ? a : b;
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(start, reverse ? 270f : 90f, goal, p));
            float weightedLength = sameEdge ? 20f : 30f + 160f + 40f;
            Assert.Equal(weightedLength / RoutePlanner.SpeedMs(g, 0), p.CostSeconds, 4);
            Assert.Equal(end - 25f, p.Length, 4);
            Assert.Equal(goal, p.Destination);
            Assert.True(p.Directed.Take(p.DirectedCount).All(d => RouteGraph.Reversed(d) == reverse));
        }

        [Fact]
        public void GraphLength_DirectionSamplesTheEndOfThePolyline()
        {
            var g = Build(new[] { Vector2.zero, new Vector2(100, 100) },
                new (int, int, byte, string)[] { (0, 1, 0, "") });
            g.Points = new[] { Vector2.zero, new Vector2(100, 0), new Vector2(100, 100) };
            g.EdgeStart[1] = g.Points.Length;
            g.EdgeLength[0] = 50f;
            g.BuildAdjacency();

            var direction = g.DirectionAt(0, 194f, 6f);
            Assert.Equal(0f, direction.x, 5);
            Assert.Equal(1f, direction.y, 5);
        }

        [Fact]
        public void Synthetic_StartHeadingDoesNotSnapToRemoteOrCrossingRoad()
        {
            var g = Build(new[]
            {
                new Vector2(0, 100), new Vector2(0, -100),
                new Vector2(40, -100), new Vector2(40, 100),
                new Vector2(-100, 2), new Vector2(100, 2),
            }, new (int, int, byte, string)[]
            {
                (0, 1, RouteGraph.FlagOneway, "Nearest"),
                (2, 3, RouteGraph.FlagOneway, "Remote"),
                (4, 5, 0, "Crossing"),
            });
            var planner = new RoutePlanner(g) { AllowTileExit = true };
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(Vector2.zero, 0f, new Vector2(0, -80), p));
            Assert.Equal(0, p.Directed[0]);
            AssertValid(g, p);
        }

        [Fact]
        public void Synthetic_OnewayForcesDetour()
        {
            var g = Square(RouteGraph.FlagOneway);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(200, 100), 180f, new Vector2(20, 0), p));
            AssertValid(g, p);
            Assert.True(p.Length > 400f, "goes round via Górna and Lewa, not back along the one-way Dolna");
            var two = Square(0);
            var planner2 = new RoutePlanner(two);
            Assert.Equal(PlanStatus.Ok, planner2.Plan(new Vector2(200, 100), 180f, new Vector2(20, 0), p));
            Assert.True(p.Length < 300f, "two-way: direct");
        }

        [Fact]
        public void Synthetic_TurnRestriction()
        {
            var g = Square(0);
            g.RestrFrom = new[] { 0 }; g.RestrVia = new[] { 1 }; g.RestrTo = new[] { 1 }; g.RestrKind = new byte[] { 0 };
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(100, 0), 90f, new Vector2(200, 150), p));
            AssertValid(g, p);
            Assert.True(p.Length > 350f, "goes round via node 0 instead of the forbidden right turn");
            g.RestrKind = new byte[] { 1 }; g.RestrTo = new[] { 4 };
            Assert.False(g.TurnAllowed(0, 1, 1));
            Assert.True(g.TurnAllowed(0, 1, 4));
        }

        [Fact]
        public void Synthetic_ManeuverLeftTurnAtJunction()
        {
            var g = Square(0);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(50, 0), 90f, new Vector2(200, 150), p));
            Assert.Equal(2, p.ManCount);
            Assert.Equal(Maneuver.Left, p.ManType[0]);
            Assert.Equal("Prawa", g.Names[p.ManName[0]]);
            Assert.Equal(150f, p.S[p.ManPoint[0]], 0.5);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(50, 0), 90f, new Vector2(350, 0), p));
            Assert.Equal(1, p.ManCount);
            Assert.Equal(Maneuver.Arrive, p.ManType[0]);
        }

        [Fact]
        public void Synthetic_RoundaboutExitNumber()
        {
            float r = 30f;
            var nodes = new[]
            {
                new Vector2(-r, 0), new Vector2(0, -r), new Vector2(r, 0), new Vector2(0, r),
                new Vector2(-200, 0), new Vector2(0, -200), new Vector2(200, 0), new Vector2(0, 200),
            };
            byte rb = RouteGraph.FlagRoundabout | RouteGraph.FlagOneway;
            var g = Build(nodes, new (int, int, byte, string)[]
            {
                (0, 1, rb, "Rondo"), (1, 2, rb, "Rondo"), (2, 3, rb, "Rondo"), (3, 0, rb, "Rondo"),
                (4, 0, 0, "Zachodnia"), (1, 5, 0, "Południowa"), (2, 6, 0, "Wschodnia"), (3, 7, 0, "Północna"),
            });
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(-150, 0), 90f, new Vector2(0, 150), p));
            AssertValid(g, p);
            Assert.Equal(Maneuver.Roundabout, p.ManType[0]);
            Assert.Equal(3, p.ManExit[0]);
            Assert.Equal("Północna", g.Names[p.ManName[0]]);
            Assert.True(p.ManTurn[0] < -45f, "north from an eastbound entry is a left turn overall");
        }

        [Fact]
        public void Tracker_OffRouteTriggersReplan()
        {
            var g = Region_();
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Vector2 a = k_Kombatantow, b = k_AndersaSE;
            Assert.Equal(PlanStatus.Ok, planner.Plan(a, float.NaN, b, p));
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            Vector2 at = p.Points[p.Count / 3];
            Vector2 dir = (p.Points[p.Count / 3 + 1] - at).normalized;
            float heading = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            tr.Update(p, at, heading, 10f, 0.1f, ref gd);
            Assert.True(gd.OnRoute);
            Assert.True(gd.OffRouteM < 0.5f);
            Assert.True(gd.Next >= 0);
            Assert.True(gd.RemainingM > 0f);
            Assert.True(gd.RemainingM < p.Length);

            Vector2 off = at + new Vector2(dir.y, -dir.x) * 40f;
            for (int i = 0; i < 20; i++) tr.Update(p, off, heading, 10f, 0.1f, ref gd);
            Assert.False(gd.NeedsReroute, "hold time not over yet (2 s < 2.5 s)");
            for (int i = 0; i < 10; i++) tr.Update(p, off, heading, 10f, 0.1f, ref gd);
            Assert.True(gd.NeedsReroute);

            int v = p.Version;
            var st = planner.Plan(off, heading, p.Destination, p);
            Assert.True(st == PlanStatus.Ok || st == PlanStatus.StartOffRoad);
            if (st != PlanStatus.Ok) Assert.True(p.HasRoute && p.Version == v, "a failed re-plan keeps the current route");
            if (st == PlanStatus.Ok)
            {
                Assert.NotEqual(v, p.Version);
                Assert.True(Vector2.Distance(p.Points[0], off) < RoutePlanner.SnapStartM + 1f);
                tr.Update(p, p.Points[0], heading, 10f, 0.1f, ref gd);
                Assert.False(gd.NeedsReroute, "new route: timer re-armed");
            }

            Assert.True(p.HasRoute);
            tr.Update(p, p.Points[p.Count - 1], heading, 1f, 0.1f, ref gd);
            Assert.True(gd.Arrived);
        }

        static byte[] SerializeKrtg(RouteGraph g, int version, byte[][] fwdLanes, byte[][] bwdLanes,
            params (byte kind, int[] path)[] viaWay) => SerializeKrtg(g, version, fwdLanes, bwdLanes, null, viaWay);

        static byte[] SerializeKrtg(RouteGraph g, int version, byte[][] fwdLanes, byte[][] bwdLanes,
            (byte kmh, byte source)[] reverseSpeeds, (byte kind, int[] path)[] viaWay)
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms, Encoding.UTF8);
            w.Write((byte)'K'); w.Write((byte)'R'); w.Write((byte)'T'); w.Write((byte)'G');
            w.Write((ushort)version);
            w.Write((ushort)g.Names.Length);
            foreach (var n in g.Names) { var b = Encoding.UTF8.GetBytes(n); w.Write((ushort)b.Length); w.Write(b); }
            w.Write((uint)g.NodeCount);
            for (int i = 0; i < g.NodeCount; i++) { w.Write(g.NodePos[i].x); w.Write(g.NodePos[i].y); w.Write(g.NodeFlags[i]); }
            w.Write((uint)g.EdgeCount);
            for (int e = 0; e < g.EdgeCount; e++)
            {
                w.Write((uint)g.EdgeFrom[e]); w.Write((uint)g.EdgeTo[e]); w.Write(g.EdgeLength[e]); w.Write(g.EdgeClass[e]);
                w.Write(g.EdgeFlags[e]); w.Write(g.EdgeName[e]); w.Write(g.EdgeMaxSpeed[e]); w.Write((byte)(g.EdgeMaxSpeedOsm[e] ? 1 : 0));
                w.Write((ushort)(g.EdgeStart[e + 1] - g.EdgeStart[e]));
                if (version >= 2) { w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); }
                if (version == 4) { w.Write(reverseSpeeds[e].kmh); w.Write(reverseSpeeds[e].source); }
                for (int k = g.EdgeStart[e]; k < g.EdgeStart[e + 1]; k++) { w.Write(g.Points[k].x); w.Write(g.Points[k].y); }
            }
            w.Write((ushort)g.RestrFrom.Length);
            for (int i = 0; i < g.RestrFrom.Length; i++)
            { w.Write((uint)g.RestrFrom[i]); w.Write((uint)g.RestrVia[i]); w.Write((uint)g.RestrTo[i]); w.Write(g.RestrKind[i]); }
            if (version >= 2)
            {
                int blocks = 0;
                for (int e = 0; e < g.EdgeCount; e++) if ((fwdLanes?[e]?.Length ?? 0) + (bwdLanes?[e]?.Length ?? 0) > 0) blocks++;
                w.Write((uint)blocks);
                for (int e = 0; e < g.EdgeCount; e++)
                {
                    var f = fwdLanes?[e]; var b = bwdLanes?[e];
                    if ((f?.Length ?? 0) + (b?.Length ?? 0) == 0) continue;
                    w.Write((uint)e); w.Write((byte)(f?.Length ?? 0)); w.Write((byte)(b?.Length ?? 0));
                    if (f != null) foreach (var m in f) w.Write(m);
                    if (b != null) foreach (var m in b) w.Write(m);
                }
            }
            if (version >= 3)
            {
                w.Write((uint)viaWay.Length);
                foreach (var (kind, path) in viaWay)
                {
                    w.Write(kind);
                    w.Write((ushort)path.Length);
                    foreach (int d in path) w.Write((uint)d);
                }
            }
            w.Flush();
            return ms.ToArray();
        }

        [Fact]
        public void Parse_KrtgV2AndV3LaneBlocks_V1Empty_V5Rejected()
        {
            var g = Square(0);
            var fwd = new byte[g.EdgeCount][]; var bwd = new byte[g.EdgeCount][];
            fwd[0] = new byte[] { RouteGraph.LaneLeft | RouteGraph.LaneThrough, RouteGraph.LaneThrough, RouteGraph.LaneRight };
            bwd[0] = new byte[] { RouteGraph.LaneThrough };
            var g2 = RouteGraph.Parse(SerializeKrtg(g, 2, fwd, bwd));
            Assert.Equal(3, g2.LaneCount(0, false));
            Assert.Equal(1, g2.LaneCount(0, true));
            Assert.Equal(RouteGraph.LaneLeft | RouteGraph.LaneThrough, g2.LaneMask(0, false, 0));
            Assert.Equal(RouteGraph.LaneRight, g2.LaneMask(0, false, 2));
            Assert.Equal(RouteGraph.LaneThrough, g2.LaneMask(0, true, 0));
            Assert.Equal(0, g2.LaneCount(1, false));
            Assert.Equal(550, Region_().NodeCount);
            var g1 = RouteGraph.Parse(SerializeKrtg(g, 1, fwd, bwd));
            Assert.Equal(0, g1.LaneCount(0, false));
            var g3 = RouteGraph.Parse(SerializeKrtg(g, 3, fwd, bwd, (0, new[] { 0, 2, 4 })));
            Assert.Equal(3, g3.Version);
            Assert.Equal(3, g3.LaneCount(0, false));
            Assert.Throws<System.FormatException>(() => RouteGraph.Parse(SerializeKrtg(g, 5, fwd, bwd)));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void KrtgV4_UsesDirectionalLimitForPartialAndFullEdges(bool backwardOsm)
        {
            var raw = Build(new[] { Vector2.zero, new Vector2(100, 0), new Vector2(200, 0), new Vector2(300, 0) },
                new (int, int, byte, string)[] { (0, 1, 0, "Test"), (1, 2, 0, "Test"), (2, 3, 0, "Test") });
            byte backwardLimit = backwardOsm ? (byte)70 : (byte)0;
            byte source = backwardOsm ? (byte)1 : (byte)0;
            var reverseSpeeds = new (byte, byte)[] { (70, source), (70, source), (70, source) };
            for (int e = 0; e < raw.EdgeCount; e++)
            {
                raw.EdgeMaxSpeed[e] = 40;
                raw.EdgeMaxSpeedOsm[e] = true;
            }
            var g = RouteGraph.Parse(SerializeKrtg(raw, 4, null, null, reverseSpeeds, System.Array.Empty<(byte, int[])>()));
            Assert.Equal(4, g.Version);
            Assert.Equal((byte)40, g.OsmSpeed(1, false));
            Assert.Equal(backwardLimit, g.OsmSpeed(1, true));

            var path = RoutePath.For(g);
            var planner = new RoutePlanner(g);
            var west = new Vector2(20, 0);
            var east = new Vector2(280, 0);
            Assert.Equal(PlanStatus.Ok, planner.Plan(west, 90f, east, path));
            Assert.Equal(260f * 3.6f / 32f, path.CostSeconds, 4);
            Assert.All(path.Limit.Take(path.Count), limit => Assert.Equal((byte)40, limit));
            Assert.Equal(PlanStatus.Ok, planner.Plan(east, -90f, west, path));
            Assert.Equal(260f * 3.6f / (backwardOsm ? 56f : 30f), path.CostSeconds, 4);
            Assert.All(path.Limit.Take(path.Count), limit => Assert.Equal(backwardLimit, limit));
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(180, 0), -90f, new Vector2(130, 0), path));
            Assert.Equal(50f * 3.6f / (backwardOsm ? 56f : 30f), path.CostSeconds, 4);
        }

        static RouteGraph ViaWayGraph()
        {
            const byte one = RouteGraph.FlagOneway;
            return Build(new[]
            {
                new Vector2(-200, 0), new Vector2(0, 0), new Vector2(200, 0), new Vector2(400, 0),
                new Vector2(600, 0), new Vector2(0, -200), new Vector2(-200, -200),
                new Vector2(200, 200), new Vector2(400, 200),
            }, new (int, int, byte, string)[]
            {
                (0, 1, one, "From"), (2, 1, 0, "Via"), (2, 3, one, "Via"), (3, 4, one, "To"),
                (1, 5, one, "Loop"), (5, 6, one, "Loop"), (6, 1, one, "Loop"),
                (2, 7, one, "Via exit"), (3, 8, one, "Other exit"),
            });
        }

        [Fact]
        public void ViaWayNo_UsesSecondHistoryOnSameEdge_AndAllowsStartingOnVia()
        {
            var raw = ViaWayGraph();
            var g = RouteGraph.Parse(SerializeKrtg(raw, 3, null, null, (0, new[] { 0, 3, 4, 6 })));
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            var start = new Vector2(-100, 0);
            var goal = new Vector2(500, 0);
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, 90f, goal, p));
            Assert.Equal(new[] { 0, 8, 10, 12, 3, 4, 6 }, p.Directed[..p.DirectedCount]);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(100, 0), 90f, goal, p));
            Assert.Equal(new[] { 3, 4, 6 }, p.Directed[..p.DirectedCount]);
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, 90f, new Vector2(200, 100), p));
            Assert.Equal(new[] { 0, 3, 14 }, p.Directed[..p.DirectedCount]);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) planner.Plan(start, 90f, goal, p);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(0L, bytes);
        }

        [Fact]
        public void ViaWayOnly_RejectsEarlyExits_AndAcceptsBothListedContinuations()
        {
            var g = RouteGraph.Parse(SerializeKrtg(ViaWayGraph(), 3, null, null,
                (1, new[] { 0, 3, 4, 6 }), (1, new[] { 0, 3, 4, 16 })));
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            var start = new Vector2(-100, 0);
            Assert.Equal(PlanStatus.NoPath, planner.Plan(start, 90f, new Vector2(0, -100), p));
            Assert.Equal(PlanStatus.NoPath, planner.Plan(start, 90f, new Vector2(200, 100), p));
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, 90f, new Vector2(300, 0), p));
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, 90f, new Vector2(500, 0), p));
            Assert.Equal(PlanStatus.Ok, planner.Plan(start, 90f, new Vector2(400, 100), p));
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(100, 0), 90f, new Vector2(200, 100), p));
        }

        [Fact]
        public void ViaWayNo_ChecksOverlappingShorterBan()
        {
            var g = RouteGraph.Parse(SerializeKrtg(ViaWayGraph(), 3, null, null,
                (0, new[] { 0, 3, 4, 6 }), (0, new[] { 3, 4, 16 })));
            var planner = new RoutePlanner(g) { RelaxTruckLimits = true };
            Assert.Equal(PlanStatus.NoPath, planner.Plan(new Vector2(-100, 0), 90f, new Vector2(400, 100), RoutePath.For(g)));
        }

        [Fact]
        public void Parse_KrtgV3RejectsInvalidSequencesAndTruncation()
        {
            var g = ViaWayGraph();
            foreach (var path in new[] { new[] { 0, 3 }, new[] { 0, 3, 18 }, new[] { 1, 3, 4 }, new[] { 0, 2, 4 } })
                Assert.Throws<System.FormatException>(() => RouteGraph.Parse(SerializeKrtg(g, 3, null, null, (0, path))));
            var bytes = SerializeKrtg(g, 3, null, null, (0, new[] { 0, 3, 4, 6 }));
            Assert.Throws<System.FormatException>(() => RouteGraph.Parse(bytes[..^1]));
            Assert.Throws<System.FormatException>(() => RouteGraph.Parse(SerializeKrtg(g, 3, null, null, (2, new[] { 0, 3, 4 }))));
        }

        [Fact]
        public void LaneGuidance_ClassBit()
        {
            Assert.Equal(RouteGraph.LaneThrough, LaneGuidance.ClassBit(0f));
            Assert.Equal(RouteGraph.LaneThrough, LaneGuidance.ClassBit(-24f));
            Assert.Equal(RouteGraph.LaneSlightRight, LaneGuidance.ClassBit(30f));
            Assert.Equal(RouteGraph.LaneSlightLeft, LaneGuidance.ClassBit(-45f));
            Assert.Equal(RouteGraph.LaneRight, LaneGuidance.ClassBit(90f));
            Assert.Equal(RouteGraph.LaneLeft, LaneGuidance.ClassBit(-135f));
            Assert.Equal(RouteGraph.LaneRight, LaneGuidance.ClassBit(140f));
            Assert.Equal(RouteGraph.LaneReverse, LaneGuidance.ClassBit(178f));
        }

        [Fact]
        public void Synthetic_LaneGuidanceForNextManeuver()
        {
            var g = Square(0);
            var fwd = new byte[g.EdgeCount][];
            fwd[0] = new byte[] { RouteGraph.LaneLeft | RouteGraph.LaneThrough, RouteGraph.LaneThrough, RouteGraph.LaneRight };
            g.BuildLaneIndex(fwd, null);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(50, 0), 90f, new Vector2(200, 150), p));
            Assert.Equal(2, p.ManCount);
            Assert.Equal(Maneuver.Left, p.ManType[0]);
            Assert.Equal(3, p.ManLaneCount[0]);
            Assert.Equal(RouteGraph.LaneLeft, p.ManLaneCls[0]);
            Assert.Equal(0b001u, p.ManLanesAllowed[0]);
            Assert.Equal(0b001u, p.ManLanesRec[0]);
            Assert.Equal(0, p.ManIn[0]);
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            tr.Update(p, new Vector2(50, 0), 90f, 0f, 0.02f, ref gd);
            Assert.Equal(0, gd.Next);
            Assert.Equal(3, gd.NextLaneCount);
            Assert.Equal(0b001u, gd.NextLanesAllowed);
            Assert.Equal(0b001u, gd.NextLanesRec);
            Assert.Equal(0, gd.NextLaneSrc);
            p.SetLaneGuidance(g, 0, p.ManIn[0], 0f);
            Assert.Equal(RouteGraph.LaneThrough, p.ManLaneCls[0]);
            Assert.Equal(0b011u, p.ManLanesAllowed[0]);
            Assert.Equal(0b010u, p.ManLanesRec[0]);
        }

        [Fact]
        public void ZeroGc_LaneGuidanceInDrivingLoop()
        {
            var g = Square(0);
            var fwd = new byte[g.EdgeCount][];
            fwd[0] = new byte[] { RouteGraph.LaneLeft | RouteGraph.LaneThrough, RouteGraph.LaneThrough, RouteGraph.LaneRight };
            g.BuildLaneIndex(fwd, null);
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, planner.Plan(new Vector2(50, 0), 90f, new Vector2(200, 150), p));
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            tr.Update(p, new Vector2(50, 0), 90f, 5f, 0.02f, ref gd);
            Assert.Equal(0b001u, gd.NextLanesAllowed);
            GcAllocCounter.AssertZero(() =>
            {
                for (int i = 0; i < 10; i++) planner.Plan(new Vector2(50, 0), 90f, new Vector2(200, 150), p);
                for (int i = 0; i < 2000; i++) tr.Update(p, p.Points[i % p.Count], 90f, 10f, 0.02f, ref gd);
            }, message: "planning with lane guidance + tracking allocate nothing");
        }

        [Fact]
        public void ZeroGc_PlanAndTrack()
        {
            var g = Region_();
            var planner = new RoutePlanner(g);
            var p = RoutePath.For(g);
            var tr = new RouteTracker();
            var gd = new NavGuidance();
            Vector2 a = k_Kombatantow, b = k_AndersaSE;
            Assert.Equal(PlanStatus.Ok, planner.Plan(a, 0f, b, p));
            for (int i = 0; i < 50; i++) tr.Update(p, p.Points[i % p.Count], 0f, 10f, 0.02f, ref gd);
            GcAllocCounter.AssertZero(() =>
            {
                for (int i = 0; i < 10; i++) planner.Plan(i % 2 == 0 ? a : b, float.NaN, i % 2 == 0 ? b : a, p);
                for (int i = 0; i < 2000; i++) tr.Update(p, p.Points[(i / 3) % p.Count] + new Vector2(1f, 0f), i * 0.5f, 10f, 0.02f, ref gd);
            }, message: "routing / re-planning and guidance allocate nothing");

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) planner.Plan(i % 2 == 0 ? a : b, float.NaN, i % 2 == 0 ? b : a, p);
            Debug.Log($"[NAV] plan Kombatantow <-> Andersa: {sw.Elapsed.TotalMilliseconds / 20.0:F3} ms per plan, expanded {planner.LastExpanded}");
        }
    }
}
