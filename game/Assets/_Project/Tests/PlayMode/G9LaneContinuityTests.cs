#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Game.Cameras;
using Game.Gameplay;
using Game.Rendering;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    // B-061 / ADR 0174. Evidence collection only. A path follower cannot judge the painted exit.
    public class G9LaneContinuityTests
    {
        const string Region = "bialystok-dojlidy";
        const string East = "bialystok-dojlidy-kolonia";
        static readonly string[] Runs = {
            "arrow-clear", "arrow-overcast", "west-clear", "west-overcast",
            "service-clear", "service-overcast", "edge280-clear", "edge280-overcast",
            "edge283-clear", "edge283-overcast"
        };

        // Local E/N. Targets from road_consistency_qa.json (d29f7d2be), seam estimates from ADR 0174.
        // Test-only steering guides from roads.graph.json. Lane offsets, corner rounding,
        // distances, speed, capture resolution and tolerances are WORKING_VALUE.
        static Vector2[] Guide(string id)
        {
            switch (id)
            {
                case "arrow": // 1540798842 left via 107761420
                    return new[] { P(-3,348), P(36,367), P(70.65f,385.14f), P(119,408),
                        P(125,413), P(125,418), P(120,420), P(90,405), P(55,388) };
                case "west": // 275237242 -> 275237234, opposite to route_start
                    return new[] { P(164,442), P(126,425), P(81.23f,403.78f), P(69,398), P(11,370) };
                case "service": // 275237227 -> 572484377
                    return new[] { P(374,440), P(411,427), P(452.15f,423.7f), P(459,423),
                        P(463,420), P(464,415), P(465,370) };
                case "edge280": return new[] { P(938,295), P(991,285), P(1024,280) };
                case "edge283": return new[] { P(938,298), P(991,288), P(1024,283) };
                default: throw new System.ArgumentException(id);
            }
        }

        static Vector2 P(float east, float north) => new Vector2(east, north);

        static void SetGuide(WorldRoute route, Vector2[] guide)
        {
            // Keep the imported route as a height hint. Spawn still requires real road collision.
            var points = new Vector3[guide.Length];
            var distances = new float[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                float best = float.PositiveInfinity;
                foreach (var sample in route.points)
                {
                    float d = (P(sample.x, sample.z) - guide[i]).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    points[i] = new Vector3(guide[i].x, sample.y, guide[i].y);
                }
                if (i > 0) distances[i] = distances[i - 1] + Vector2.Distance(guide[i - 1], guide[i]);
            }
            route.points = points;
            route.distances = distances;
            route.speedLimitsKmh = new float[points.Length];
        }

        [UnityTest, Explicit("B-061 requires imported High scenes, GPU and manual PNG review")]
        public IEnumerator CabPass([ValueSource(nameof(Runs))] string run)
        {
            string id = run.Split('-')[0];
            bool seam = id.StartsWith("edge");
            string scene = RegionScenes.ScenePathFor(Region, RegionScenes.HighTier);
            if (!File.Exists(scene) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Inconclusive("UNVERIFIED: missing High scene or GPU");
            if (seam && !Application.CanStreamedLevelBeLoaded(RegionScenes.TileSceneNameFor(East, RegionScenes.HighTier)))
                Assert.Inconclusive("UNVERIFIED: missing eastern High tile in build");

            var previous = WorldStreamer.EnabledOverride;
            string tier = QualityTiers.Current;
            try
            {
                WorldStreamer.EnabledOverride = seam;
                Assert.IsTrue(QualityTiers.Apply("High", false));
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;
                var boot = Object.FindAnyObjectByType<DrivingLabBootstrap>();
                Assert.IsNotNull(boot);
                Assert.IsNotNull(boot.vehicle);
                Assert.IsNotNull(boot.SafetyNet);
                Assert.AreEqual("High", QualityProfileApplier.Current.name);
                var lighting = Object.FindAnyObjectByType<EnvironmentLighting>();
                Assert.IsTrue(lighting.SetPreset(run.Split('-')[1]));
                var guide = Guide(id);
                SetGuide(boot.route, guide);
                Assert.IsTrue(boot.SetRouteSpawn(1f));
                for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
                var rig = boot.mainCamera.GetComponent<CameraRig>();
                rig.SetMode(CameraMode.Cab);
                Assert.IsTrue(boot.StartRouteDriver("15"));
                var stream = WorldStreamer.Active;
                if (seam) Assert.IsNotNull(stream);
                var output = Directory.CreateDirectory(Path.Combine(Application.dataPath, "../../artifacts",
                    "codex-g9-strzalki-s25", run, System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
                Debug.Log($"B-061 {output.FullName}");
                int resets = boot.SafetyNet.ResetCount;
                Vector2 Local()
                {
                    var p = boot.route.transform.InverseTransformPoint(boot.vehicle.transform.position);
                    return P(p.x, p.z);
                }
                Vector2 last = Local();
                Vector2 approach = (guide[2] - guide[1]).normalized;
                float deadline = Time.realtimeSinceStartup + 120f;
                bool appended = false;
                int shot = 0;
                float[] gates = { -25, -10, 0, 12 };
                string csv = Path.Combine(output.FullName, "cab.csv");
                File.WriteAllText(csv, "png,e,n,travel_deg_from_north,distance_m,neighbour_ready\n");
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    Assert.AreEqual(resets, boot.SafetyNet.ResetCount);
                    bool ready = seam && stream.StateOf(East) == TileState.Ready;
                    if (ready && !appended)
                    {
                        var next = stream.RouteOf(East);
                        Assert.IsNotNull(next);
                        boot.RouteDriver.AppendPath(next.WorldPoints(), next.speedLimitsKmh);
                        appended = true;
                    }
                    Vector2 pos = Local();
                    Vector2 delta = pos - last;
                    if (delta.magnitude < 0.3f) continue;
                    last = pos;
                    float distance = Vector2.Distance(pos, guide[2]);
                    float progress = Vector2.Dot(pos - guide[2], approach);
                    // After a turn the approach axis no longer measures forward travel.
                    bool reached = shot == 3 && (id == "arrow" || id == "service")
                        ? boot.RouteDriver.Progress >= boot.route.distances[id == "arrow" ? 6 : 5]
                        : progress >= gates[shot];
                    if (!reached) continue;
                    if (seam && !ready) Assert.Inconclusive("UNVERIFIED: neighbour not Ready at capture");
                    Assert.AreEqual(CameraMode.Cab, rig.mode);
                    float bearing = Mathf.Repeat(Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 360f);
                    string png = $"{run}-{shot}.png";
                    Capture(boot.mainCamera, Path.Combine(output.FullName, png));
                    File.AppendAllText(csv, System.FormattableString.Invariant(
                        $"{png},{pos.x:F2},{pos.y:F2},{bearing:F1},{distance:F2},{ready}\n"));
                    if (shot == 2) Assert.Less(distance, seam ? 1.5f : 3f, "Missed target lane");
                    if (++shot == gates.Length)
                        Assert.Inconclusive("UNVERIFIED: inspect continuation or contradiction in " + output.FullName);
                }
                Assert.Fail("Drive timed out: " + output.FullName);
            }
            finally
            {
                WorldStreamer.EnabledOverride = previous;
                QualityTiers.Apply(tier, false);
            }
        }

        static void Capture(Camera camera, string path)
        {
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1920, 1080, 24);
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(image);
            }
        }
    }
}
#endif
