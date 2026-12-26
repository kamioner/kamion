using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.CabDisplays;
using Game.UI.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // Scanning resolves the active company. Never read or migrate a player's ledger in a fixture.
    internal sealed class DispatchTestCompany : System.IDisposable
    {
        readonly string root = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));

        public DispatchTestCompany(NavStreamFollower follower)
        {
            var store = new CompanyProfile.Store(root, EconomySettings.Load(System.IO.Path.Combine(root, "economy.json")));
            store.Create("Test");
            typeof(NavStreamFollower).GetProperty(nameof(follower.Companies)).SetValue(follower, store);
        }

        public void Dispose()
        {
            if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
        }
    }

    /// <summary>
    /// ADR 0300: the GPS follows the streamed tile. Owner's run Bialystok -> Tykocin (s24): the minimap showed the start
    /// region's streets behind the truck and nothing under it - the GPS stayed on the start region (only that region had a
    /// map, its frame was destroyed when the region unloaded). Checks: every corridor tile has a routing graph and a map;
    /// a region switch measures the truck in the new tile's frame (on a road of its graph) and an origin rebase moves
    /// nothing; neighbour maps are drawn around the current tile; the follower's seam hysteresis.
    /// </summary>
    public class NavStreamFollowTests
    {
        const string From = "bialystok-kleeberga", To = "bialystok-knyszynska";
        // first point of the knyszynska start route (Data/Regions/bialystok-knyszynska/route_start.json, region-local)
        static readonly Vector2 k_KnyStart = new Vector2(1021.99f, -711.892f);

        GameObject m_Host, m_Truck, m_RootA, m_RootB;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in new[] { m_Host, m_Truck, m_RootA, m_RootB }) if (go != null) Object.DestroyImmediate(go);
        }

        static TileGraph Graph() { var g = TileGraph.LoadDefault(); Assert.NotNull(g, "Resources/WorldStreaming/tile_graph"); return g; }

        [Test]
        public void ArrivalDropsYardAllowanceWhenUnloadBecomesAvailable()
        {
            m_Host = new GameObject("nav");
            m_Truck = new GameObject("truck");
            m_RootA = new GameObject("frame");
            var nav = NavigationService.Install(m_Host, m_Truck.transform, null, m_RootA.transform, From);
            nav.ActiveCargoId = "przejmij-zestaw";
            Assert.AreEqual(15, nav.MinutesLeft(334));
            nav.DeliveryDock = Vector2.zero;
            nav.YardSeconds = 35;
            Assert.AreEqual(3, nav.MinutesLeft(12));
            nav.ReadyToUnload = true;
            Assert.AreEqual(0, nav.MinutesLeft(12));
            nav.ReadyToUnload = false;
            Assert.AreEqual(3, nav.MinutesLeft(12));
        }

        // Replay a synthetic stationary GPS trace (WORKING_VALUE), with a northbound road.
        // Substitute only the job factory so this test needs no streamed scene or tractor prefab.
        [TestCase("stationary")]
        [TestCase("vibration")]
        [TestCase("departure")]
        [TestCase("rotation")]
        [TestCase("tile")]
        [TestCase("limits")]
        public void OfferScanTracksItsOriginalPose(string scenario)
        {
            m_Host = new GameObject("nav");
            m_Truck = new GameObject("truck");
            m_RootA = new GameObject("frame");
            var nav = NavigationService.Install(m_Host, m_Truck.transform, null, m_RootA.transform, From);
            var follower = NavStreamFollower.Install(m_Host, nav, null, m_Truck.transform);
            using var company = new DispatchTestCompany(follower);
            var start = new Vector2(0, 25);
            const float heading = 359.96f;
            nav.SetPoseForTest(start, heading, 0);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var type = typeof(NavStreamFollower);
            type.GetField("m_Jobs", flags).SetValue(follower, new NavTripsData());
            type.GetMethod("RefreshChoices", flags).Invoke(follower, new object[] { null });
            var ordinary = nav.TripIds;
            var step = type.GetMethod("StepChoices", flags);
            var current = type.GetMethod("OfferPoseIsCurrent", flags);

            var road = new RouteGraph
            {
                NodePos = new[] { Vector2.zero, Vector2.up * 50, Vector2.up * 100 },
                NodeFlags = new[] { RouteGraph.FlagNodeBoundary, (byte)0, RouteGraph.FlagNodeBoundary },
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 }, EdgeLength = new[] { 50f, 50f },
                EdgeClass = new byte[2], EdgeFlags = new byte[2], EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 50, 50 }, EdgeMaxSpeedOsm = new bool[2],
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { Vector2.zero, Vector2.up * 50, Vector2.up * 50, Vector2.up * 100 },
            };
            road.BuildAdjacency();
            var jobs = new[] { new NavTripData { id = "scan-a" }, new NavTripData { id = "scan-b" } };
            int creates = 0;
            NavTrip Create(NavTripData job)
            {
                creates++;
                job.tiles = new[] { From };
                job.goalTile = From;
                job.goalY = 75;
                var trip = new NavTrip(job, _ => (true, 0d, 0d), strict: true);
                trip.Legs[0].Graph = road;
                trip.SetCurrent(From);
                return trip;
            }
            var scan = type.GetField("m_OfferSearch", flags);
            ((System.IDisposable)scan.GetValue(follower)).Dispose();
            scan.SetValue(follower, NavTrip.PlanOffers(jobs, Create, start, heading).GetEnumerator());
            step.Invoke(follower, null);
            Assert.AreEqual(1, creates);
            CollectionAssert.Contains(nav.TripIds, "scan-a");
            switch (scenario)
            {
                case "vibration": nav.SetPoseForTest(start + new Vector2(.012f, -.009f), .04f, 0); break;
                case "departure": nav.SetPoseForTest(start + Vector2.up, heading, 1); break;
                case "rotation": nav.SetPoseForTest(start, 1, 0); break;
                case "tile": nav.regionId = To; break;
                case "limits": nav.Truck.WeightCt++; break;
            }
            bool valid = scenario == "stationary" || scenario == "vibration";
            bool reusable = (bool)current.Invoke(follower, null);
            step.Invoke(follower, null);
            int steps = 2;
            if (nav.TripChoicesPlanning)
            {
                if (scenario == "vibration") nav.SetPoseForTest(start - new Vector2(.012f, -.009f), 359.9f, 0);
                step.Invoke(follower, null);
                steps++;
            }
            Debug.Log($"[B-156] {scenario} steps={steps} creates={creates} reusable={reusable} ids={string.Join(",", nav.TripIds)}");
            Assert.IsFalse(nav.TripChoicesPlanning);
            Assert.AreEqual(valid, reusable);
            Assert.AreEqual(valid ? 3 : 2, steps);
            Assert.AreEqual(valid ? 2 : 1, creates);
            var expected = new System.Collections.Generic.List<string>(ordinary);
            if (valid) expected.AddRange(new[] { "scan-a", "scan-b" });
            CollectionAssert.AreEqual(expected, nav.TripIds);
        }

        [Test]
        public void EveryCorridorTileHasARoutingGraphAndAMap()
        {
            var g = Graph();
            var links = RouteLinks.LoadDefault(g);
            Assert.NotNull(links);
            int n = 0;
            foreach (var c in links.Corridors)
                foreach (var id in c.tiles)
                {
                    Assert.NotNull(RouteGraph.Load(id), "Resources/CabDisplay/Nav/" + id + "_route.bytes");
                    var m = NavMapData.Load(id);
                    Assert.NotNull(m, "Resources/CabDisplay/Nav/" + id + ".bytes (tools/ui/build_nav_map.py --region " + id + ")");
                    Assert.Greater(m.RoadCount, 0, id);
                    n++;
                }
            Assert.Greater(n, 20);
        }

        [Test]
        public void ShiftedMapMovesGeometryAndCombinedStaticHoldsBoth()
        {
            var a = NavMapData.Load(From);
            var b = NavMapData.Load(To);
            var off = new Vector2(-2048f, 0f);
            var s = b.Shifted(off);
            Assert.AreEqual(b.RoadPoints[0] + off, s.RoadPoints[0]);
            Assert.AreEqual(b.Min + off, s.Min);
            Assert.AreEqual(b.RoadPoints.Length, s.RoadPoints.Length);
            Assert.AreNotSame(b.RoadPoints, s.RoadPoints, "the source map is not modified");
            var ma = NavLayout.BuildStatic(a, DisplayPalette.NavDay, 1.6f);
            var mb = NavLayout.BuildStatic(s, DisplayPalette.NavDay, 1.6f);
            var mab = NavLayout.BuildStatic(new[] { a, s }, DisplayPalette.NavDay, 1.6f);
            try
            {
                Assert.AreEqual(ma.vertexCount + mb.vertexCount, mab.vertexCount);
                Assert.Less(mab.bounds.min.x, ma.bounds.min.x - 1000f, "neighbour drawn west of the current tile");
            }
            finally { Object.DestroyImmediate(ma); Object.DestroyImmediate(mb); Object.DestroyImmediate(mab); }
        }

        [Test]
        public void SwitchRegionMeasuresInTheNewTileAndRebaseMovesNothing()
        {
            var g = Graph();
            var ta = g.Tiles[g.IndexOf(From)];
            var tb = g.Tiles[g.IndexOf(To)];
            // world: tile A's root at the Unity origin, tile B's root at its origin difference (as TilePlacement places them)
            m_RootA = new GameObject("A");
            m_RootB = new GameObject("B");
            m_RootB.transform.position = new Vector3((float)(tb.anchorX - ta.anchorX), 0f, (float)(tb.anchorY - ta.anchorY));
            m_Truck = new GameObject("truck");
            m_Truck.transform.position = m_RootB.transform.position + new Vector3(k_KnyStart.x, 0f, k_KnyStart.y);
            m_Host = new GameObject("nav");
            var nav = NavigationService.Install(m_Host, m_Truck.transform, null, m_RootA.transform, From);
            Assert.IsTrue(nav.Ready);
            nav.SampleForTest();
            Assert.Less(nav.Position.x, -1000f, "in A's frame the truck stands beyond A's west edge (the s24 bug: no road under it)");
            int v0 = nav.MapVersion;

            var oldToNew = new Vector2((float)(ta.anchorX - tb.anchorX), (float)(ta.anchorY - tb.anchorY));
            Assert.IsTrue(nav.SwitchRegion(To, m_RootB.transform, oldToNew));
            Assert.AreEqual(To, nav.regionId);
            Assert.Greater(nav.MapVersion, v0);
            nav.SampleForTest();
            Assert.Less(Vector2.Distance(nav.Position, k_KnyStart), 0.01f);
            Assert.GreaterOrEqual(nav.Graph.Snap(nav.Position, 8f, out _, out _, out _), 0, "a road of the new tile under the truck");
            Assert.NotNull(nav.StaticMap(false));

            // origin rebase: every root and the truck move by the same offset (WorldStreamer.Rebase)
            var shift = new Vector3(-2048f, 0f, 0f);
            foreach (var t in new[] { m_RootA.transform, m_RootB.transform, m_Truck.transform }) t.position += shift;
            nav.SampleForTest();
            Assert.Less(Vector2.Distance(nav.Position, k_KnyStart), 0.01f, "no jump after a rebase");

            // neighbours around the current tile
            int v1 = nav.MapVersion;
            int vtx = nav.StaticMap(false).vertexCount;
            nav.SetNeighbourMaps(new[] { NavMapData.Load(From).Shifted(oldToNew) });
            Assert.Greater(nav.MapVersion, v1);
            Assert.AreEqual(1, nav.NeighbourCount);
            Assert.Greater(nav.StaticMap(false).vertexCount, vtx);

            var both = nav.StaticMap(false);
            Assert.IsTrue(nav.SwitchRegion(From, m_RootA.transform, -oldToNew, alreadyDrawn: true));
            Assert.AreSame(both, nav.StaticMap(false));
            var view = Matrix4x4.TRS(new Vector3(30, 50, 0), Quaternion.Euler(0, 0, 53), new Vector3(2, -2, 1));
            Vector3 marker = k_KnyStart;
            var road = nav.UnderlayMatrix(view).MultiplyPoint3x4(marker);
            Assert.Less(Vector3.Distance(road, view.MultiplyPoint3x4(marker - (Vector3)oldToNew)), 0.01f);
            Assert.AreEqual(both.vertexCount, nav.StaticMap(true).vertexCount);
            Assert.IsTrue(nav.SwitchRegion(To, m_RootB.transform, oldToNew, alreadyDrawn: true));
            Assert.AreSame(both, nav.StaticMap(false));
            Assert.AreEqual(view, nav.UnderlayMatrix(view));
            nav.SetNeighbourMaps(null);
            Assert.AreEqual(vtx, nav.StaticMap(false).vertexCount);
        }

        [Test]
        public void SwitchToARegionWithoutGraphChangesNothing()
        {
            m_Host = new GameObject("nav");
            m_Truck = new GameObject("truck");
            var nav = NavigationService.Install(m_Host, m_Truck.transform, null, null, From);
            Assert.IsFalse(nav.SwitchRegion("no-such-tile", null, Vector2.zero));
            Assert.AreEqual(From, nav.regionId);
        }

        [Test]
        public void FollowerHysteresisNeedsTheTruckInsideTheNextTile()
        {
            var t = new TileData { xmin = 0, ymin = 0, xmax = 2048, ymax = 2048 };
            Assert.AreEqual(5.0, NavStreamFollower.InsideM(t, 5, 1000), 1e-9);
            Assert.AreEqual(-3.0, NavStreamFollower.InsideM(t, 2051, 1000), 1e-9);
            Assert.AreEqual(10.0, NavStreamFollower.InsideM(t, 1000, 2038), 1e-9);
        }
    }
}
