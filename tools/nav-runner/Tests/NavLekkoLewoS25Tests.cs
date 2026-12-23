// mistral-gps-lekko-lewo-s25 — GPS said "slightly left" while driving STRAIGHT (ul. Maczka, bialystok-maczka:
// junctions at the route edges w257357743:2629158252-2357583392, w257355873:1889474201-2357579520,
// w257357907:5837318149-2357570527, w606396474:282520087-1847317032 — route turn -0.18..-0.56 deg, a shallow
// trunk_link exit beside it). RoutePlanner.BuildManeuvers emitted SlightLeft/Right whenever the straightest other
// choice sat within 20 deg of a near-straight leg. The fixed rule (ADR 1078): staying on the same road while
// driving nearly straight is NOT a "slight" manoeuvre; real forks (branch >= 10 deg) and real exits onto another
// road / link keep their side indication.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Core.Navigation;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public class NavLekkoLewoS25Tests
    {
        readonly ITestOutputHelper _out;
        public NavLekkoLewoS25Tests(ITestOutputHelper output) => _out = output;

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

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

        /// <summary>Eastbound main road 0 -> 1 -> 2 plus one branch at node 1 with signed turn
        /// <paramref name="branchDeg"/> (+ = right, i.e. towards -y when heading +x).</summary>
        static RouteGraph ForkGraph(float branchDeg, string mainName, string branchName, byte branchFlags, out Vector2 branchEnd)
        {
            float a = branchDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));   // +deg = right of +x
            branchEnd = new Vector2(200, 0) + dir * 120f;
            var nodes = new[] { new Vector2(0, 0), new Vector2(200, 0), new Vector2(400, 0), branchEnd };
            return Build(nodes, new (int, int, byte, string)[]
            {
                (0, 1, 0, mainName), (1, 2, 0, mainName), (1, 3, branchFlags, branchName),
            });
        }

        static List<(Maneuver type, float turn)> NonArrive(RoutePath p)
        {
            var list = new List<(Maneuver, float)>();
            for (int k = 0; k < p.ManCount; k++)
                if (p.ManType[k] != Maneuver.Arrive) list.Add((p.ManType[k], p.ManTurn[k]));
            return list;
        }

        [Fact]
        public void StraightWithShallowExit_SameStreet_IsNotASlightTurn()
        {
            var g = ForkGraph(15f, "Main", "Exit", 0, out _);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(new Vector2(100, 0), float.NaN, new Vector2(300, 0), p));
            var mans = NonArrive(p);
            Assert.Empty(mans);   // pre-fix this was SlightRight at t = 0 deg (the ul. Maczka bug)
        }

        [Theory]
        [InlineData(15f, Maneuver.SlightRight)]   // fork, right branch taken
        [InlineData(-18f, Maneuver.SlightLeft)]     // fork, left branch taken
        public void RealFork_BranchAtLeast10Deg_KeepsSideIndication(float branchDeg, Maneuver expected)
        {
            var g = ForkGraph(branchDeg, "Main", "Main", 0, out Vector2 branchEnd);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(new Vector2(100, 0), float.NaN, branchEnd, p));
            var mans = NonArrive(p);
            Assert.Single(mans);
            Assert.Equal(expected, mans[0].type);
            Assert.True(Mathf.Abs(mans[0].turn - branchDeg) < 2f, $"turn {mans[0].turn:F2} vs branch {branchDeg}");
        }

        [Fact]
        public void ShallowExitOntoDifferentNamedStreet_KeepsCallout()
        {
            // Taking a shallow (+6 deg) exit onto ANOTHER street is a real manoeuvre: keep "slight right".
            var g = ForkGraph(6f, "Main", "Zjazd", 0, out Vector2 branchEnd);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(new Vector2(100, 0), float.NaN, branchEnd, p));
            var mans = NonArrive(p);
            Assert.Single(mans);
            Assert.Equal(Maneuver.SlightRight, mans[0].type);
        }

        [Fact]
        public void UnnamedRoad_ContinuationWithShallowExit_IsNotASlightTurn()
        {
            var g = ForkGraph(8f, "", "", RouteGraph.FlagLink, out _);   // exit is a link, route continues unnamed
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(new Vector2(100, 0), float.NaN, new Vector2(300, 0), p));
            Assert.Empty(NonArrive(p));
        }

        [Fact]
        public void UnnamedRoad_TakingTheLink_KeepsCallout()
        {
            var g = ForkGraph(6f, "", "", RouteGraph.FlagLink, out Vector2 branchEnd);
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g).Plan(new Vector2(100, 0), float.NaN, branchEnd, p));
            var mans = NonArrive(p);
            Assert.Single(mans);
            Assert.Equal(Maneuver.SlightRight, mans[0].type);   // the taken edge is a link: not "the same road"
        }

        // ------------------------------------------------------------------ real data: the 4 ul. Maczka junctions

        // Junction node (KRTG id, EPSG:2180) of each route edge named in the task; the route enters the edge
        // from its "to" end (westbound oneway carriageway), so the junction is the edge's to-node.
        [Theory]
        [InlineData("n2357583392", 775690.893, 596180.257)]   // w257357743:2629158252-2357583392  (jezewo-materialy)
        [InlineData("n2357579520", 775223.228, 596170.934)]   // w257355873:1889474201-2357579520  (jezewo-powrot)
        [InlineData("n2357570527", 776084.907, 596178.743)]   // w257357907:5837318149-2357570527  (jezewo-powrot)
        [InlineData("n1847317032", 776441.321, 596220.791)]   // w606396474:282520087-1847317032  (jezewo-powrot)
        public void Maczka_Junction_DrivingStraightIsStraight(string osmNode, double e, double n)
        {
            var g = RouteGraph.Load("bialystok-maczka");
            Assert.NotNull(g);
            var a = Anchor("bialystok-maczka");
            Assert.True(a.ok, "bialystok-maczka origin");
            Vector2 j = new Vector2((float)(e - a.x), (float)(n - a.y));
            int node = -1; float best = float.MaxValue;
            for (int i = 0; i < g.NodeCount; i++)
            {
                float d2 = (g.NodePos[i] - j).sqrMagnitude;
                if (d2 < best) { best = d2; node = i; }
            }
            Assert.True(best < 4f, $"{osmNode}: junction node in graph (dist {Mathf.Sqrt(best):F2} m)");
            // All Maczka directed edges arriving at / leaving the node; take the straightest in->out pair
            // (the way the route continues through the junction - direction differs per carriageway).
            var ins = new List<int>(); var outs = new List<int>();
            for (int ed = 0; ed < g.EdgeCount; ed++)
            {
                if (!g.Names[g.EdgeName[ed]].Contains("Maczka")) continue;
                if (g.EdgeTo[ed] == node) ins.Add(ed * 2);
                else if (g.EdgeFrom[ed] == node && !g.IsOneway(ed)) ins.Add(ed * 2 + 1);
                if (g.EdgeFrom[ed] == node) outs.Add(ed * 2);
                else if (g.EdgeTo[ed] == node && !g.IsOneway(ed)) outs.Add(ed * 2 + 1);
            }
            int inD = -1, outD = -1; float bestTurn = 180f;
            foreach (int di in ins) foreach (int dou in outs)
            {
                Vector2 iDir = g.DirectionAt(di, g.GeomLength(di >> 1) - 8f, 8f);
                float turn = Mathf.Abs(Vector2.SignedAngle(g.DirectionAt(dou, 8f, 8f), iDir));
                if (turn < bestTurn) { bestTurn = turn; inD = di; outD = dou; }
            }
            Assert.True(inD >= 0 && outD >= 0 && bestTurn < 25f,
                $"{osmNode}: straight Maczka continuation through the node (best turn {bestTurn:F1} deg)");
            int inE = inD >> 1, outE = outD >> 1;
            Vector2 inDir2 = g.DirectionAt(inD, g.GeomLength(inE) - 8f, 8f);
            float hdg = Mathf.Atan2(inDir2.x, inDir2.y) * Mathf.Rad2Deg;
            Vector2 start = g.PointAlong(inD, g.GeomLength(inE) - 40f);
            Vector2 goal = g.PointAlong(outD, Mathf.Min(25f, g.GeomLength(outE) * 0.8f));
            var p = RoutePath.For(g);
            Assert.Equal(PlanStatus.Ok, new RoutePlanner(g) { AllowTileExit = true }.Plan(start, hdg, goal, p));
            bool passes = false;
            for (int i = 0; i < p.DirectedCount; i++)
                if (p.Directed[i] == inD || p.Directed[i] == outD) passes = true;
            Assert.True(passes, $"{osmNode}: the planned route drives the in/out Maczka edges through the junction");
            for (int k = 0; k < p.ManCount; k++)
            {
                if (p.ManType[k] == Maneuver.Arrive) continue;
                Vector2 mp = p.Points[p.ManPoint[k]];
                Assert.True(Vector2.Distance(mp, g.NodePos[node]) > 30f,
                    $"{osmNode}: manoeuvre {k} {p.ManType[k]} {p.ManTurn[k]:F2} deg sits at the junction " +
                    $"({mp.x:F1},{mp.y:F1}) — driving straight through it must not be announced (pre-fix: SlightLeft ~-0.2..-0.6 deg)");
            }
        }

        static (bool ok, double x, double y) Anchor(string id)
        {
            string file = Path.Combine(Root, "Data", "Regions", id, "region.yaml");
            var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(file),
                @"origin:\s*\r?\n\s+x: ([\d.]+)\s*\r?\n\s+y: ([\d.]+)");
            return (m.Success,
                double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ real data: full routes of the 5 accepted offers

        public sealed class DumpMan
        {
            public string trip { get; set; }
            public string region { get; set; }
            public int manIdx { get; set; }
            public string type { get; set; }
            public float turnDeg { get; set; }
            public float sM { get; set; }
            public double x2180 { get; set; }
            public double y2180 { get; set; }
            public string inName { get; set; }
            public string outName { get; set; }
            public int inFlags { get; set; }
            public int outFlags { get; set; }
            public int inClass { get; set; }
            public int outClass { get; set; }
            public float straightestOtherDeg { get; set; }
        }
        public sealed class DumpDoc
        {
            public string note { get; set; }
            public List<string> trips { get; set; } = new List<string>();
            public List<DumpMan> maneuvers { get; set; } = new List<DumpMan>();
        }

        static Dictionary<string, (double ax, double ay)> LoadAnchors()
        {
            var dict = new Dictionary<string, (double, double)>(StringComparer.OrdinalIgnoreCase);
            foreach (var dir in Directory.GetDirectories(Path.Combine(Root, "Data", "Regions")))
            {
                string ry = Path.Combine(dir, "region.yaml");
                if (!File.Exists(ry)) continue;
                double ax = 0, ay = 0; bool inOrigin = false, hasX = false, hasY = false;
                foreach (var raw in File.ReadAllLines(ry))
                {
                    if (!raw.StartsWith(" ") && !raw.StartsWith("\t")) inOrigin = raw.TrimStart().StartsWith("origin:");
                    else if (inOrigin)
                    {
                        var t = raw.Trim();
                        if (t.StartsWith("x:") && double.TryParse(t.Substring(2).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ax)) hasX = true;
                        if (t.StartsWith("y:") && double.TryParse(t.Substring(2).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ay)) hasY = true;
                    }
                }
                if (hasX && hasY) dict[Path.GetFileName(dir)] = (ax, ay);
            }
            return dict;
        }

        static NavTripsData LoadCatalog() =>
            JsonUtility.FromJson<NavTripsData>(File.ReadAllText(Path.Combine(Root, "game", "Assets", "_Project", "Gameplay", "Resources", "Nav", "cargo_trips.authored.json")));

        /// <summary>Same straightest-other computation as RoutePlanner.BuildManeuvers (evidence in the dump).</summary>
        static float StraightestOther(RouteGraph g, int inD, int outD)
        {
            int ep = inD >> 1, ec = outD >> 1;
            int node = g.StartNode(outD);
            Vector2 inDir = g.DirectionAt(inD, g.GeomLength(ep) - 8f, 8f);
            float best = 180f;
            for (int k = g.OutStart[node]; k < g.OutStart[node + 1]; k++)
            {
                int d = g.OutDirected[k], e = d >> 1;
                if (e == ep || e == ec || !g.TurnAllowed(ep, node, e)) continue;
                best = Mathf.Min(best, Mathf.Abs(Vector2.SignedAngle(g.DirectionAt(d, 8f, 8f), inDir)));
            }
            return best;
        }

        static List<(NavTrip trip, DumpDoc doc, List<DumpMan> all)> PlanAcceptedOffers()
        {
            var catalog = LoadCatalog();
            var anchors = LoadAnchors();
            var accepted = catalog.trips.Where(t => t.surveyAccepted).ToList();
            Assert.Equal(5, accepted.Count);
            var result = new List<(NavTrip, DumpDoc, List<DumpMan>)>();
            foreach (var job in accepted)
            {
                var trip = new NavTrip(job, id => anchors.TryGetValue(id, out var a) ? (true, a.ax, a.ay) : (false, 0d, 0d), strict: true);
                Assert.False(trip.Failed, $"{job.id}: ctor: {trip.FailReason}");
                trip.SetCurrent(job.tiles[0]);
                trip.Truck = new TruckLimits { HeightCm = 400, WeightCt = (ushort)Math.Ceiling(job.grossKg / 10.0) };
                var a0 = anchors[job.tiles[0]];
                var startLocal = new Vector2((float)(job.pickupX - a0.ax), (float)(job.pickupY - a0.ay));
                bool done = false;
                for (int step = 0; step < job.tiles.Length + 2 && !done; step++) done = trip.StepPlan(startLocal, float.NaN);
                Assert.True(done && !trip.Failed, $"{job.id}: planning failed: {trip.FailReason}");
                Assert.Equal(job.tiles.Length, trip.Compose(a0.ax, a0.ay));
                var doc = new DumpDoc { note = "mistral-gps-lekko-lewo-s25 full offer route" };
                doc.trips.Add($"{job.id} lenM={trip.Combined.Length:F1}");
                var all = new List<DumpMan>();
                for (int li = 0; li < trip.Legs.Length; li++)
                {
                    var leg = trip.Legs[li];
                    if (!leg.Planned) continue;
                    var g = leg.Graph; var p = leg.Path;
                    for (int k = 0; k < p.ManCount; k++)
                    {
                        int inD = p.ManIn[k];
                        int i = inD >= 0 ? Array.IndexOf(p.Directed, inD, 0, p.DirectedCount) + 1 : -1;
                        int outD = i >= 0 && i < p.DirectedCount ? p.Directed[i] : -1;
                        int inE = inD >= 0 ? inD >> 1 : -1, outE = outD >= 0 ? outD >> 1 : -1;
                        var mp = p.Points[p.ManPoint[k]];
                        all.Add(new DumpMan
                        {
                            trip = job.id, region = leg.RegionId, manIdx = k,
                            type = p.ManType[k].ToString(), turnDeg = p.ManTurn[k],
                            sM = p.S[p.ManPoint[k]],
                            x2180 = leg.AnchorX + mp.x, y2180 = leg.AnchorY + mp.y,
                            inName = inE >= 0 ? g.Names[g.EdgeName[inE]] : "",
                            outName = outE >= 0 ? g.Names[g.EdgeName[outE]] : "",
                            inFlags = inE >= 0 ? g.EdgeFlags[inE] : 0,
                            outFlags = outE >= 0 ? g.EdgeFlags[outE] : 0,
                            inClass = inE >= 0 ? g.EdgeClass[inE] : -1,
                            outClass = outE >= 0 ? g.EdgeClass[outE] : -1,
                            straightestOtherDeg = inD >= 0 && outD >= 0 ? StraightestOther(g, inD, outD) : 180f,
                        });
                    }
                }
                doc.maneuvers.AddRange(all);
                result.Add((trip, doc, all));
            }
            return result;
        }

        /// <summary>Plans all 5 accepted offers and writes the full manoeuvre list to
        /// $KAMION_NAV_DUMP (default artifacts/mistral-gps-lekko-lewo-s25/maneuvers.json) — run before and after
        /// the RoutePlanner fix and diff the two files.</summary>
        [Fact]
        public void Offers_DumpManeuvers()
        {
            var planned = PlanAcceptedOffers();
            string dumpPath = Environment.GetEnvironmentVariable("KAMION_NAV_DUMP");
            if (string.IsNullOrEmpty(dumpPath)) dumpPath = Path.Combine(Root, "artifacts", "mistral-gps-lekko-lewo-s25", "maneuvers.json");
            Directory.CreateDirectory(Path.GetDirectoryName(dumpPath));
            var doc = new DumpDoc { note = "mistral-gps-lekko-lewo-s25 full offer routes (5 accepted offers, all legs)" };
            foreach (var (_, d, _) in planned) { doc.trips.AddRange(d.trips); doc.maneuvers.AddRange(d.maneuvers); }
            File.WriteAllText(dumpPath, JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true }));
            _out.WriteLine($"dump: {doc.maneuvers.Count} maneuvers -> {dumpPath}");
        }

        /// <summary>Post-fix invariants on the full routes of the 5 accepted offers:
        /// no Slight* remains at |turn| &lt; 10 deg on the same road; the 4 ul. Maczka junctions are clean;
        /// the real forks / real exits keep their side indication.</summary>
        [Fact]
        public void Offers_NoSpuriousSlight_MaczkaClean_RealForksKept()
        {
            var planned = PlanAcceptedOffers();
            var all = planned.SelectMany(x => x.all).ToList();
            foreach (var m in all.Where(m => m.type == "SlightLeft" || m.type == "SlightRight"))
            {
                bool sameRoad = m.inName == m.outName && (m.inName != "" || (m.inClass == m.outClass && (m.outFlags & RouteGraph.FlagLink) == 0))
                    && (m.outFlags & RouteGraph.FlagLink) == 0;
                Assert.False(Mathf.Abs(m.turnDeg) < 10f && sameRoad,
                    $"{m.trip}/{m.region} man {m.manIdx}: spurious {m.type} {m.turnDeg:F2} deg on the same road " +
                    $"('{m.inName}'->'{m.outName}', straightestOther {m.straightestOtherDeg:F1}) remains");
            }
            // the 4 ul. Maczka junctions (bialystok-maczka, EPSG:2180): no manoeuvre at all within 30 m
            var maczka = new (double e, double n)[] { (775690.893, 596180.257), (775223.228, 596170.934), (776084.907, 596178.743), (776441.321, 596220.791) };
            foreach (var m in all.Where(m => m.region == "bialystok-maczka"))
                foreach (var (e, n) in maczka)
                    Assert.True(Math.Sqrt((m.x2180 - e) * (m.x2180 - e) + (m.y2180 - n) * (m.y2180 - n)) > 30.0,
                        $"{m.trip}: manoeuvre {m.manIdx} {m.type} {m.turnDeg:F2} deg at ({m.x2180:F1},{m.y2180:F1}) sits at a Maczka junction ({e},{n})");
            // real forks / real exits still announced (measured pre-fix on these very routes):
            void Kept(string trip, string region, string type, float lo, float hi) =>
                Assert.True(all.Any(m => m.trip == trip && m.region == region && m.type == type && m.turnDeg >= lo && m.turnDeg <= hi),
                    $"missing kept manoeuvre {trip}/{region} {type} {lo}..{hi} deg");
            Kept("jezewo-materialy", "s8-11", "SlightRight", 12f, 17f);            // fork on S8, unnamed, branch ~13-16 deg
            Kept("etap2-powrot", "dw669-wiadukt", "SlightRight", 18f, 21f);        // Wiadukt -> Paderewskiego, real exit ~19.8 deg
            Kept("jezewo-powrot", "bialystok-industrial-c", "SlightRight", 13f, 16f); // Andersa -> unnamed exit ~14.9 deg
            Kept("dw669-palety", "dw669-wiadukt", "SlightRight", 3f, 5f);          // Paderewskiego -> unnamed shallow exit ~4 deg (name changes!)
        }
    }
}
