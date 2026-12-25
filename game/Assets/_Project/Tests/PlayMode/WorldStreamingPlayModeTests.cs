using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Game.Core;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0235 scenario for the lead: route autopilot from dk65-03 into dk65-04 (seam y = 599295, portal x = 768695)
    /// with the neighbour streamed additively. Records every frame (dt, GC bytes allocated in the frame, tile states,
    /// vehicle position) to artifacts/streaming-0235/dk65-03-04-frames.csv. Asserts: dk65-04 Ready before the truck
    /// reaches the seam, the seam closures disabled at the crossing, no safety-net reset, the truck 300 m into dk65-04,
    /// one origin rebase with the truck back near (0, 0, 0). Frame time / GC numbers are logged, not asserted (the editor
    /// is not the phone: the gate is the A16 run).
    /// Needs World_dk65-03 and World_dk65-04_Tile in the build (scripts/import-region.ps1 for both after ADR 0235).
    /// </summary>
    public class WorldStreamingPlayModeTests
    {
        const string StartScene = "World_dk65-03";
        const string BootScene = "Boot";
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        const double SeamY = 599295.0;
        /// <summary>Max jump of the rendered vehicle pose in the rebase frame beyond the origin offset and its own motion
        /// [m] (review s22 #114 P2-6: Rigidbody interpolation across the rebase was only logged). WORKING_VALUE.</summary>
        const float MaxRebaseJumpM = 0.05f;

        // Streaming is opt-in (ADR 0273 §7, launch argument stream=1); the test switches it on for its scene only.
        [SetUp] public void EnableStreaming() => WorldStreamer.EnabledOverride = true;
        [TearDown] public void ResetStreaming() => WorldStreamer.EnabledOverride = null;

        [UnityTest]
        public IEnumerator PlotGroupsMatchCameraCallbacks([Values(false, true)] bool reverse)
        {
            bool enabledBefore = PlotViewCull.Enabled;
            var host = new GameObject("Plot probes");
            var tile = SceneManager.CreateScene("Unload plot group");
            try
            {
                PlotViewCull.Enabled = true;
                GameObject Child(string label)
                {
                    var go = new GameObject(label);
                    go.transform.SetParent(host.transform);
                    return go;
                }
                var cab = Child("Cab").AddComponent<Camera>();
                var mirror = Child("Mirror").AddComponent<Camera>();
                cab.enabled = mirror.enabled = false;
                mirror.gameObject.AddComponent<Game.Rendering.ExtraViewTag>().kind = ExtraViewKind.Mirror;
                Renderer Probe(float z)
                {
                    var go = Child("Plot");
                    go.transform.position = Vector3.forward * z;
                    var mesh = go.AddComponent<MeshRenderer>();
                    mesh.localBounds = new Bounds(Vector3.zero, Vector3.one);
                    return mesh;
                }
                // Keep probes alive across unload so stale membership remains observable.
                var shortFar = Probe(15);
                var longNear = Probe(15);
                var longFar = Probe(30);
                var hidden = Probe(5);
                hidden.forceRenderingOff = true;
                var probes = new[] { shortFar, longNear, longFar, hidden };
                PlotViewCull Group(float range, params Renderer[] members)
                {
                    var go = Child("Group");
                    go.SetActive(false);
                    var group = go.AddComponent<PlotViewCull>();
                    group.extraViewRangeM = range;
                    group.renderers = members;
                    return group;
                }
                var a = Group(10, shortFar);
                var b = Group(20, longNear, longFar, hidden);
                a.transform.SetParent(null);
                SceneManager.MoveGameObjectToScene(a.gameObject, tile);
                var first = reverse ? b : a;
                var second = reverse ? a : b;
                first.gameObject.SetActive(true);
                second.gameObject.SetActive(true);

                System.Action<ScriptableRenderContext, Camera> Bind(PlotViewCull group, string method) =>
                    (System.Action<ScriptableRenderContext, Camera>)typeof(PlotViewCull)
                        .GetMethod(method, PrivateInstance).CreateDelegate(
                            typeof(System.Action<ScriptableRenderContext, Camera>), group);
                var begin = Bind(first, "OnBegin") + Bind(second, "OnBegin");
                var end = Bind(first, "OnEnd") + Bind(second, "OnEnd");
                void Check(Camera camera, int visible)
                {
                    var predicted = System.Array.ConvertAll(probes, r => PlotViewCull.HiddenFor(camera, r));
                    begin(default, camera);
                    try
                    {
                        int count = 0;
                        for (int i = 0; i < probes.Length; i++)
                        {
                            Assert.AreEqual(probes[i].forceRenderingOff, predicted[i], $"probe {i}");
                            if (!predicted[i]) count++;
                        }
                        Assert.AreEqual(visible, count);
                    }
                    finally { end(default, camera); }
                    CollectionAssert.AreEqual(new[] { false, false, false, true },
                        System.Array.ConvertAll(probes, r => r.forceRenderingOff));
                }
                Check(mirror, 1);
                Check(cab, 3);
                void Drive()
                {
                    for (int i = 0; i < 128; i++)
                    {
                        var camera = i % 2 == 0 ? cab : mirror;
                        foreach (var probe in probes) PlotViewCull.HiddenFor(camera, probe);
                        begin(default, camera);
                        end(default, camera);
                    }
                }
                GcAllocCounter.AssertZero(Drive, Drive);
                a.gameObject.SetActive(false);
                begin = Bind(b, "OnBegin");
                end = Bind(b, "OnEnd");
                Check(mirror, 2);
                a.gameObject.SetActive(true);
                yield return SceneManager.UnloadSceneAsync(tile);
                Check(cab, 3);
                Check(mirror, 2);
            }
            finally
            {
                PlotViewCull.Enabled = enabledBefore;
                if (tile.isLoaded) SceneManager.UnloadSceneAsync(tile);
                Object.Destroy(host);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator DestroyWhileNeighbourWaits_ReleasesQueue(
            [Values(false, true)] bool atActivationGate)
        {
            if (!Application.CanStreamedLevelBeLoaded(BootScene))
                Assert.Ignore("Boot is required for the queue regression");

            var streamer = MakeBootTileStreamer();
            var host = streamer.gameObject;
            int sceneCount = SceneManager.sceneCount;
            int bootScenesBefore = LoadedScenesNamed(BootScene);
            var lease = new CountingTileSource { Held = 1 };
            streamer.source = lease;
            var neighbour = GetTile(streamer, 1);
            neighbour.GetType().GetField("leased").SetValue(neighbour, true);
            var oldLoad = StartBootTileLoad(streamer);
            float initialProgress = oldLoad.progress;
            Debug.Log($"[STREAM-RETURN-TEST] enqueue progress={initialProgress:F2}, scene entries added={SceneManager.sceneCount - sceneCount}");

            float deadline = Time.realtimeSinceStartup + 15f; // WORKING_VALUE, failure bound for the fixture.
            bool gateOpened = false;
            bool queueAdvanced = false;
            int lateCallbacks = 0;
            void LogRetiredLoad(string message, string stack, LogType type)
            {
                if (message.StartsWith("[STREAM] retired load completed: Boot ")) lateCallbacks++;
            }
            Application.logMessageReceived += LogRetiredLoad;
            try
            {
                if (atActivationGate)
                {
                    while (oldLoad.progress < 0.9f && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.That(oldLoad.progress, Is.GreaterThanOrEqualTo(0.9f));
                }
                else Assert.That(initialProgress, Is.LessThan(0.9f));
                Assert.IsFalse(oldLoad.allowSceneActivation);

                Object.DestroyImmediate(host);
                gateOpened = oldLoad.allowSceneActivation;
                float exitProgress = oldLoad.progress;
                var probe = Resources.UnloadUnusedAssets();
                float probeStart = Time.realtimeSinceStartup;
                deadline = probeStart + 20f; // WORKING_VALUE, bounded observation of the stalled queue.
                while ((!probe.isDone || lease.Held != 0 || LoadedScenesNamed(BootScene) != bootScenesBefore)
                       && Time.realtimeSinceStartup < deadline) yield return null;
                queueAdvanced = probe.isDone;
                int remainingScenes = LoadedScenesNamed(BootScene) - bootScenesBefore;
                Debug.Log($"[STREAM-RETURN-TEST] destroyed at progress={exitProgress:F2}, gate opened={gateOpened}, " +
                    $"queue advanced={queueAdvanced}, elapsed={Time.realtimeSinceStartup - probeStart:F2}s, leases={lease.Held}, leftover scenes={remainingScenes}, late callbacks={lateCallbacks}");
                Assert.AreEqual(0, remainingScenes);
                Assert.AreEqual(0, lease.Held);
                Assert.AreEqual(1, lease.Released);
            }
            finally
            {
                Application.logMessageReceived -= LogRetiredLoad;
                // Drain the fixture even when running against the old implementation.
                if (host != null) Object.DestroyImmediate(host);
                if (!oldLoad.isDone) oldLoad.allowSceneActivation = true;
            }
            yield return oldLoad;
            var bootLoad = SceneManager.LoadSceneAsync(BootScene, LoadSceneMode.Single);
            deadline = Time.realtimeSinceStartup + 15f;
            while (!bootLoad.isDone && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(bootLoad.isDone, "Boot load completed");
            Assert.AreEqual(BootScene, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<Game.UI.Skins.MainMenu.MainMenuScreen>());
            Assert.IsNull(Object.FindAnyObjectByType<Game.UI.BootMenu>());
            Assert.IsTrue(gateOpened, "destroying the owner must open the activation gate without a synchronous scene load");
            Assert.IsTrue(queueAdvanced, "the next Unity operation completed");
            Assert.AreEqual(1, lateCallbacks, "the retired request handled exactly one scene callback");
        }

        static WorldStreamer MakeBootTileStreamer()
        {
            var host = new GameObject("Streaming queue fixture");
            var root = host.AddComponent<WorldRegionRoot>();
            root.regionId = "fixture-start";
            var streamer = host.AddComponent<WorldStreamer>();
            streamer.Init(new TileGraph(new TileGraphData
            {
                schema = TileGraph.Schema,
                tiles = new[]
                {
                    new TileData { id = root.regionId, xmin = 0, xmax = 2048, ymin = 0, ymax = 2048 },
                    new TileData { id = "fixture-neighbour", xmin = 2048, xmax = 4096, ymin = 0, ymax = 2048 },
                },
            }), 0, root);
            return streamer;
        }

        static AsyncOperation StartBootTileLoad(WorldStreamer streamer)
        {
            // Use a scene present in a clean checkout to exercise Unity's real async queue.
            object tile = GetTile(streamer, 1);
            tile.GetType().GetField("sceneName").SetValue(tile, BootScene);
            streamer.Policy.SetState(1, TileState.Loading);
            CallStreamer(streamer, "StartLoad", tile);
            return GetTileOperation(tile);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LateNeighbourCompletion_LeavesRestartedSessionTileLoaded()
        {
            if (!Application.CanStreamedLevelBeLoaded(BootScene))
                Assert.Ignore("Boot is required for the queue regression");

            yield return SceneManager.LoadSceneAsync(BootScene, LoadSceneMode.Single);
            Scene menu = SceneManager.GetActiveScene();
            var old = MakeBootTileStreamer();
            WorldStreamer next = null;
            AsyncOperation oldLoad = null, nextLoad = null;
            Scene oldTile = default, nextTile = default;
            void ObserveTile(Scene scene, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Additive || scene.name != BootScene) return;
                if (oldTile == default) { oldTile = scene; return; }
                nextTile = scene;
                var root = new GameObject("Synthetic tile root").AddComponent<WorldRegionRoot>();
                root.regionId = "fixture-neighbour";
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            }

            SceneManager.sceneLoaded += ObserveTile;
            try
            {
                oldLoad = StartBootTileLoad(old);
                Object.DestroyImmediate(old.gameObject);
                next = MakeBootTileStreamer();
                // Simulate a region first loaded with the vehicle, then streamed back additively.
                var returning = GetTile(next, 1);
                returning.GetType().GetField("fromStartScene").SetValue(returning, true);
                nextLoad = StartBootTileLoad(next);
                float deadline = Time.realtimeSinceStartup + 15f; // WORKING_VALUE, failure bound for the fixture.
                while ((next.StateOf("fixture-neighbour") != TileState.Ready || oldTile.isLoaded) &&
                       Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    CallStreamer(next, "ProgressLoads");
                    ProgressFixtureActivation(next, next.transform);
                }
                Assert.IsTrue(oldLoad.isDone);
                Assert.IsTrue(nextLoad.isDone);
                Assert.AreNotEqual(default(Scene), oldTile, "retired request reached sceneLoaded");
                Assert.IsFalse(oldTile.isLoaded);
                Assert.IsTrue(nextTile.isLoaded);
                Assert.AreNotEqual(oldTile, nextTile);
                Assert.AreEqual(TileState.Ready, next.StateOf("fixture-neighbour"));
                Assert.AreEqual(menu, SceneManager.GetActiveScene());
                Assert.IsTrue(menu.isLoaded, "same-name Boot scene already open");

                Object.DestroyImmediate(next.gameObject);
                deadline = Time.realtimeSinceStartup + 15f;
                while (nextTile.isLoaded && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsFalse(nextTile.isLoaded, "owner destruction unloads a fully activated tile as well");
                Assert.IsTrue(menu.isLoaded);
                Assert.AreEqual(1, LoadedScenesNamed(BootScene));
                Debug.Log($"[STREAM-RETURN-TEST] old tile={oldTile.handle}, new tile={nextTile.handle}, " +
                    $"menu={menu.handle}: one delayed scene callback, zero leftover tiles");
            }
            finally
            {
                SceneManager.sceneLoaded -= ObserveTile;
                if (old != null) Object.DestroyImmediate(old.gameObject);
                if (next != null) Object.DestroyImmediate(next.gameObject);
                if (oldLoad != null && !oldLoad.isDone) oldLoad.allowSceneActivation = true;
                if (nextLoad != null && !nextLoad.isDone) nextLoad.allowSceneActivation = true;
            }
        }

        static int LoadedScenesNamed(string name)
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.name == name) count++;
            }
            return count;
        }


        public enum ExitPhase { BeforeGate, AtGate, Activated }

        sealed class CountingTileSource : ITileSceneSource
        {
            public int Held;
            public int Released;
            public bool IsAvailable(string region, string tier) => region == "dk65-04";
            public bool FromPack(string region, string tier) => IsAvailable(region, tier);
            public IEnumerator Acquire(string region, string tier, System.Action<bool> done)
            {
                Held++;
                done(true);
                yield break;
            }
            public void Release(string region, string tier)
            {
                Held--;
                Released++;
            }
        }

        static object GetTile(WorldStreamer streamer, int index) =>
            ((System.Array)typeof(WorldStreamer).GetField("m_Tiles", PrivateInstance).GetValue(streamer)).GetValue(index);

        static AsyncOperation GetTileOperation(object tile) =>
            (AsyncOperation)tile.GetType().GetField("op").GetValue(tile);

        static void CallStreamer(WorldStreamer streamer, string method, params object[] args) =>
            typeof(WorldStreamer).GetMethod(method, PrivateInstance).Invoke(streamer, args);

        static void ProgressFixtureActivation(WorldStreamer streamer, Transform position)
        {
            // Supply a position for activation telemetry only. Keep automatic streaming decisions off in Update.
            streamer.vehicle = position;
            try { CallStreamer(streamer, "ProgressActivation"); }
            finally { streamer.vehicle = null; }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ReturnToBoot_RestartingSameRegionLoadsNeighbour(
            [Values(ExitPhase.BeforeGate, ExitPhase.AtGate, ExitPhase.Activated)] ExitPhase phase)
        {
            string tileScene = RegionScenes.TileSceneNameFor("dk65-04");
            if (!Application.CanStreamedLevelBeLoaded(StartScene) || !Application.CanStreamedLevelBeLoaded(tileScene))
                Assert.Ignore($"{StartScene} / {tileScene} not in the build");

            WorldStreamer.EnabledOverride = false;
            var oldSource = new CountingTileSource();
            var newSource = new CountingTileSource();
            int lateCallbacks = 0;
            void LogRetiredLoad(string message, string stack, LogType type)
            {
                if (message.StartsWith($"[STREAM] retired load completed: {tileScene} "))
                    lateCallbacks++;
            }
            Application.logMessageReceived += LogRetiredLoad;
            AsyncOperation operation = null;
            const float waitSeconds = 25f; // WORKING_VALUE, failure bound for the imported fixture.
            try
            {
                yield return SceneManager.LoadSceneAsync(StartScene, LoadSceneMode.Single);
                yield return null;
                var boot = Object.FindAnyObjectByType<DrivingLabBootstrap>();
                Assert.IsNotNull(boot);
                var vehicle = Object.FindAnyObjectByType<VehicleBody>();
                Assert.IsNotNull(vehicle);
                var root = Object.FindAnyObjectByType<WorldRegionRoot>();
                var streamer = WorldStreamer.TryInstall(boot.gameObject, root, null, null, RegionScenes.LowTier, StreamingSettings.BudgetForTier(RegionScenes.LowTier, true), oldSource);
                Assert.IsNotNull(streamer);
                int index = streamer.Graph.IndexOf("dk65-04");
                object tile = GetTile(streamer, index);
                streamer.Policy.SetState(index, TileState.Loading);
                CallStreamer(streamer, "BeginLoad", tile);
                float deadline = Time.realtimeSinceStartup + waitSeconds;
                while ((operation = GetTileOperation(tile)) == null && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsNotNull(operation);

                if (phase == ExitPhase.BeforeGate) Assert.Less(operation.progress, 0.9f);
                else
                {
                    while (operation.progress < 0.9f && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.GreaterOrEqual(operation.progress, 0.9f);
                    if (phase == ExitPhase.Activated)
                    {
                        CallStreamer(streamer, "ProgressLoads");
                        while (streamer.StateOf("dk65-04") != TileState.Ready && Time.realtimeSinceStartup < deadline)
                        {
                            yield return null;
                            ProgressFixtureActivation(streamer, vehicle.transform);
                        }
                        Assert.AreEqual(TileState.Ready, streamer.StateOf("dk65-04"));
                    }
                    else Assert.IsFalse(operation.allowSceneActivation);
                }

                float exitProgress = operation.progress;
                boot.ReturnToMenu();
                deadline = Time.realtimeSinceStartup + waitSeconds;
                while (SceneManager.GetActiveScene().name != BootScene && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.AreEqual(BootScene, SceneManager.GetActiveScene().name);
                Assert.IsNotNull(Object.FindAnyObjectByType<Game.UI.Skins.MainMenu.MainMenuScreen>());
                Assert.IsNull(Object.FindAnyObjectByType<Game.UI.BootMenu>());
                while ((LoadedScenesNamed(tileScene) != 0 || oldSource.Held != 0) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Debug.Log($"[STREAM-RETURN-TEST] {phase}, progress={exitProgress:F2}: Boot active, " +
                    $"tiles={LoadedScenesNamed(tileScene)}, leases={oldSource.Held}, late callbacks={lateCallbacks}");
                Assert.AreEqual(0, LoadedScenesNamed(tileScene));
                Assert.AreEqual(0, oldSource.Held);
                Assert.AreEqual(1, oldSource.Released);

                yield return SceneManager.LoadSceneAsync(StartScene, LoadSceneMode.Single);
                yield return null;
                boot = Object.FindAnyObjectByType<DrivingLabBootstrap>();
                Assert.IsNotNull(boot);
                vehicle = Object.FindAnyObjectByType<VehicleBody>();
                Assert.IsNotNull(vehicle);
                var next = WorldStreamer.TryInstall(boot.gameObject, Object.FindAnyObjectByType<WorldRegionRoot>(),
                    null, null, RegionScenes.LowTier, StreamingSettings.BudgetForTier(RegionScenes.LowTier, true), newSource);
                Assert.IsNotNull(next);
                next.Policy.SetState(index, TileState.Loading);
                CallStreamer(next, "BeginLoad", GetTile(next, index));
                deadline = Time.realtimeSinceStartup + waitSeconds;
                while (next.StateOf("dk65-04") != TileState.Ready && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    CallStreamer(next, "ProgressLoads");
                    ProgressFixtureActivation(next, vehicle.transform);
                }
                Assert.AreEqual(TileState.Ready, next.StateOf("dk65-04"));
                Assert.AreEqual(1, LoadedScenesNamed(tileScene));
                Assert.AreEqual(1, newSource.Held);
                boot.ReturnToMenu();
                deadline = Time.realtimeSinceStartup + waitSeconds;
                while ((SceneManager.GetActiveScene().name != BootScene || newSource.Held != 0) &&
                       Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(BootScene, SceneManager.GetActiveScene().name);
                Assert.AreEqual(0, LoadedScenesNamed(tileScene));
                Assert.AreEqual(0, newSource.Held);
                Assert.AreEqual(1, newSource.Released);
            }
            finally
            {
                Application.logMessageReceived -= LogRetiredLoad;
                if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Dk65_03_To_04_RouteAutopilot_LoadsTheNeighbourAdditively()
        {
            string tileScene = RegionScenes.TileSceneNameFor("dk65-04");
            if (!Application.CanStreamedLevelBeLoaded(StartScene) || !Application.CanStreamedLevelBeLoaded(tileScene))
                Assert.Ignore($"{StartScene} / {tileScene} not in the build - run scripts/import-region.ps1 -Region dk65-03 and -Region dk65-04");
            Physics.simulationMode = SimulationMode.FixedUpdate;
            SceneManager.LoadScene(StartScene, LoadSceneMode.Single);
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<DrivingLabBootstrap>();
            var body = Object.FindAnyObjectByType<VehicleBody>();
            Assert.IsNotNull(boot); Assert.IsNotNull(body);
            var streamer = WorldStreamer.Active;   // installed by the one hook in DrivingLabBootstrap (ADR 0273 §10)
            Assert.IsNotNull(streamer, "world scene with a neighbour tile scene in the build installs the streamer");
            Assert.AreEqual(TileState.Ready, streamer.StateOf("dk65-03"));
            int rebases0 = FloatingOrigin.ShiftCount;

            boot.SetRouteSpawn(12f);
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(boot.StartRouteDriver("50"));

            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var ci = CultureInfo.InvariantCulture;
            // Preallocated rows: the test itself must not allocate in the measured frames (the GC column is the evidence).
            const int MaxRows = 20000;
            var rT = new float[MaxRows]; var rDt = new float[MaxRows]; var rGc = new long[MaxRows]; var rS3 = new int[MaxRows]; var rS4 = new int[MaxRows];
            var rX = new double[MaxRows]; var rY = new double[MaxRows]; var rV = new float[MaxRows]; var rR = new int[MaxRows];
            int rows = 0;
            var dts = new List<float>(MaxRows);
            float t0 = Time.time;
            bool appended = false, crossed = false;
            float readyMarginM = float.NaN;
            int gcFrames = 0; long gcMax = 0;
            int resets0 = boot.SafetyNet != null ? boot.SafetyNet.ResetCount : 0;
            Vector3 lastOffset = Vector3.zero;
            System.Action<Vector3> onMoved = o => lastOffset = o;
            FloatingOrigin.Moved += onMoved;
            Vector3 prevPos = body.transform.position;
            int prevShifts = FloatingOrigin.ShiftCount;
            float rebaseJumpM = -1f;
            while (Time.time - t0 < 180f)
            {
                yield return null;
                Vector3 p = body.transform.position;
                if (FloatingOrigin.ShiftCount != prevShifts)
                {
                    // Rendered pose change in the rebase frame minus the world offset minus the vehicle's own travel.
                    float travel = body.SpeedKmh / 3.6f * Time.deltaTime;
                    rebaseJumpM = Mathf.Max(rebaseJumpM, Mathf.Max(0f, ((p - prevPos) - lastOffset).magnitude - travel));
                    prevShifts = FloatingOrigin.ShiftCount;
                }
                prevPos = p;
                double x = streamer.AnchorX + p.x, y = streamer.AnchorY + p.z;
                var s04 = streamer.StateOf("dk65-04");
                if (float.IsNaN(readyMarginM) && s04 == TileState.Ready) readyMarginM = (float)(SeamY - y);
                if (!appended && s04 == TileState.Ready)
                {
                    var r04 = streamer.RouteOf("dk65-04");
                    Assert.IsNotNull(r04, "tile scene carries its start route");
                    boot.RouteDriver.AppendPath(r04.WorldPoints(), r04.speedLimitsKmh);
                    appended = true;
                }
                if (!crossed && y >= SeamY)
                {
                    crossed = true;
                    Assert.AreEqual(TileState.Ready, s04, "dk65-04 must be ready before the truck reaches the seam");
                    AssertSeamOpen(streamer);
                }
                long g = gc.LastValue;
                if (g > 0) { gcFrames++; if (g > gcMax) gcMax = g; }
                dts.Add(Time.unscaledDeltaTime * 1000f);
                if (rows < MaxRows)
                {
                    rT[rows] = Time.time - t0; rDt[rows] = Time.unscaledDeltaTime * 1000f; rGc[rows] = g;
                    rS3[rows] = (int)streamer.StateOf("dk65-03"); rS4[rows] = (int)s04; rX[rows] = x; rY[rows] = y; rV[rows] = body.SpeedKmh;
                    rR[rows] = boot.SafetyNet != null ? boot.SafetyNet.ResetCount - resets0 : -1;
                    rows++;
                }
                if (y >= SeamY + 300.0) break;
            }
            FloatingOrigin.Moved -= onMoved;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "artifacts", "streaming-0235"));
            Directory.CreateDirectory(dir);
            var csv = new StringBuilder("t_s,dt_ms,gc_bytes,state_03,state_04,x_epsg,y_epsg,speed_kmh,resets\n");
            for (int i = 0; i < rows; i++)
                csv.AppendFormat(ci, "{0:F3},{1:F2},{2},{3},{4},{5:F2},{6:F2},{7:F1},{8}\n", rT[i], rDt[i], rGc[i], rS3[i], rS4[i], rX[i], rY[i], rV[i], rR[i]);
            File.WriteAllText(Path.Combine(dir, "dk65-03-04-frames.csv"), csv.ToString());
            dts.Sort();
            float P(float q) => dts.Count > 0 ? dts[Mathf.Clamp(Mathf.CeilToInt(q * dts.Count) - 1, 0, dts.Count - 1)] : 0f;
            Debug.Log(string.Format(ci, "[STREAM-TEST] frames {0}: dt p50 {1:F1} / p95 {2:F1} / p99 {3:F1} / max {4:F1} ms; GC frames {5} (max {6} B); " +
                "dk65-04 ready {7:F0} m before the seam; load {8:F0} ms, activation {9:F0} ms, rebase {10:F2} ms, rebase jump {11:F3} m",
                dts.Count, P(0.5f), P(0.95f), P(0.99f), P(1f), gcFrames, gcMax, readyMarginM, streamer.LastLoadMs, streamer.LastActivationMs, streamer.LastRebaseMs, rebaseJumpM));

            Assert.IsTrue(crossed, "the truck reached the seam with dk65-04 within 180 s");
            Assert.Greater(readyMarginM, 0f, "ready before the seam");
            Vector3 pe = body.transform.position;
            Assert.GreaterOrEqual(streamer.AnchorY + pe.z, SeamY + 300.0 - 1.0, "300 m into dk65-04");
            if (boot.SafetyNet != null) Assert.AreEqual(resets0, boot.SafetyNet.ResetCount, "no safety-net reset across the seam");
            Assert.Greater(FloatingOrigin.ShiftCount, rebases0, "origin moved to dk65-04");
            Assert.Less(new Vector2(pe.x, pe.z).magnitude, 1500f, "truck near the new origin after the rebase");
            Assert.GreaterOrEqual(rebaseJumpM, 0f, "a rebase frame was observed");
            Assert.Less(rebaseJumpM, MaxRebaseJumpM, $"rendered vehicle pose jumped {rebaseJumpM:F3} m in the rebase frame");
        }

        static void AssertSeamOpen(WorldStreamer streamer)
        {
            // Closures of dk65-03 on its north side and of dk65-04 on its south side are disabled once both are Ready.
            foreach (var root in Object.FindObjectsByType<WorldRegionRoot>(FindObjectsSortMode.None))
            {
                var edge = root.transform.Find("WorldEdge");
                var b = root.GetComponent<WorldBoundary>();
                if (edge == null || b == null) continue;
                TileSide seam = root.regionId == "dk65-03" ? TileSide.N : root.regionId == "dk65-04" ? TileSide.S : TileSide.None;
                if (seam == TileSide.None) continue;
                foreach (Transform c in edge)
                {
                    if (!c.name.StartsWith("Closure_") || c.name.StartsWith("ClosureGroup_")) continue;
                    var side = EdgeSides.ClosureSide(c.localPosition.x, c.localPosition.z, c.localEulerAngles.y, b.minEN.x, b.minEN.y, b.maxEN.x, b.maxEN.y);
                    if (side == seam) Assert.IsFalse(c.gameObject.activeSelf, $"{root.regionId}/{c.name} still closes the seam");
                }
            }
        }
    }
}
