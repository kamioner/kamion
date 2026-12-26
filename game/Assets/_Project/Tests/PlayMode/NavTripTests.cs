using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0302: GPS route over several streamed tiles. Before it the route was planned in one tile's graph and the
    /// destination was dropped at the first seam (ADR 0300 "open"). Checks on the shipped data (nav_trips.json, the tile
    /// graph, the per-tile routing graphs): a 3-tile trip kleeberga -> knyszynska -> dk65-01 is one continuous route through
    /// the corridor seams; a tile switch keeps the goal and the remaining distance; an origin rebase moves nothing; a
    /// re-route re-plans only the truck's leg; the tracking loop on the long route allocates nothing; the whole Tykocin trip.
    /// </summary>
    public class NavTripTests
    {
        [Test]
        public void PauseDefersAutomaticSaveRetryUntilResume()
        {
            var host = new GameObject("Deferred save");
            var state = new Game.UI.Skins.MainMenu.PauseState(true, null, null, null, null);
            var menu = Game.UI.Skins.MainMenu.MainMenuScreen.Create(
                new Game.UI.Skins.MainMenu.MainMenuModel(pause: state));
            try
            {
                var follower = host.AddComponent<NavStreamFollower>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var status = typeof(NavStreamFollower).GetField("m_Save", flags).GetValue(follower);
                int writes = 0;
                System.Action retry = () => writes++;
                status.GetType().GetMethod("Fail").Invoke(status,
                    new object[] { "Kurs", new System.IO.IOException(), retry, true, null });
                status.GetType().GetMethod("Later").Invoke(status, new object[] { Time.unscaledTime - 12f });
                var tick = typeof(NavStreamFollower).GetMethod("LateUpdate", flags);
                tick.Invoke(follower, null);
                Assert.Zero(writes);
                menu.ClosePause();
                tick.Invoke(follower, null);
                Assert.AreEqual(1, writes);
            }
            finally
            {
                menu.ClosePause();
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BothDisplaysYieldTheTurnToTheActiveInstruction()
        {
            var nav = New("Guidance").AddComponent<NavigationService>();
            Assert.IsTrue(nav.ShowTurn);
            nav.GuideVisible = true;
            Assert.IsTrue(nav.LocalInstruction);
            Assert.IsFalse(nav.ShowTurn);
            nav.GuideVisible = false;
            nav.DispatcherLine = "Zwolnij przed łukiem pod wiaduktem.";
            Assert.IsFalse(nav.LocalInstruction);
            Assert.IsFalse(nav.ShowTurn);
            nav.DispatcherLine = null;
            nav.DeliveryDock = Vector2.zero;
            Assert.IsTrue(nav.LocalInstruction);
            Assert.IsFalse(nav.ShowTurn);
            nav.DeliveryDock = null;
            nav.WithoutGps = true;
            Assert.IsFalse(nav.ShowTurn);
            nav.WithoutGps = false;
            Assert.IsTrue(nav.ShowTurn);
        }

        [TestCase("dw669-palety")]
        [TestCase("jezewo-materialy")]
        [TestCase("jezewo-powrot")]
        [TestCase("etap2-tam")]
        [TestCase("etap2-powrot")]
        public void PickupDepartureGps(string id)
        {
            var graph = Graph();
            var job = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text).Find(id);
            var tile = graph.Tiles[graph.IndexOf(job.tiles[0])];
            var position = new Vector2((float)(job.startX - tile.anchorX), (float)(job.startY - tile.anchorY));
            var trip = new NavTrip(job, key => Anchor(graph, key), strict: true);
            trip.SetCurrent(job.tiles[0]);
            trip.Truck.WeightCt = (ushort)Mathf.CeilToInt(job.grossKg / 10f);
            for (int i = 0; i < job.tiles.Length + 2 && !trip.PlanDone; i++)
                trip.StepPlan(position, job.startYawDeg);
            Assert.IsFalse(trip.Failed, trip.FailReason);
            Assert.IsTrue(trip.PlanDone);
            var path = trip.Legs[0].Path;
            var angle = job.startYawDeg * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Assert.Greater(path.Count, 1);
            for (int i = 0; i < path.ManCount; i++)
                Assert.AreNotEqual(Maneuver.UTurn, path.ManType[i], id);
            for (int i = 1; i < path.Count && path.S[i - 1] < 16.5f; i++)
            {
                var delta = path.Points[i] - path.Points[i - 1];
                if (delta.sqrMagnitude < 0.0001f) continue;
                Debug.Log($"PickupDeparture GPS {id} {path.Points[i-1]} -> {path.Points[i]} angle={Vector2.Angle(forward, delta)}");
                Assert.Greater(Vector2.Dot(delta, forward), 0, id);
            }
        }
        [Test]
        public void PickupDepartureCatalog()
        {
            var data = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
            foreach (var (id, yaw) in new[] { ("dw669-palety", 67.2f), ("jezewo-materialy", 208.4f),
                ("jezewo-powrot", 188.6f), ("etap2-tam", 337.7f), ("etap2-powrot", 78.9f) })
            {
                var job = data.Find(id);
                Assert.IsTrue(job.AtPickup(job.tiles[0], job.startX, job.startY), id);
                Assert.AreEqual(yaw, job.startYawDeg, id);
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator PickupDepartureDw678()
        {
            const string path = "Assets/_Generated/World/dw678-06/World_dw678-06_High.unity";
            if (!System.IO.File.Exists(path)) Assert.Ignore("Requires imported DW678-06 High");
            Assert.AreEqual(SimulationMode.FixedUpdate, Physics.simulationMode,
                "Pickup uses VehicleBody.FixedUpdate. A preceding test left physics under manual control.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
            yield return scene;
            var world = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            var lab = world.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<DrivingLabBootstrap>()).Single();
            Assert.AreEqual(1, lab.GetComponents<DeliveryDockAdapter>().Length);
            Assert.AreEqual(1, lab.GetComponents<DockManoeuvre>().Length);
            Assert.AreEqual(1, lab.GetComponents<CourseFinale>().Length);
            Assert.LessOrEqual(lab.GetComponents<FirstCourseCoach>().Length, 1);
            var truck = lab.vehicle;
            lab.enabled = false;
            var start = truck.transform.position;
            Debug.Log($"PickupDeparture start={start:F2} yaw={truck.transform.eulerAngles.y}");
            Assert.Less(Vector2.Distance(new Vector2(start.x, start.z), new Vector2(-102, 277)), 1f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(78.9f, truck.transform.eulerAngles.y)), 1);
            var heading = Quaternion.Euler(0, 78.9f, 0);
            var ignore = new[] { truck.transform, lab.trailer.transform };
            var p = start;
            Assert.IsTrue(SpawnSafety.ClearPickup(ref p, heading, ignore));
            var block = new GameObject("rear obstacle");
            block.AddComponent<BoxCollider>();
            block.transform.position = p - heading * Vector3.forward * 11 + Vector3.up;
            Physics.SyncTransforms();
            bool clear = SpawnSafety.ClearPickup(ref p, heading, ignore);
            block.SetActive(false);
            Object.Destroy(block);
            Assert.IsFalse(clear);
            yield return null;
            truck.Input.Selector = Game.Vehicle.Physics.GearSelector.Drive;
            truck.Input.ParkingBrake = false;
            truck.Input.Brake = 0;
            truck.Input.Throttle = 0.8f;
            truck.Input.Steer = 0;
            float until = Time.time + 30;
            while (Time.time < until && truck.transform.position.x < -52) yield return new WaitForFixedUpdate();
            var end = truck.transform.position;
            Debug.Log($"PickupDeparture end={end:F2}");
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(world);
            Assert.GreaterOrEqual(end.x, -52);
            Assert.Less(Mathf.Abs(Vector3.Dot(end - start, heading * Vector3.right)), 1.5f);
        }
#endif

        [TestCase(0, 1, 0, 12)]
        [TestCase(1, 0, 0, 3)]
        [TestCase(0, -1, 0, 6)]
        [TestCase(0, 1, 90, 9)]
        [TestCase(-1, 0, 180, 3)]
        public void DockBearing(int x, int z, int yaw, int hour)
        {
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Assert.AreEqual(hour, DeliveryDockAdapter.ClockHour(x, z, forward));
        }

        [Test]
        public void UnloadKeyFollowsButtonBeforeTheNextInputSample()
        {
            var adapter = New("Unload").AddComponent<DeliveryDockAdapter>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(DeliveryDockAdapter);
            var present = type.GetMethod("Present", flags);
            var old = PcInputBridge.Confirm;
            try
            {
                PcInputBridge.Confirm = null;
                type.GetMethod("OpenJobs", flags).Invoke(adapter, null);
                present.Invoke(adapter, new object[] { true, null, "Enter" });
                Assert.AreSame(adapter, PcInputBridge.Confirm?.Target);
                Assert.AreEqual("Confirm", PcInputBridge.Confirm.Method.Name);
                Assert.AreEqual(-1, type.GetField("openFrame", flags).GetValue(adapter));
                present.Invoke(adapter, new object[] { false, NavText.ApplyBrake, null });
                Assert.IsNull(PcInputBridge.Confirm);
            }
            finally
            {
                adapter.enabled = false;
                PcInputBridge.Confirm = old;
            }
        }

        [Test]
        public void PassingTheYardReleasesGuidanceButRetryKeepsIt()
        {
            Assert.IsFalse(DeliveryDockAdapter.InDockArea(false, 65));
            Assert.IsTrue(DeliveryDockAdapter.InDockArea(true, 65));
            Assert.IsFalse(DeliveryDockAdapter.InDockArea(true, 260));
        }

        [Test]
        public void DockOnlyAtAcceptedDestination()
        {
            const string job = "etap2-powrot";
            Assert.IsFalse(DeliveryDockAdapter.ReachedDeliveryGoal(job, job, false, true));
            Assert.IsFalse(DeliveryDockAdapter.ReachedDeliveryGoal(job, job, true, false));
            Assert.IsFalse(DeliveryDockAdapter.ReachedDeliveryGoal(job, "etap2-tam", true, true));
            Assert.IsTrue(DeliveryDockAdapter.ReachedDeliveryGoal(job, job, true, true));
        }

        [Test]
        public void ReverseHintRejectsWrongWayTrailerAfterSetup()
        {
            const double yaw = -2.47; // dw669-palety
            Assert.AreEqual(NavText.ReverseTrailer, DeliveryDockAdapter.ReverseCorrection(yaw + System.Math.PI, yaw));
            Assert.AreEqual(NavText.BackToDock, DeliveryDockAdapter.ReverseCorrection(yaw, yaw));
            Assert.AreEqual(NavText.BackToDock, DeliveryDockAdapter.ReverseCorrection(yaw + 2 * System.Math.PI, yaw));
        }

        [Test]
        public void RetryKeepsTheManoeuvreActiveOutsideCloseRangeUntilDockIsCleared()
        {
            var trips = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
            var job = trips.Find("etap2-powrot");
            Assert.Greater(System.Math.Abs(job.reverseY - job.dockY) - 13.6, job.dockLengthM + 13.6);
            var adapter = New("Retry").AddComponent<DeliveryDockAdapter>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(DeliveryDockAdapter);
            foreach (var name in new[] { "ReturnedToStart", "ClearDock" })
            {
                type.GetMethod(name, flags).Invoke(adapter, null);
                foreach (var field in new[] { "approaching", "positioned" })
                    Assert.AreEqual(name == "ReturnedToStart", type.GetField(field, flags).GetValue(adapter));
            }
        }

        [Test]
        public void DockTargets()
        {
            var trips = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
            var job = trips.Find("jezewo-powrot");
            Assert.AreEqual("se-dock-07", job.gateId);
            Assert.AreEqual(778632.24, job.dockX, 0.001);
            Assert.AreEqual(595726.5, job.dockY, 0.001);
            StringAssert.Contains("07", NavText.DockHint(job.gateId, 12, 43, null));
            job = trips.Find("etap2-powrot");
            double x = job.dockX - job.goalX, z = job.dockY - job.goalY;
            int metres = (int)System.Math.Round(System.Math.Sqrt(x*x + z*z));
            Assert.AreEqual(49, metres);
            StringAssert.Contains("49 m", NavText.DockHint(job.gateId, 12, metres, null));
            StringAssert.Contains(NavText.ApplyBrake, NavText.DockHint(job.gateId, 12, 0, NavText.ApplyBrake));
        }

        const string A = "bialystok-kleeberga", B = "bialystok-knyszynska", C = "dk65-01";
        readonly List<GameObject> m_Go = new List<GameObject>();
        string m_PreviousTrip;

        [TestCase("ABCDBE", "012345", "BCDBE-", false)]
        // C -> B crosses back to the adjacent first B. Only D -> B enters the second visit.
        [TestCase("ABCCBBE", "0122115", "BCDDCC-", false)]
        [TestCase("ABCCDBBE", "01223445", "BCDDBEE-", false)]
        [TestCase("ABCXXBE", "012--45", "BCD--E-", false)]
        [TestCase("ABCDBXBE", "01234-45", "BCDBE-E-", false)]
        [TestCase("ABCDBED", "0123453", "BCDBE-B", false)]
        [TestCase("ABCBE", "01215", "BCDC-", true)]
        public void RepeatedTileProgress(string samples, string indices, string nextTiles, bool strict)
        {
            var tiles = new[] { "A", "B", "C", "D", "B", "E" };
            var data = new NavTripData
            {
                id = "repeat", tiles = tiles, goalTile = "E",
                joins = tiles.Zip(tiles.Skip(1), (a, b) => new NavTripJoin { from = a, to = b, side = "E" }).ToArray()
            };
            var trip = new NavTrip(data, _ => (true, 0d, 0d), strict);
            Assert.IsFalse(trip.Failed, trip.FailReason);
            for (int i = 0; i < samples.Length; i++)
            {
                trip.SetCurrent(samples[i].ToString());
                int leg = trip.Current;
                string next = leg >= 0 && leg + 1 < trip.Legs.Length ? trip.Legs[leg + 1].RegionId : "-";
                Assert.AreEqual(indices[i] == '-' ? -1 : indices[i] - '0', leg, $"sample {i}");
                Assert.AreEqual(nextTiles[i].ToString(), next, $"sample {i}");
            }
        }

        [SetUp]
        public void SaveTripPreference()
        {
            m_PreviousTrip = PlayerPrefs.HasKey(NavigationService.TripPref)
                ? PlayerPrefs.GetString(NavigationService.TripPref) : null;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in m_Go) if (go != null) Object.DestroyImmediate(go);
            m_Go.Clear();
            if (m_PreviousTrip == null) PlayerPrefs.DeleteKey(NavigationService.TripPref);
            else PlayerPrefs.SetString(NavigationService.TripPref, m_PreviousTrip);
            PlayerPrefs.Save();
        }

        GameObject New(string n) { var g = new GameObject(n); m_Go.Add(g); return g; }

        static TileGraph Graph() { var g = TileGraph.LoadDefault(); Assert.NotNull(g); return g; }

        static (bool, double, double) Anchor(TileGraph g, string id)
        {
            int i = g.IndexOf(id);
            return i >= 0 ? (true, g.Tiles[i].anchorX, g.Tiles[i].anchorY) : (false, 0.0, 0.0);
        }

        /// <summary>The tykocin trip cut to kleeberga .. dk65-01, goal = the dk65-01 -> dk65-02 seam.</summary>
        static NavTripData ThreeTiles()
        {
            var t = NavTripsData.LoadDefault().Find("tykocin");
            Assert.NotNull(t, "Resources/Nav/nav_trips.json (tools/ui/build_nav_trips.py)");
            int a = System.Array.IndexOf(t.tiles, A);
            Assert.GreaterOrEqual(a, 0);
            Assert.AreEqual(B, t.tiles[a + 1]); Assert.AreEqual(C, t.tiles[a + 2]);
            var exit = t.joins[a + 2];   // dk65-01 -> dk65-02
            return new NavTripData
            {
                id = "test3", label = "Test", tiles = new[] { A, B, C },
                joins = new[] { t.joins[a], t.joins[a + 1] }, goalTile = C, goalX = exit.x, goalY = exit.y,
            };
        }

        static Vector2 Local(TileGraph g, string tile, double x, double y)
        {
            var t = g.Tiles[g.IndexOf(tile)];
            return new Vector2((float)(x - t.anchorX), (float)(y - t.anchorY));
        }

        static float DistToPath(Game.Core.Navigation.RoutePath p, Vector2 q)
        {
            float best = float.MaxValue;
            for (int i = 1; i < p.Count; i++)
            {
                Vector2 a = p.Points[i - 1], ab = p.Points[i] - a;
                float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (q - (a + ab * t)).magnitude);
            }
            return best;
        }

        /// <summary>Truck standing at the kleeberga entry (seam with maczka) heading west, GPS in kleeberga (frame = A root).</summary>
        NavigationService Setup(TileGraph g, out Transform rootA, out Transform rootB, out Transform truck, out Vector2 start)
        {
            var src = NavTripsData.LoadDefault().Find("tykocin");
            var entry = src.joins[System.Array.IndexOf(src.tiles, A) - 1];   // maczka -> kleeberga
            start = Local(g, A, entry.x, entry.y) + NavTrip.SideDir(entry.side) * 10f;
            rootA = New("A").transform;
            rootB = New("B").transform;
            var ta = g.Tiles[g.IndexOf(A)]; var tb = g.Tiles[g.IndexOf(B)];
            rootB.position = new Vector3((float)(tb.anchorX - ta.anchorX), 0f, (float)(tb.anchorY - ta.anchorY));
            truck = New("truck").transform;
            truck.position = new Vector3(start.x, 0f, start.y);
            truck.rotation = Quaternion.Euler(0f, 270f, 0f);   // west
            var nav = NavigationService.Install(New("nav"), truck, null, rootA, A);
            Assert.IsTrue(nav.Ready);
            return nav;
        }

        [Test]
        public void CargoCatalogFiltersBeforeOfferScanAndSelection()
        {
            var asset = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            var copy = JsonUtility.FromJson<NavTripsData>(asset.text);
            Assert.AreEqual(13, copy.trips.Length);
            Assert.AreEqual(5, copy.trips.Count(t => t.surveyAccepted));
            Assert.IsFalse(copy.trips.Where(t => t.stage >= 3).Any(t => t.surveyAccepted));
            var expected = copy.trips.Where(t => t.id != "etap2-tam").Select(t => t.id).ToArray();
            int original = System.Array.FindIndex(copy.trips, t => t.id == "etap2-tam");
            Assert.GreaterOrEqual(original, 0);
            var bad = JsonUtility.FromJson<NavTripData>(JsonUtility.ToJson(copy.trips[original]));
            bad.id = "bad-side";
            bad.joins[1].side = "?";
            int first = copy.trips.Length;
            copy.trips = copy.trips.Concat(new[]
            {
                new NavTripData { id = "ETAP2-TAM" }, new NavTripData { id = "  " }, bad
            }).ToArray();

            LogAssert.Expect(LogType.Warning, $"Nav trips[{original}] id='etap2-tam': duplicate id");
            LogAssert.Expect(LogType.Warning, $"Nav trips[{first}] id='ETAP2-TAM': duplicate id");
            LogAssert.Expect(LogType.Warning, $"Nav trips[{first + 1}] id='  ': empty id");
            LogAssert.Expect(LogType.Warning, $"Nav trips[{first + 2}] id='bad-side': unknown joins[1].side='?'");
            var catalog = JsonUtility.FromJson<NavTripsData>(JsonUtility.ToJson(copy));
            var scanned = new List<string>();
            Assert.IsFalse(NavTrip.PlanOffers(catalog.trips, job =>
            {
                scanned.Add(job.id);
                return null;
            }, Vector2.zero, 0f).Any());
            CollectionAssert.AreEqual(expected, scanned);
            Assert.IsNull(catalog.Find("etap2-tam"));
            Assert.IsNull(catalog.Find("  "));
            Assert.IsNull(catalog.Find("bad-side"));
            Assert.AreSame(catalog.trips.Single(t => t.id == "etap3-tam"), catalog.Find("ETAP3-TAM"));

            var trip = new NavTrip(bad, _ => (true, 0d, 0d));
            Assert.IsTrue(trip.Failed);
            StringAssert.Contains("bad-side", trip.FailReason);
            StringAssert.Contains("joins[1].side", trip.FailReason);
        }

        [Test]
        public void OnlyExplicitWestPointsWest()
        {
            Assert.AreEqual(Vector2.up, NavTrip.SideDir("N"));
            Assert.AreEqual(Vector2.down, NavTrip.SideDir("S"));
            Assert.AreEqual(Vector2.right, NavTrip.SideDir("E"));
            Assert.AreEqual(Vector2.left, NavTrip.SideDir("W"));
            Assert.AreEqual(Vector2.zero, NavTrip.SideDir("?"));
            Assert.AreEqual(Vector2.zero, NavTrip.SideDir(null));
        }

        [Test]
        public void CargoCatalogRequiresSurveyAndAllBuiltTiles()
        {
            var asset = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            Assert.NotNull(asset);
            var jobs = JsonUtility.FromJson<NavTripsData>(asset.text);
            Assert.AreEqual(14, jobs.requiredTiles.Length);
            Assert.AreEqual(3, System.Array.FindAll(jobs.trips, t => t.stage == 0).Length);
            var job = jobs.Find("dw669-palety");
            string start = job.tiles[0];
            job.surveyAccepted = false;
            Assert.IsFalse(jobs.DeliveryAvailable(job, start, _ => true));
            job.surveyAccepted = true;
            job.pickupX = job.pickupY = job.goalX = job.goalY = job.pickupRadiusM = 1;
            job.joins = new NavTripJoin[job.tiles.Length - 1];
            Assert.IsFalse(jobs.DeliveryAvailable(job, start, id => id != "s8-12"));
            Assert.IsTrue(jobs.DeliveryAvailable(job, start, _ => true));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void CargoOffersRequireTheirOwnCompleteStage(int stage)
        {
            var asset = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            var catalog = JsonUtility.FromJson<NavTripsData>(asset.text);
            var required = System.Array.Find(catalog.stages, s => s.id == stage).requiredTiles;
            var offers = System.Array.FindAll(catalog.trips, t => t.stage == stage);
            Assert.That(offers.Length, Is.InRange(2, 4));
            foreach (var job in offers)
            {
                string start = job.tiles[0];
                Assert.AreEqual(stage == 2, job.surveyAccepted, job.id);
                job.surveyAccepted = false;
                Assert.IsFalse(catalog.DeliveryAvailable(job, start, _ => true));
                Assert.AreEqual(job.tiles.Length - 1, job.joins.Length);
                for (int i = 0; i < job.joins.Length; i++)
                {
                    Assert.AreEqual(job.tiles[i], job.joins[i].from);
                    Assert.AreEqual(job.tiles[i + 1], job.joins[i].to);
                }
                job.surveyAccepted = true;
                job.pickupX = job.pickupY = job.goalX = job.goalY = job.pickupRadiusM = 1;
                var built = new System.Collections.Generic.HashSet<string>(required);
                built.UnionWith(job.tiles);
                Assert.IsTrue(catalog.DeliveryAvailable(job, start, built.Contains));
                foreach (string missing in required)
                    Assert.IsFalse(catalog.DeliveryAvailable(job, start, id => id != missing));
            }
        }
        [Test]
        public void CargoTripReplanRefusesNewOverweightOnTheBridge()
        {
            var g = Graph();
            var origin = g.Tiles[g.IndexOf("tykocin")];
            var road = Game.Core.Navigation.RouteGraph.Load("tykocin");
            int bridge = System.Array.IndexOf(road.EdgeMaxHeightCm, (ushort)370);
            Assert.GreaterOrEqual(bridge, 0);
            var a = road.NodePos[road.EdgeFrom[bridge]];
            var b = road.NodePos[road.EdgeTo[bridge]];
            var start = Vector2.Lerp(a, b, 0.25f);
            var end = Vector2.Lerp(a, b, 0.75f);
            var data = new NavTripData { tiles = new[] { "tykocin" },
                goalX = origin.anchorX + end.x, goalY = origin.anchorY + end.y };
            var trip = new NavTrip(data, id => Anchor(g, id), strict: true);
            trip.SetCurrent("tykocin");
            trip.Truck.HeightCm = 370;
            trip.Truck.WeightCt = 1200;
            Assert.IsTrue(trip.StepPlan(start, float.NaN));
            Assert.IsFalse(trip.Failed);
            trip.Truck.WeightCt++;
            Assert.IsFalse(trip.PlanLeg(0, start, float.NaN));
            Assert.IsFalse(trip.Legs[0].Relaxed);
        }

        [TestCase("dw669-palety")]
        [TestCase("jezewo-materialy")]
        [TestCase("jezewo-powrot")]
        [TestCase("etap2-tam")]
        [TestCase("etap2-powrot")]
        public void SurveyedOfferPlansFromEmptyTrailerAtLoadedWeight(string id)
        {
            var graph = Graph();
            var data = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
            var job = data.Find(id);
            var eligible = new List<NavTripData>();
            // Graph availability only. Packaged scenes are checked separately in the player.
            data.QualifyOffers(tile => graph.IndexOf(tile) >= 0, true, job.tiles[0],
                job.pickupX, job.pickupY, "Empty", eligible);
            CollectionAssert.Contains(eligible, job);
            var start = graph.Tiles[graph.IndexOf(job.tiles[0])];
            var position = new Vector2((float)(job.pickupX - start.anchorX), (float)(job.pickupY - start.anchorY));
            var trip = new NavTrip(job, tile => Anchor(graph, tile), strict: true);
            trip.SetCurrent(job.tiles[0]);
            trip.Truck.WeightCt = (ushort)Mathf.CeilToInt(job.grossKg / 10f);
            for (int i = 0; i < job.tiles.Length + 2 && !trip.PlanDone; i++)
                trip.StepPlan(position, float.NaN);
            Assert.IsFalse(trip.Failed, trip.FailReason);
            Assert.IsTrue(trip.PlanDone);
        }

        // WORKING_VALUE job and price. Force an I/O failure after publishing the first ledger.
        [Test]
        public void RetryAfterBackupPublicationFailure()
        {
            const string region = "tykocin";
            var graph = Graph();
            int current = graph.IndexOf(region);
            var tile = graph.Tiles[current];
            var root = New("Start region").AddComponent<WorldRegionRoot>();
            root.regionId = region;
            root.anchorX = tile.anchorX;
            root.anchorY = tile.anchorY;
            var streamer = New("Streamer").AddComponent<WorldStreamer>();
            streamer.source = new BuildTileSource(path => path.Contains(A));
            streamer.Init(graph, current, root);
            var truck = New("Tractor").AddComponent<VehicleBody>();
            var data = VehicleDataAsset.LoadDefault();
            truck.Initialize(data);
            var trailer = New("Trailer").AddComponent<TrailerBody>();
            trailer.Initialize(data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            var dir = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N")));
            try
            {
                var store = new CompanyProfile.Store(dir.FullName, EconomySettings.Load(
                    System.IO.Path.Combine(dir.FullName, "economy.json")));
                var type = typeof(NavStreamFollower).Assembly.GetType("Game.Gameplay.DeliveryResumeAdapter", true);
                var adapter = System.Activator.CreateInstance(type, store, truck);
                var offers = (OfferAcceptance)type.GetProperty("Offers").GetValue(adapter);
                var profile = store.Active;
                bool Confirm() => (bool)type.GetMethod("Confirm").Invoke(adapter,
                    new object[] { streamer, "job", "Cargo24t", 123, region, null });
                offers.Begin(trailer.GetEntityId().ToString());
                var blocked = System.IO.Directory.CreateDirectory(
                    System.IO.Path.Combine(profile.DirectoryPath, "deliveries.bin.bak"));
                var error = Assert.Throws<TargetInvocationException>(() => Confirm());
                Assert.IsTrue(error.InnerException is System.IO.IOException ||
                    error.InnerException is System.UnauthorizedAccessException);
                Assert.IsNull(offers.Active);
                var first = profile.ReadDeliveries().Deliveries.Single();
                Assert.IsFalse(first.IsAbandoned);
                blocked.Delete();

                Assert.IsTrue(Confirm());
                var entries = profile.ReadDeliveries().Deliveries;
                Assert.AreEqual(2, entries.Count);
                Assert.AreEqual(first.Id, entries[0].Id);
                Assert.IsTrue(entries[0].IsAbandoned);
                Assert.AreEqual(Game.Core.SaveVersionGate.Result.Allowed,
                    profile.Recovery.Inspect(profile.Id, out _, out var flow, out _));
                Assert.AreEqual(entries[1].Id, flow.DeliveryId);
                Assert.AreEqual(offers.Active.DeliveryId, flow.DeliveryId);
                Assert.AreEqual(0m, profile.Balance);
            }
            finally { dir.Delete(true); }
        }

        [UnityTest]
        public IEnumerator CargoMapUsesTheStartTileAndRechecksPickupOnSelection(
            [Values(DeliveryFlow.Stage.AwaitingCoupling, DeliveryFlow.Stage.Driving, DeliveryFlow.Stage.AtDock)]
            DeliveryFlow.Stage stage)
        {
            const string region = "tykocin", offerId = "test-cargo-at-spawn";
            var graph = Graph();
            int current = graph.IndexOf(region);
            var tile = graph.Tiles[current];
            var root = New("Start region").AddComponent<WorldRegionRoot>();
            root.regionId = region;
            root.anchorX = tile.anchorX;
            root.anchorY = tile.anchorY;
            var streamer = New("Streamer").AddComponent<WorldStreamer>();
            // The start scene is open without its tile. Supply the GPS corridors
            // exercised below, including the route remembered across a delivery.
            streamer.source = new BuildTileSource(path => path != RegionScenes.TileScenePathFor(region, streamer.contentTier));
            streamer.Init(graph, current, root);

            var truck = New("Tractor").AddComponent<VehicleBody>();
            var vehicleData = VehicleDataAsset.LoadDefault();
            truck.Initialize(vehicleData);
            var trailer = New("Trailer").AddComponent<TrailerBody>();
            trailer.Initialize(vehicleData, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            truck.enabled = trailer.enabled = false;
            truck.Body.isKinematic = trailer.Body.isKinematic = true;
            Assert.IsTrue(truck.Coupled);

            var host = New("Navigation");
            var nav = NavigationService.Install(host, truck.transform, null, root.transform, region);
            Assert.IsTrue(nav.Ready);
            nav.enabled = false;
            var road = nav.Graph;
            // The bridge in the overweight test cannot carry this loaded offer.
            int edge = Enumerable.Range(0, road.EdgeFrom.Length)
                .First(i => road.EdgeMaxWeightC[i] == 0 && road.EdgeMaxHeightCm[i] == 0 &&
                    road.EdgeFlags[i] == 0 && road.EdgeLength[i] > 100 && road.EdgeStart[i + 1] - road.EdgeStart[i] == 2);
            var from = road.NodePos[road.EdgeFrom[edge]];
            var to = road.NodePos[road.EdgeTo[edge]];
            // The live offer scan checks the heading delta even while the map is paused.
            float heading = Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;
            var pickup = Vector2.Lerp(from, to, 0.25f);
            var goal = Vector2.Lerp(from, to, 0.75f);
            nav.Truck.HeightCm = 370;
            nav.Truck.WeightCt = 1200;
            nav.SetPoseForTest(pickup, heading, 0f);

            PlayerPrefs.SetString(NavigationService.TripPref, "-");
            var follower = NavStreamFollower.Install(host, nav, null, truck.transform);
            using var company = new DispatchTestCompany(follower);
            follower.Step(streamer);
            var job = new NavTripData
            {
                id = offerId, label = "Przewóz testowy", agreedGrosz = 10000, surveyAccepted = true, cargoPreset = CargoPreset.Cargo24t.ToString(),
                companyId = "test-company", gateId = "1", grossKg = 38500, maxGrossKg = 40000,
                dockX = tile.anchorX + goal.x, dockY = tile.anchorY + goal.y,
                dockWidthM = 4.0, dockLengthM = 17.0, dockYawMeasured = true,
                tiles = new[] { region }, goalTile = region, pickupRadiusM = 5,
                pickupX = tile.anchorX + pickup.x, pickupY = tile.anchorY + pickup.y,
                goalX = tile.anchorX + goal.x, goalY = tile.anchorY + goal.y,
            };
            // Replace the catalog for this session after installing the normal map callbacks.
            typeof(NavStreamFollower).GetField("m_Jobs", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(follower, new NavTripsData { requiredTiles = new[] { region }, trips = new[] { job } });

            var full = FullMapView.Create(nav);
            m_Go.Add(full.gameObject);
            full.Open();
            for (int i = 0; i < 10 && nav.TripChoicesPlanning; i++) yield return null;
            Assert.IsFalse(nav.TripChoicesPlanning);
            int offers = nav.TripIds.Count(id => id == offerId);
            bool globalTile = Application.CanStreamedLevelBeLoaded(RegionScenes.TileSceneNameFor(region, streamer.contentTier));
            Debug.Log($"[B-154] pickup={pickup} goal={goal} radius={job.pickupRadiusM} m " +
                $"start={streamer.Policy.StateOf(current)} globalTile={globalTile} syntheticOffers={offers} status={nav.CargoOfferStatus}");
            Assert.AreEqual(1, offers, "the current start scene provides the pickup tile");

            // D105 sends the selected offer through RequestTrip. The GPS button cycles ordinary routes only.
            var tripButton = full.GetComponentsInChildren<Button>().Single(button => button.name == "Trip");
            var ordinaryId = nav.TripIds[nav.TripIds.Length - 2];
            nav.RequestTrip(ordinaryId);
            Assert.AreEqual(ordinaryId, nav.Trip.Id);
            Assert.AreEqual(ordinaryId, PlayerPrefs.GetString(NavigationService.TripPref));

            truck.ConnectTrailer(trailer, false);
            Assert.IsFalse(truck.Coupled);
            nav.RequestTrip(offerId);
            Assert.AreEqual(ordinaryId, nav.Trip.Id, "stale offer is rejected after uncoupling");
            truck.ConnectTrailer(trailer, true);
            nav.SetPoseForTest(pickup + Vector2.right * 6f, heading, 0f);
            nav.RequestTrip(offerId);
            Assert.AreEqual(ordinaryId, nav.Trip.Id, "stale offer is rejected outside the pickup radius");

            nav.SetPoseForTest(pickup, heading, 0f);
            nav.RequestTrip(offerId);
            Assert.AreEqual(offerId, nav.Trip.Id);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Path.HasRoute);
            Assert.AreEqual(ordinaryId, PlayerPrefs.GetString(NavigationService.TripPref));
            Debug.Log($"[B-154] map accepted={offerId} ordinarySaved={ordinaryId} legalRoute={nav.Path.HasRoute}; uncoupled and outside pickup rejected");
            string OfferText() => full.GetComponentsInChildren<Text>().Single(t => t.name == "OfferStatus").text;
            Assert.AreEqual(NavText.CargoReady, OfferText());
            var ordinary = NavTripsData.LoadDefault().trips.Select(t => t.id).ToArray();
            full.Close();

            // WORKING_VALUE: simulate a temporary start far from every road, then return to pickup.
            var interrupted = nav.Trip;
            interrupted.ReplanRemaining(nav.CurrentTruckLimits());
            interrupted.StepPlan(new Vector2(100000f, 100000f), heading);
            Assert.IsTrue(interrupted.Failed);
            Assert.AreEqual(PlanStatus.StartOffRoad, interrupted.Legs[interrupted.Current].Status);
            nav.EndTrip(false);
            nav.SetPoseForTest(pickup, heading, 0f);
            nav.RestoreCargoRoute();
            Assert.AreSame(interrupted, nav.Trip);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Path.HasRoute);

            var flow = follower.Offers.Active;
            if (stage != DeliveryFlow.Stage.AwaitingCoupling)
                Assert.IsTrue(flow.TryApply(flow.DeliveryId, 1, DeliveryFlow.Event.Coupled));
            if (stage == DeliveryFlow.Stage.AtDock)
                Assert.IsTrue(flow.TryApply(flow.DeliveryId, 2, DeliveryFlow.Event.DockReached));
            Assert.IsTrue(follower.SaveNow());
            var profile = follower.Companies.Active;
            DeliveryFlow.Stage ReadStage()
            {
                Assert.AreEqual(Game.Core.SaveVersionGate.Result.Allowed,
                    profile.Recovery.Inspect(profile.Id, out _, out var restored, out _));
                Assert.AreEqual(flow.DeliveryId, restored.DeliveryId);
                return restored.Current;
            }
            Assert.AreEqual(stage, ReadStage());

            // A busy writer must block menu exit without poisoning the next attempt.
            var saveLock = System.IO.Path.Combine(profile.DirectoryPath, DeliveryRecovery.FileName + ".lock");
            using (System.IO.File.Open(saveLock, System.IO.FileMode.OpenOrCreate, System.IO.FileAccess.Write, System.IO.FileShare.None))
                Assert.IsFalse(follower.SaveNow());
            Assert.AreEqual(stage, ReadStage());
            Assert.IsTrue(follower.SaveNow());

            // SaveNow can run between the physics crossing and the next GPS update.
            job.agreedGrosz = 20000; // WORKING_VALUE repriced catalog
            var position = truck.transform.position;
            var other = graph.Tiles[graph.IndexOf(A)];
            truck.transform.position = new Vector3((float)(other.anchorX - streamer.AnchorX), 0,
                (float)(other.anchorY - streamer.AnchorY));
            Assert.IsTrue(follower.SaveNow());
            truck.transform.position = position;
            Assert.AreEqual(Game.Core.SaveVersionGate.Result.Allowed,
                profile.Recovery.Inspect(profile.Id, out var detour, out _, out var terms));
            Assert.AreEqual(A, detour.regionId);
            Assert.IsTrue(terms.offRoute);
            Assert.AreEqual(0, terms.leg);
            Assert.AreEqual(10000, terms.grosz);
            Assert.IsTrue(follower.SaveNow());

            var replacement = New("Loaded trailer").AddComponent<TrailerBody>();
            replacement.Initialize(vehicleData, CargoPreset.Cargo24t, truck.Model.MassProps.Mass);
            replacement.enabled = false;
            replacement.Body.isKinematic = true;
            // Standard coupled trailers can reload at pickup (P0-1); an uncoupled tractor is rejected.
            truck.ConnectTrailer(replacement, false);
            Assert.IsFalse(truck.Coupled);
            full.Open();
            CollectionAssert.AreEqual(ordinary, nav.TripIds);
            Assert.AreEqual(NavText.CargoWrongRig, OfferText());
            // Removing an offer does not cancel the active trip. Clear it before cycling.
            Assert.AreEqual(offerId, nav.Trip.Id);
            var balance = profile.Ledger.Read().Balance;
            // A reader may prohibit deletion of the marker after the journal has committed.
            var marker = System.IO.Path.Combine(profile.DirectoryPath, "dispatch.active");
            using (var reader = System.IO.File.OpenRead(marker))
                nav.AbandonCargo();
            Assert.AreEqual(DeliveryFlow.Stage.Abandoned, ReadStage());
            Assert.AreEqual(DeliveryFlow.Stage.Abandoned, flow.Current);
            Assert.IsNull(follower.Offers.TrailerId);
            Assert.IsNull(nav.ActiveCargoId);
            Assert.AreEqual(balance, profile.Ledger.Read().Balance);
            Assert.AreEqual(DeliveryFlow.Stage.Abandoned, follower.Offers.Active.Current);
            Assert.IsNull(nav.Trip);
            yield return null;
            Assert.IsTrue(tripButton.IsInteractable());
            tripButton.onClick.Invoke();
            Assert.AreEqual(ordinary[0], nav.Trip.Id);
            full.Close();

            truck.ConnectTrailer(trailer, true);
            nav.SetPoseForTest(pickup + Vector2.right * 6f, heading, 0f);
            full.Open();
            CollectionAssert.AreEqual(ordinary, nav.TripIds);
            Assert.AreEqual(NavText.CargoOutside, OfferText());
            full.Close();

            nav.SetPoseForTest(pickup, heading, 0f);
            full.Open();
            for (int i = 0; i < 10 && nav.TripChoicesPlanning; i++) yield return null;
            Assert.IsFalse(nav.TripChoicesPlanning);
            yield return null;
            CollectionAssert.AreEqual(ordinary.Concat(new[] { offerId }), nav.TripIds);
            Assert.AreEqual(NavText.CargoReady, OfferText());

            // A closed flow still occupies Offers.Active. Retry the same offer after a short lock.
            var dispatchLock = System.IO.Path.Combine(profile.DirectoryPath, "dispatch.lock");
            using (var held = System.IO.File.Open(dispatchLock, System.IO.FileMode.OpenOrCreate,
                       System.IO.FileAccess.Write, System.IO.FileShare.None))
                nav.RequestTrip(offerId);
            Assert.AreSame(flow, follower.Offers.Active);
            Assert.AreEqual(DeliveryFlow.Stage.Abandoned, flow.Current);
            nav.RequestTrip(offerId);
            Assert.AreNotEqual(flow.DeliveryId, follower.Offers.Active.DeliveryId);
            Assert.AreEqual(offerId, nav.Trip.Id);
            full.Close();
        }

        static RouteGraph Road(Vector2 start, Vector2 junction, Vector2 end, byte first = 0, byte second = 0)
        {
            var g = new RouteGraph
            {
                NodePos = new[] { start, junction, end },
                NodeFlags = new[] { RouteGraph.FlagNodeBoundary, (byte)0, RouteGraph.FlagNodeBoundary },
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 },
                EdgeLength = new[] { Vector2.Distance(start, junction), Vector2.Distance(junction, end) },
                EdgeClass = new byte[2], EdgeFlags = new[] { first, second }, EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 50, 50 }, EdgeMaxSpeedOsm = new bool[2],
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { start, junction, junction, end },
            };
            g.BuildAdjacency();
            return g;
        }

        static RouteGraph Eastbound(float y = 0, byte first = 0, byte second = 0) =>
            Road(new Vector2(0, y), new Vector2(50, y), new Vector2(100, y),
                (byte)(RouteGraph.FlagOneway | first), (byte)(RouteGraph.FlagOneway | second));

        [Test]
        public void RejectedMapTapPreservesCargoGuidance()
        {
            var nav = Setup(Graph(), out _, out _, out _, out _);
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            var cargo = SyntheticCargo(first, Eastbound());
            nav.StartTrip(cargo, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Path.HasRoute);
            Assert.IsFalse(nav.SetPin(new Vector2(75, 200)));
            Assert.AreEqual(PlanStatus.GoalOffRoad, nav.LastStatus);
            Assert.AreSame(cargo, nav.Trip);
            Assert.IsTrue(nav.HasPin && nav.Path.HasRoute);
            Assert.IsTrue(nav.SetPin(new Vector2(75, 0)));
            Assert.IsNull(nav.Trip);
        }

        static NavTrip SyntheticCargo(RouteGraph first, RouteGraph second)
        {
            var offer = new NavTripData
            {
                id = "cargo", tiles = new[] { A, B }, goalTile = B, goalX = 175,
                joins = new[] { new NavTripJoin { from = A, to = B, side = "E", x = 100 } },
            };
            var trip = new NavTrip(offer, id => (true, id == A ? 0d : 100d, 0d), strict: true);
            trip.Legs[0].Graph = first;
            trip.Legs[1].Graph = second;
            trip.SetCurrent(A);
            return trip;
        }

        [Test]
        public void MissingSecondGraphDoesNotTurnTheSeamIntoTheDestination()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("MissingGraph").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            const string missing = "gps-test-no-such-graph";
            var data = new NavTripData {
                id = "missing", tiles = new[] { A, missing }, goalTile = missing, goalX = 175,
                joins = new[] { new NavTripJoin { from = A, to = missing, side = "E", x = 100 } }
            };
            var trip = new NavTrip(data, id => (true, id == A ? 0d : 100d, 0d));
            trip.Legs[0].Graph = first;
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest(1);
            Assert.IsTrue(nav.TripPlanning);
            nav.StepTripForTest();
            Assert.IsTrue(trip.Failed, trip.FailReason);
            Assert.IsNull(trip.Legs[1].Graph);
            Assert.AreEqual(PlanStatus.NoPath, nav.LastStatus);
            nav.SetPoseForTest(new Vector2(97, 0), 90, 0);
            nav.SendMessage("Update");
            Assert.IsFalse(nav.Guidance.Arrived, $"pin={nav.Pin}, truck={nav.Position}, remaining={nav.Guidance.RemainingM}");
            Assert.IsFalse(nav.Guidance.HasRoute);
            Assert.IsFalse(nav.Path.HasRoute);
        }

        [Test]
        public void TimedHgvOnSecondLegAppearsOnceAlongsideHardLimitAndClearsWithPinOrCancellation()
        {
            var nav = Setup(Graph(), out _, out _, out _, out _);
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            void Plan()
            {
                var second = Eastbound(first: RouteGraph.FlagHgvTimed, second: RouteGraph.FlagHgvTimed);
                nav.StartTrip(SyntheticCargo(first, second), 0, 0, remember: false);
                nav.StepTripForTest();
                Assert.IsTrue(nav.Path.HasRoute);
                Assert.IsFalse(nav.TripPlanning);
            }
            Plan();
            // Inject a separate panel warning without relaxing the cargo planner.
            nav.Path.Restr[0] = new RouteRestriction { Exceeded = LimitKind.Height, MaxHeightCm = 350 };
            nav.Path.RestrCount = 1;
            var full = FullMapView.Create(nav);
            m_Go.Add(full.gameObject);
            full.Open();
            int Notices() => full.GetComponentsInChildren<Text>().Count(t => t.text == NavText.TimedHgv);
            Assert.AreEqual(1, Notices());
            StringAssert.Contains(NavText.LimitHeight, full.GetComponentsInChildren<Text>().Single(t => t.name == "Sub").text);
            Assert.IsTrue(nav.SetPin(new Vector2(75, 0)));
            full.SendMessage("LateUpdate");
            Assert.AreEqual(0, Notices());
            Plan();
            full.SendMessage("LateUpdate");
            Assert.AreEqual(1, Notices());
            full.ClearRoute();
            full.SendMessage("LateUpdate");
            Assert.AreEqual(0, Notices());
            full.Close();
        }

        [Test]
        public void RestoreAfterOffRoadReplansTheInterruptedLeg()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("Restore").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            var trip = SyntheticCargo(first, Eastbound());
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Guidance.HasRoute, trip.FailReason);
            var off = new Vector2(40, 90);
            nav.SetPoseForTest(off, 90, 0);
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            nav.SendMessage("Update"); // enqueue the reroute
            nav.SendMessage("Update"); // complete the small search
            Assert.AreEqual(1, nav.RerouteCount);
            Assert.IsNull(nav.Trip);
            Assert.AreEqual(PlanStatus.StartOffRoad, trip.Legs[0].Status);

            nav.SetPoseForTest(new Vector2(40, 0), 90, 0);
            // Same instance and tile as NavStreamFollower.RestoreCargoRoute.
            trip.SetCurrent(nav.regionId);
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.AreSame(trip, nav.Trip);
            Assert.IsTrue(nav.Guidance.HasRoute, $"planned={trip.PlannedCount}, done={trip.PlanDone}, points={nav.Path.Count}");
            Assert.AreEqual(new Vector2(40, 0), nav.Path.Points[0]);
            Assert.AreEqual(135f, nav.Path.Length, 0.01f);

            // A premature retry while still off road must not poison later attempts.
            nav.SetPoseForTest(off, 90, 0);
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            nav.SendMessage("Update");
            nav.SendMessage("Update");
            Assert.IsNull(nav.Trip);
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsNull(nav.Trip);
            nav.SetPoseForTest(new Vector2(40, 0), 90, 0);
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Guidance.HasRoute, trip.FailReason);
        }

        [Test]
        public void LocalMapIgnoresTimedEdgeBeyondDestinationAndRefreshesWithPin()
        {
            var nav = Setup(Graph(), out _, out _, out _, out _);
            var graph = Road(Vector2.zero, new Vector2(50, 0), new Vector2(100, 0), second: RouteGraph.FlagHgvTimed);
            nav.SetGraphForTest(graph);
            nav.SetPoseForTest(new Vector2(5, 0), 90, 0);
            var planner = new RoutePlanner(graph);
            void Plan(float x)
            {
                Assert.IsTrue(nav.SetPin(new Vector2(x, 0)));
                Assert.AreEqual(PlanStatus.Ok, planner.Plan(nav.Position, 90, nav.PinOnRoad, nav.Path));
            }
            Plan(40);
            var full = FullMapView.Create(nav);
            m_Go.Add(full.gameObject);
            full.Open();
            var warning = full.GetComponentsInChildren<Text>().Single(t => t.name == "TimedHgv");
            Assert.IsEmpty(warning.text);
            Plan(80);
            full.SendMessage("LateUpdate");
            Assert.AreEqual(NavText.TimedHgv, warning.text);
            Assert.IsTrue(nav.SetPin(new Vector2(40, 0)));
            full.SendMessage("LateUpdate");
            Assert.IsEmpty(warning.text);
            full.Close();
        }

        [Test]
        public void NewLocalPinRemovesGuidanceToThePreviousDestination()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("Pin").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Road(Vector2.zero, new Vector2(50, 0), new Vector2(100, 0));
            first.NodeFlags = new byte[3];
            first.BuildAdjacency();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            Assert.IsTrue(nav.SetPin(new Vector2(90, 0)));
            var planner = new RoutePlanner(first);
            Assert.AreEqual(PlanStatus.Ok, planner.Plan(nav.Position, 90, nav.PinOnRoad, nav.Path));
            nav.SendMessage("Update");
            Assert.IsTrue(nav.Guidance.HasRoute);
            Assert.IsTrue(nav.SetPin(new Vector2(55, 0)));
            Assert.IsTrue(nav.HasPin);
            Assert.AreEqual(new Vector2(55, 0), nav.PinOnRoad);
            Assert.IsFalse(nav.Path.HasRoute, $"pin={nav.PinOnRoad}, path={nav.Path.Destination}");
            Assert.IsFalse(nav.Guidance.HasRoute);
            nav.SendMessage("Update");
            Assert.IsFalse(nav.Guidance.HasRoute);
        }

        [TestCase(RouteGraph.FlagNoTruck, PlanStatus.NoPath)]
        [TestCase(RouteGraph.FlagHgvDestination, PlanStatus.Ok)]
        public void CargoEndObeysAbsoluteAccessAndAllowsDeliveryOnlyAccess(byte restriction, PlanStatus expected)
        {
            var graph = Eastbound(second: restriction);
            var planner = new RoutePlanner(graph) { StrictCargo = true, AllowTileExit = true };
            Assert.AreEqual(expected, planner.Plan(new Vector2(25, 0), 90, new Vector2(75, 0), RoutePath.For(graph)));
            Assert.AreEqual(expected, planner.Plan(new Vector2(60, 0), 90, new Vector2(75, 0), RoutePath.For(graph)),
                "access also applies when the truck starts on the delivery edge");
        }

        [Test]
        public void FailedLocalRerouteDoesNotAdvertiseANewRoute()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("FailedReroute").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Road(Vector2.zero, new Vector2(50, 0), new Vector2(100, 0));
            first.NodeFlags = new byte[3];
            first.BuildAdjacency();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            Assert.IsTrue(nav.SetPin(new Vector2(90, 0)));
            var planner = new RoutePlanner(first);
            Assert.AreEqual(PlanStatus.Ok, planner.Plan(nav.Position, 90, nav.PinOnRoad, nav.Path));
            nav.SendMessage("Update");
            int version = nav.Path.Version;
            float lastSuccess = nav.LastRerouteTime;
            var off = new Vector2(35, 90);
            nav.SetPoseForTest(off, 90, 0);
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            nav.SendMessage("Update"); // enqueue the reroute
            nav.SendMessage("Update"); // complete the small search
            Assert.AreEqual(1, nav.RerouteCount);
            Assert.AreEqual(PlanStatus.StartOffRoad, nav.LastStatus);
            Assert.AreEqual(version, nav.Path.Version);
            // Next retry would put the "New route" banner on screen despite an unchanged path.
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            Assert.IsFalse(nav.Guidance.OnRoute);
            Assert.AreEqual(lastSuccess, nav.LastRerouteTime);
            nav.SendMessage("Update");
            nav.SendMessage("Update");
            Assert.AreEqual(2, nav.RerouteCount);
            Assert.IsFalse(nav.Guidance.OnRoute);
            nav.SetPoseForTest(new Vector2(40, 0), 90, 0);
            nav.SendMessage("Update");
            Assert.IsTrue(nav.Guidance.OnRoute);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CargoCannotUseDeliveryOnlyRoadOnEitherSideOfTheSeam(bool outgoing)
        {
            var trip = SyntheticCargo(Eastbound(second: outgoing ? RouteGraph.FlagHgvDestination : (byte)0),
                Eastbound(first: outgoing ? (byte)0 : RouteGraph.FlagHgvDestination));
            Assert.AreEqual(outgoing, trip.StepPlan(new Vector2(25, 0), 90));
            if (!outgoing) Assert.IsTrue(trip.StepPlan(new Vector2(25, 0), 90));
            Assert.IsTrue(trip.Failed);
        }

        [Test]
        public void OffRoadCargoRerouteReportsTheStartInsteadOfALegalRestriction()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("OffRoad").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            var trip = SyntheticCargo(first, Eastbound());
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Guidance.HasRoute, trip.FailReason);
            var off = new Vector2(35, 90);
            nav.SetPoseForTest(off, 90, 0);
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            nav.SendMessage("Update"); // enqueue the reroute
            nav.SendMessage("Update"); // complete the small search
            Assert.AreEqual(1, nav.RerouteCount);
            Assert.AreEqual(PlanStatus.StartOffRoad, trip.Legs[0].Status);
            Assert.IsNull(nav.Trip);
            Assert.AreEqual(NavText.StartOffRoad, nav.TripNotice);
            Assert.AreEqual(PlanStatus.StartOffRoad, nav.LastStatus);
        }

        [TestCase(0f, false, false)]
        [TestCase(1f, false, true)]
        [TestCase(0f, true, true)]
        public void StrictCargoRequiresTheSameDirectedCrossingAcrossBothGraphs(float laneOffset, bool westbound, bool fails)
        {
            var next = westbound
                ? Road(new Vector2(100, 0), new Vector2(50, 0), Vector2.zero, RouteGraph.FlagOneway, RouteGraph.FlagOneway)
                : Eastbound(laneOffset);
            var trip = SyntheticCargo(Eastbound(), next);
            Assert.IsFalse(trip.StepPlan(new Vector2(25, 0), 90));
            Assert.IsTrue(trip.StepPlan(new Vector2(25, 0), 90));
            Assert.AreEqual(fails, trip.Failed, trip.FailReason);
            if (fails) return;
            var exit = trip.Legs[0].Path;
            var entry = trip.Legs[1].Path;
            Assert.AreEqual(exit.Points[exit.Count - 1], entry.Points[0] + new Vector2(100, 0));
            Assert.AreEqual(2, trip.Compose(0, 0));
            Assert.AreEqual(150f, trip.Combined.Length, 0.01f);
        }

        [Test]
        public void RerouteUsesTheSameShortExitAsInitialPlanning()
        {
            // WORKING_VALUE: synthetic tile coordinates in metres and heading in degrees.
            var nav = New("ShortExit").AddComponent<NavigationService>();
            nav.regionId = A;
            var first = Road(Vector2.zero, new Vector2(99, 0), new Vector2(100, 0),
                RouteGraph.FlagOneway, RouteGraph.FlagOneway);
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            var trip = SyntheticCargo(first, Eastbound());
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Guidance.HasRoute, trip.FailReason);
            Assert.AreEqual(1, trip.Legs[0].Path.Directed[1] >> 1);
            var off = new Vector2(35, 35);
            nav.SetPoseForTest(off, 90, 0);
            nav.StepForTest(off, 90, 0, RouteTracker.RerouteHoldS);
            nav.SendMessage("Update"); // enqueue the reroute
            nav.SendMessage("Update"); // complete the small search
            Assert.AreEqual(1, nav.RerouteCount);
            Assert.AreEqual(PlanStatus.Ok, nav.LastStatus, nav.TripNotice);
            Assert.AreSame(trip, nav.Trip);
            Assert.AreEqual(140f, nav.Path.Length, 0.01f);
            Assert.IsFalse(trip.Legs[0].Relaxed);
        }

        [Test]
        public void StrictCargoRejectsOffsetCarriagewaysAtTheSameGraphNode()
        {
            var next = Eastbound(1f);
            next.NodePos[0] = Vector2.zero; // shared node, different points in the directed road geometry
            var trip = SyntheticCargo(Eastbound(), next);
            Assert.IsFalse(trip.StepPlan(new Vector2(25, 0), 90));
            Assert.IsTrue(trip.StepPlan(new Vector2(25, 0), 90));
            Assert.IsTrue(trip.Failed);
        }

        [Test]
        public void TruckOutsideTripCannotStartOnRoadWithMatchingLocalCoordinates()
        {
            // WORKING_VALUE: both tiles have identical local roads, 2048 m apart.
            var nav = New("Outside").AddComponent<NavigationService>();
            nav.regionId = B;
            nav.SetGraphForTest(Eastbound());
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            var data = new NavTripData {
                id = "outside", tiles = new[] { A }, goalTile = A, goalX = 75,
                joins = new NavTripJoin[0]
            };
            var trip = new NavTrip(data, _ => (true, 0d, 0d));
            trip.Legs[0].Graph = Eastbound();
            nav.StartTrip(trip, 2048, 0, remember: false);
            nav.StepTripForTest();
            Assert.AreEqual(-1, trip.Current);
            Assert.IsFalse(nav.Guidance.HasRoute,
                $"truck={nav.Position}, start={nav.Path.Points[0]}, distance={nav.Guidance.OffRouteM}");
            Assert.AreEqual(PlanStatus.NoPath, nav.LastStatus);

            // A valid visit in the same trip still starts from the truck.
            nav.regionId = A;
            nav.StartTrip(trip, 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.Guidance.HasRoute);
            Assert.AreEqual(nav.Position, nav.Path.Points[0]);
        }

        [UnityTest]
        public IEnumerator LiveMassChangeReplansTheRemainingCargoAndPreservesOrdinaryChoice()
        {
            var nav = Setup(Graph(), out _, out _, out _, out _);
            var first = Eastbound();
            var later = Eastbound();
            later.EdgeMaxWeightC[1] = 1200;
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            double kg = 12000;
            nav.WeightKgSource = () => kg;
            PlayerPrefs.SetString(NavigationService.TripPref, "monki");
            var trip = SyntheticCargo(first, later);
            nav.StartTrip(trip, 0, 0, remember: false);
            Assert.AreEqual(2, nav.StepTripForTest());
            Assert.IsTrue(nav.Path.HasRoute);

            kg++;
            for (int i = 0; i < 4 && nav.Trip != null; i++) yield return null;
            Assert.IsNull(nav.Trip);
            Assert.IsFalse(nav.Path.HasRoute);
            Assert.IsFalse(nav.HasPin);
            Assert.AreEqual(NavText.CargoNoLegalRoute, nav.TripNotice);
            Assert.AreEqual("monki", PlayerPrefs.GetString(NavigationService.TripPref));
            var full = FullMapView.Create(nav);
            m_Go.Add(full.gameObject);
            full.Open();
            var texts = full.GetComponentsInChildren<Text>();
            Assert.AreEqual(NavText.CargoInterrupted, texts.Single(t => t.name == "Title").text);
            Assert.AreEqual(NavText.CargoNoLegalRoute, texts.Single(t => t.name == "Sub").text);
            full.Close();
        }

        [Test]
        public void LeavingTheCargoCorridorKeepsOrdinaryDestinationAndShowsReasonOnTheMap()
        {
            var nav = Setup(Graph(), out _, out var rootB, out _, out _);
            var first = Eastbound();
            nav.SetGraphForTest(first);
            nav.SetPoseForTest(new Vector2(25, 0), 90, 0);
            PlayerPrefs.SetString(NavigationService.TripPref, "monki");
            nav.StartTrip(SyntheticCargo(first, Eastbound()), 0, 0, remember: false);
            nav.StepTripForTest();
            Assert.IsTrue(nav.SwitchRegion(C, rootB, Vector2.zero));
            Assert.IsNull(nav.Trip);
            Assert.AreEqual("monki", PlayerPrefs.GetString(NavigationService.TripPref));
            var full = FullMapView.Create(nav);
            m_Go.Add(full.gameObject);
            full.Open();
            var texts = full.GetComponentsInChildren<UnityEngine.UI.Text>();
            Assert.AreEqual(NavText.CargoInterrupted, texts.Single(t => t.name == "Title").text);
            Assert.AreEqual(NavText.CargoOffCorridor, texts.Single(t => t.name == "Sub").text);
            full.Close();
        }

        [Test]
        public void OfferSearchDefersWorkAndPlansAtMostOneLegPerStep()
        {
            var trip = SyntheticCargo(Eastbound(), Eastbound());
            int creates = 0;
            using var scan = NavTrip.PlanOffers(new[] { new NavTripData() }, _ =>
            {
                creates++;
                return trip;
            }, new Vector2(25, 0), 90).GetEnumerator();
            Assert.AreEqual(0, creates, "opening the map schedules the scan");
            Assert.IsTrue(scan.MoveNext());
            Assert.AreEqual(1, trip.StepCount);
            Assert.IsNull(scan.Current);
            Assert.IsTrue(scan.MoveNext());
            Assert.AreEqual(2, trip.StepCount);
            Assert.AreSame(trip, scan.Current, "publish only a completed route");
            Assert.IsFalse(scan.MoveNext());
            Assert.AreEqual(1, creates);
        }

        [Test]
        public void TripDataJoinsLieOnTheSeamsAndGoalsInTheLastTile()
        {
            var g = Graph();
            var d = NavTripsData.LoadDefault();
            Assert.AreEqual(NavTripsData.ResourcePath, "Nav/nav_trips");
            foreach (var id in new[] { "tykocin", "monki", "s8" })
            {
                var t = d.Find(id);
                Assert.NotNull(t, id);
                Assert.AreEqual(t.tiles.Length - 1, t.joins.Length, id);
                for (int i = 0; i < t.joins.Length; i++)
                {
                    var j = t.joins[i];
                    int a = g.IndexOf(j.from), b = g.IndexOf(j.to);
                    Assert.GreaterOrEqual(a, 0, j.from); Assert.GreaterOrEqual(b, 0, j.to);
                    // within 2 m of both tiles (the corridor joins are graph boundary nodes; tile rectangles vs the
                    // 2048 m lattice differ by up to ~1.4 m, e.g. dk65-01 | dk65-02)
                    Assert.Less(g.DistanceTo(a, j.x, j.y), 2.0, $"{id}: join {j.from}->{j.to} on the seam (tile {j.from})");
                    Assert.Less(g.DistanceTo(b, j.x, j.y), 2.0, $"{id}: join {j.from}->{j.to} on the seam (tile {j.to})");
                    Assert.NotNull(Game.Core.Navigation.RouteGraph.Load(j.from), j.from);
                }
                int last = g.IndexOf(t.goalTile);
                Assert.AreEqual(t.tiles[t.tiles.Length - 1], t.goalTile);
                Assert.IsTrue(g.Contains(last, t.goalX, t.goalY, 1.0), $"{id}: goal inside {t.goalTile}");
            }
            Assert.AreEqual(28, d.Find("tykocin").tiles.Length);
        }

        [Test]
        public void ThreeTileTripIsOneContinuousRouteThroughTheSeams()
        {
            var g = Graph();
            var nav = Setup(g, out _, out _, out _, out Vector2 start);
            var data = ThreeTiles();
            var trip = new NavTrip(data, id => Anchor(g, id));
            Assert.IsFalse(trip.Failed, trip.FailReason);
            var ta = g.Tiles[g.IndexOf(A)];
            nav.StartTrip(trip, ta.anchorX, ta.anchorY, remember: false);
            int steps = nav.StepTripForTest();
            Assert.AreEqual(3, steps, "one leg per frame");
            Assert.IsTrue(trip.PlanDone);
            Assert.IsFalse(trip.Failed, trip.FailReason);
            Assert.AreEqual(3, trip.PlannedCount);
            var p = nav.Path;
            Assert.AreSame(trip.Combined, p);
            Assert.IsTrue(p.HasRoute);
            Debug.Log($"[TEST] 3-tile trip: {p.Length:F0} m, {p.Count} points, {p.ManCount} manoeuvres, planning {trip.TotalPlanMs:F1} ms, ETA {nav.Guidance.RemainingSeconds:F0} s");

            // seams: each leg ends SeamInsetM before the seam and the next starts SeamInsetM after it (+ snap to the
            // carriageway centreline, <= ~4 m) - a short straight bridge, no jump
            for (int i = 0; i + 1 < trip.Legs.Length; i++)
            {
                var la = trip.Legs[i]; var lb = trip.Legs[i + 1];
                Vector2 end = la.Path.Points[la.Path.Count - 1] + new Vector2((float)(la.AnchorX - ta.anchorX), (float)(la.AnchorY - ta.anchorY));
                Vector2 beg = lb.Path.Points[0] + new Vector2((float)(lb.AnchorX - ta.anchorX), (float)(lb.AnchorY - ta.anchorY));
                float gap = (beg - end).magnitude;
                Debug.Log($"[TEST] seam {la.RegionId}|{lb.RegionId}: bridge {gap:F2} m");
                Assert.Less(gap, 2f * NavTrip.SeamInsetM + 8f, $"seam {la.RegionId}|{lb.RegionId}: no jump");
            }
            foreach (var j in data.joins)
            {
                float d = DistToPath(p, Local(g, A, j.x, j.y));
                Assert.Less(d, 2f * NavTrip.SeamInsetM, $"route crosses the seam {j.from}|{j.to} at the corridor join (got {d:F1} m)");
            }
            Assert.Less((p.Points[0] - start).magnitude, 30f, "starts at the truck");
            Assert.Less((p.Destination - Local(g, A, data.goalX, data.goalY)).magnitude, 10f, "ends at the goal (in A's frame)");
            Assert.Greater(p.Length, (Local(g, A, data.goalX, data.goalY) - start).magnitude, "longer than the straight line");

            var gd = nav.Guidance;
            Assert.IsTrue(gd.HasRoute && gd.OnRoute);
            Assert.AreEqual(p.Length, gd.RemainingM, 30f);
            // ETA from the speed limits: between 80 km/h (truck max) and 20 km/h average
            Assert.Greater(gd.RemainingSeconds, p.Length / (80f / 3.6f));
            Assert.Less(gd.RemainingSeconds, p.Length / (20f / 3.6f));
            Assert.AreEqual("Test", nav.NameOf(p.DestinationName));
            Assert.AreEqual(1, p.ManCount - Enumerable.Range(0, p.ManCount).Count(k => p.ManType[k] != Game.Core.Navigation.Maneuver.Arrive), "only one arrival (the goal), none on the seams");
        }

        [Test]
        public void SeamSwitchKeepsTheGoalAndRebaseMovesNothing()
        {
            var g = Graph();
            var nav = Setup(g, out var rootA, out var rootB, out var truck, out _);
            var trip = new NavTrip(ThreeTiles(), id => Anchor(g, id));
            var ta = g.Tiles[g.IndexOf(A)]; var tb = g.Tiles[g.IndexOf(B)];
            nav.StartTrip(trip, ta.anchorX, ta.anchorY, remember: false);
            nav.StepTripForTest();
            var p = nav.Path;
            // a route point 150 m past the A|B seam (A frame)
            var seam = Local(g, A, ThreeTiles().joins[0].x, ThreeTiles().joins[0].y);
            int k0 = 0; float best = float.MaxValue;
            for (int i = 0; i < p.Count; i++) { float d = (p.Points[i] - seam).sqrMagnitude; if (d < best) { best = d; k0 = i; } }
            int k = k0; while (k < p.Count - 1 && p.S[k] < p.S[k0] + 150f) k++;
            Vector2 q = p.Points[k], dir = (p.Points[k] - p.Points[k - 1]).normalized;
            truck.position = new Vector3(q.x, 0f, q.y);
            truck.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            nav.StepForTest(q, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 14f, 0.1f);
            float remBefore = nav.Guidance.RemainingM;
            Vector2 goalB = trip.GoalIn(tb.anchorX, tb.anchorY);

            var oldToNew = new Vector2((float)(ta.anchorX - tb.anchorX), (float)(ta.anchorY - tb.anchorY));
            Assert.IsTrue(nav.SwitchRegion(B, rootB, oldToNew));
            Assert.AreSame(trip, nav.Trip, "trip kept across the seam");
            Assert.AreEqual(1, trip.Current);
            Assert.IsTrue(nav.HasPin);
            Assert.Less((nav.Pin - goalB).magnitude, 0.01f, "goal re-expressed in B's frame");
            Assert.AreEqual(tb.anchorX, nav.AnchorX, 0.01); Assert.AreEqual(tb.anchorY, nav.AnchorY, 0.01);
            nav.SampleForTest();
            var qb = q + oldToNew;
            Assert.Less((nav.Position - qb).magnitude, 0.01f);
            nav.StepForTest(nav.Position, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 14f, 0.1f);
            Assert.IsTrue(nav.Guidance.OnRoute, "on the recomposed route in B's frame");
            Assert.AreEqual(remBefore, nav.Guidance.RemainingM, 2f, "remaining distance continuous across the switch");
            Assert.Less(nav.Path.Points[0].x - qb.x, 2100f, "the path starts in B's leg (A's leg dropped)");

            // origin rebase: roots and truck shift together
            var shift = new Vector3(-2048f, 0f, 1024f);
            foreach (var t in new[] { rootA, rootB, truck }) t.position += shift;
            nav.SampleForTest();
            Assert.Less((nav.Position - qb).magnitude, 0.01f, "no jump after a rebase");
            nav.StepForTest(nav.Position, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 14f, 0.1f);
            Assert.AreEqual(remBefore, nav.Guidance.RemainingM, 2f);
        }

        [Test]
        public void RerouteReplansOnlyTheTrucksLegAndKeepsTheGoal()
        {
            var g = Graph();
            var nav = Setup(g, out _, out _, out _, out Vector2 start);
            var trip = new NavTrip(ThreeTiles(), id => Anchor(g, id));
            var ta = g.Tiles[g.IndexOf(A)];
            nav.StartTrip(trip, ta.anchorX, ta.anchorY, remember: false);
            nav.StepTripForTest();
            Vector2 dest = nav.Path.Destination;
            double planned1 = trip.Legs[1].PlanMs, planned2 = trip.Legs[2].PlanMs;
            int v = nav.Path.Version;
            // the truck is on a road 150 m along the route, then re-route from there (as after leaving the route)
            var p = nav.Path;
            int k = 0; while (k < p.Count - 1 && p.S[k] < 150f) k++;
            nav.StepForTest(p.Points[k], 270f, 10f, 0.1f);
            nav.ReplanTripLegForTest();
            Assert.AreSame(trip, nav.Trip);
            Assert.AreNotEqual(v, nav.Path.Version, "recomposed");
            Assert.Less((nav.Path.Destination - dest).magnitude, 0.5f, "same goal");
            Assert.AreEqual(planned1, trip.Legs[1].PlanMs, "leg 2 not re-planned");
            Assert.AreEqual(planned2, trip.Legs[2].PlanMs, "leg 3 not re-planned");
            Assert.AreEqual(1, nav.RerouteCount);
        }

        [Test]
        public void TrackingTheLongRouteAllocatesNothing()
        {
            var g = Graph();
            var nav = Setup(g, out _, out _, out _, out _);
            var trip = new NavTrip(NavTripsData.LoadDefault().Find("tykocin"), id => Anchor(g, id));
            var ta = g.Tiles[g.IndexOf(A)];
            nav.StartTrip(trip, ta.anchorX, ta.anchorY, remember: false);
            nav.StepTripForTest();
            Assert.IsFalse(trip.Failed, trip.FailReason);
            var p = nav.Path;
            // drive along the route 1 m per step (warm-up first: JIT, first ETA)
            for (int i = 0; i < 50; i++) nav.StepForTest(p.Points[Mathf.Min(i, p.Count - 1)], 270f, 14f, 0.02f);
            long a0 = System.GC.GetAllocatedBytesForCurrentThread();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            for (int i = 50; i < Mathf.Min(p.Count, 3050); i++, n++)
            {
                Vector2 d = p.Points[i] - p.Points[i - 1];
                nav.StepForTest(p.Points[i], Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 14f, 0.02f);
            }
            sw.Stop();
            long a1 = System.GC.GetAllocatedBytesForCurrentThread();
            Debug.Log($"[TEST] tracking on the {p.Length:F0} m trip ({p.Count} points): {sw.Elapsed.TotalMilliseconds * 1000.0 / n:F1} us/step over {n} steps, {a1 - a0} B allocated");
            Assert.AreEqual(0, a1 - a0, "zero GC in the driving loop");
        }

        [Test]
        public void MissingCorridorsHideGpsRoutesAndPreventStartingSavedDestination()
        {
            const string start = "bialystok-industrial-c";
            var graph = Graph();
            int current = graph.IndexOf(start);
            var root = New(start).AddComponent<WorldRegionRoot>();
            root.regionId = start;
            root.anchorX = graph.Tiles[current].anchorX;
            root.anchorY = graph.Tiles[current].anchorY;
            var streamer = New("Streamer").AddComponent<WorldStreamer>();
            streamer.source = new BuildTileSource(_ => false);
            streamer.Init(graph, current, root);
            var host = New("Navigation");
            var truck = New("Truck").transform;
            var nav = NavigationService.Install(host, truck, null, root.transform, start);
            Assert.IsTrue(nav.Ready);
            PlayerPrefs.SetString(NavigationService.TripPref, "s8");
            var follower = NavStreamFollower.Install(host, nav, null, truck);
            follower.Step(streamer);
            Assert.IsEmpty(nav.TripIds);
            Assert.IsNull(nav.Trip);
        }

        [UnityTest]
        public IEnumerator FullMapS8FromIndustrialCKeepsDestinationAcrossEverySeam()
        {
            const string start = "bialystok-industrial-c";
            var graph = Graph();
            int current = graph.IndexOf(start);
            var origin = graph.Tiles[current];
            var root = New(start).AddComponent<WorldRegionRoot>();
            root.regionId = start;
            root.anchorX = origin.anchorX;
            root.anchorY = origin.anchorY;
            var streamer = New("Streamer").AddComponent<WorldStreamer>();
            streamer.source = new BuildTileSource(_ => true);
            streamer.Init(graph, current, root);

            var host = New("Navigation");
            var truck = New("Truck").transform;
            var nav = NavigationService.Install(host, truck, null, root.transform, start);
            Assert.IsTrue(nav.Ready);
            nav.enabled = false;
            // Westbound on Kombatantów, the same road sample as NavHudTests.
            nav.SetPoseForTest(new Vector2(-1.7f, -897.8f), 270f, 0f);
            PlayerPrefs.SetString(NavigationService.TripPref, "-");
            var follower = NavStreamFollower.Install(host, nav, null, truck);
            follower.Step(streamer);
            var map = FullMapView.Create(nav);
            m_Go.Add(map.gameObject);
            map.Open();
            for (int i = 0; i < 10 && nav.TripChoicesPlanning; i++) yield return null;
            Assert.IsFalse(nav.TripChoicesPlanning);
            var button = map.GetComponentsInChildren<Button>().Single(b => b.name == "Trip");
            foreach (var id in new[] { "tykocin", "monki", "s8", "wasilkow", null, "tykocin", "monki", "s8" })
            {
                button.onClick.Invoke();
                Assert.AreEqual(id, nav.Trip?.Id);
            }
            Assert.AreEqual("s8", PlayerPrefs.GetString(NavigationService.TripPref));
            map.Close();

            var data = NavTripsData.LoadDefault().Find("s8");
            Assert.AreEqual(start, data.tiles[0]);
            Assert.AreEqual("bialystok-maczka", data.tiles[1]);
            Assert.AreEqual("s8-05", data.tiles.Last());
            Assert.AreEqual("s8-05", data.goalTile);
            var trip = nav.Trip;
            nav.StepTripForTest();
            Assert.IsFalse(trip.Failed, trip.FailReason);
            for (int i = 0; i < data.tiles.Length; i++)
            {
                string id = data.tiles[i];
                if (i > 0)
                {
                    var tile = graph.Tiles[graph.IndexOf(id)];
                    var frame = New(id).transform;
                    frame.position = new Vector3((float)(tile.anchorX - origin.anchorX), 0f, (float)(tile.anchorY - origin.anchorY));
                    var shift = new Vector2((float)(nav.AnchorX - tile.anchorX), (float)(nav.AnchorY - tile.anchorY));
                    Assert.IsTrue(nav.SwitchRegion(id, frame, shift), id);
                }
                Assert.AreSame(trip, nav.Trip, id);
                Assert.AreEqual(i, trip.Current, id);
                Assert.IsTrue(nav.HasPin, id);
                Assert.Less(Vector2.Distance(nav.Pin, Local(graph, id, data.goalX, data.goalY)), 0.01f, id);
                Assert.IsTrue(nav.Path.HasRoute, id);
                if (i < data.joins.Length)
                {
                    var seam = data.joins[i];
                    Assert.Less(DistToPath(nav.Path, Local(graph, id, seam.x, seam.y)), 2f * NavTrip.SeamInsetM, id);
                }
            }
        }

        [Test]
        public void WholeTykocinTripFromKleeberga()
        {
            var g = Graph();
            var nav = Setup(g, out _, out _, out _, out Vector2 start);
            var data = NavTripsData.LoadDefault().Find("tykocin");
            var trip = new NavTrip(data, id => Anchor(g, id));
            var ta = g.Tiles[g.IndexOf(A)];
            nav.StartTrip(trip, ta.anchorX, ta.anchorY, remember: false);
            Assert.AreEqual(2, trip.Current, "kleeberga = 3rd tile of the corridor");
            int steps = nav.StepTripForTest();
            Assert.IsFalse(trip.Failed, trip.FailReason);
            Assert.AreEqual(data.tiles.Length - 2, steps);
            var p = nav.Path;
            float straight = (Local(g, A, data.goalX, data.goalY) - start).magnitude;
            Debug.Log($"[TEST] tykocin trip from {A}: {p.Length:F0} m (straight {straight:F0} m), {p.Count} points, {p.ManCount} manoeuvres, " +
                      $"planning {trip.TotalPlanMs:F1} ms over {steps} frames (max leg {trip.Legs.Max(l => l.PlanMs):F2} ms), ETA {nav.Guidance.RemainingSeconds / 60f:F1} min");
            Assert.Greater(p.Length, straight);
            Assert.Less(p.Length, 2f * straight);
            for (int i = 2; i < data.joins.Length; i++)
            {
                var j = data.joins[i];
                Assert.Less(DistToPath(p, Local(g, A, j.x, j.y)), 2f * NavTrip.SeamInsetM, $"join {j.from}|{j.to}");
            }
        }

        [Test]
        public void TripChoiceRouteToThenRememberedThenStreamer()
        {
            var trips = new NavTripsData { trips = new[] { new NavTripData { id = "s8" } } };
            Assert.AreEqual("monki", NavStreamFollower.ChooseTrip(new[] { "Kamion.exe", "-route_to", "monki" }, "s8", "tykocin", trips));
            Assert.AreEqual("s8", NavStreamFollower.ChooseTrip(new[] { "Kamion.exe" }, "s8", "tykocin", trips));
            Assert.IsNull(NavStreamFollower.ChooseTrip(new[] { "Kamion.exe" }, "-", "tykocin", trips));
            Assert.AreEqual("tykocin", NavStreamFollower.ChooseTrip(new[] { "Kamion.exe" }, "", "tykocin", trips));
            Assert.AreEqual("tykocin", NavStreamFollower.ChooseTrip(System.Array.Empty<string>(), "", null, trips));
        }

        [Test]
        public void MapPinEndsTheTripAndClearForgetsIt()
        {
            var g = Graph();
            var nav = Setup(g, out _, out _, out _, out Vector2 start);
            var ta = g.Tiles[g.IndexOf(A)];
            nav.StartTrip(new NavTrip(ThreeTiles(), id => Anchor(g, id)), ta.anchorX, ta.anchorY);
            Assert.AreEqual("test3", PlayerPrefs.GetString(NavigationService.TripPref));
            nav.SetPin(start + new Vector2(-200f, 0f));
            Assert.IsNull(nav.Trip, "a pin from the map replaces the trip");
            nav.StartTrip(new NavTrip(ThreeTiles(), id => Anchor(g, id)), ta.anchorX, ta.anchorY);
            nav.ClearRoute();
            Assert.IsNull(nav.Trip);
            Assert.IsFalse(nav.HasPin);
            Assert.AreEqual("-", PlayerPrefs.GetString(NavigationService.TripPref), "cleared = remembered as none");
        }
    }
}
