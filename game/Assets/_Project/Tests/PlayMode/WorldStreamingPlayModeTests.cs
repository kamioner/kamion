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

        [UnityTest, Timeout(60000)]
        public IEnumerator DestroyWhileNeighbourWaits_ReleasesQueue(
            [Values(false, true)] bool atActivationGate)
        {
            if (!Application.CanStreamedLevelBeLoaded(BootScene))
                Assert.Ignore("Boot is required for the queue regression");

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

            // Use a scene present in a clean checkout to exercise Unity's real async queue.
            var tiles = (System.Array)typeof(WorldStreamer).GetField("m_Tiles", PrivateInstance).GetValue(streamer);
            object tile = tiles.GetValue(1);
            tile.GetType().GetField("sceneName").SetValue(tile, BootScene);
            streamer.Policy.SetState(1, TileState.Loading);
            int sceneCount = SceneManager.sceneCount;
            int bootScenesBefore = LoadedScenesNamed(BootScene);
            typeof(WorldStreamer).GetMethod("StartLoad", PrivateInstance).Invoke(streamer, new[] { tile });
            var oldLoad = (AsyncOperation)tile.GetType().GetField("op").GetValue(tile);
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
                deadline = Time.realtimeSinceStartup + 5f; // WORKING_VALUE, bounded observation of the stalled queue.
                while ((!probe.isDone || LoadedScenesNamed(BootScene) != bootScenesBefore)
                       && Time.realtimeSinceStartup < deadline) yield return null;
                queueAdvanced = probe.isDone;
                int remainingScenes = LoadedScenesNamed(BootScene) - bootScenesBefore;
                Debug.Log($"[STREAM-RETURN-TEST] destroyed at progress={exitProgress:F2}, gate opened={gateOpened}, " +
                    $"queue advanced={queueAdvanced}, leftover scenes={remainingScenes}, late callbacks={lateCallbacks}");
                if (queueAdvanced) Assert.AreEqual(0, remainingScenes);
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
            Assert.IsTrue(gateOpened, "destroying the owner must open the activation gate without a synchronous scene load");
            Assert.IsTrue(queueAdvanced, "the next Unity operation completed");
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
