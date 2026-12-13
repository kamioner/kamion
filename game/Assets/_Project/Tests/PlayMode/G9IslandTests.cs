#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Game.Controls;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    // B-020, ADR 0172 §10. Local EN in WorldC. Sampling windows, drive settings
    // and high-face threshold are WORKING_VALUE, not surveyed dimensions.
    public class G9IslandTests
    {
        static readonly Vector2 Centre = new(536.05f, -750f);
        static readonly Vector2 Axis = new(Mathf.Sin(27 * Mathf.Deg2Rad), Mathf.Cos(27 * Mathf.Deg2Rad));
        static readonly Vector2 Across = new(Axis.y, -Axis.x);
        static float Station(Vector2 p) => Vector2.Dot(p - Centre, Axis);
        static float Offset(Vector2 p) => Vector2.Dot(p - Centre, Across);
        static Vector2 EN(Vector3 p) => new(p.x, p.z);
        static Vector3 World(Vector2 p) => new(p.x, 0, p.y);

        readonly struct Face
        {
            public readonly Vector2 A, B;
            public readonly float H0, H1;
            public Face(Vector2 a, Vector2 b, float h0, float h1)
            { A = a; B = b; H0 = h0; H1 = h1; }

            public float LowDistance(Vector2 p)
            {
                const float low = .045f;
                if (Mathf.Min(H0, H1) > low) return float.PositiveInfinity;
                if (Mathf.Max(H0, H1) <= low) return Distance(p, out _);
                Vector2 split = Vector2.Lerp(A, B, (low - H0) / (H1 - H0));
                return Vector2.Distance(p, split);
            }

            public float Distance(Vector2 p, out float height)
            {
                float t = Mathf.Clamp01(Vector2.Dot(p - A, B - A) / (B - A).sqrMagnitude);
                height = Mathf.Lerp(H0, H1, t);
                return Vector2.Distance(p, Vector2.Lerp(A, B, t));
            }
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        // Clip the whole vertical kerb face in plan against the paint triangle.
        // A stripe can straddle the face without any vertex lying on it.
        static bool HighOverlap(Face face, Vector2[] triangle, out Vector2 hit)
        {
            hit = default;
            float area = Cross(triangle[1] - triangle[0], triangle[2] - triangle[0]);
            if (Mathf.Abs(area) < 1e-7f) return false;
            float lo = 0, hi = 1;
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = triangle[i], edge = triangle[(i + 1) % 3] - a;
                float u = Mathf.Sign(area) * Cross(edge, face.A - a);
                float v = Mathf.Sign(area) * Cross(edge, face.B - a);
                if (u < 0 && v < 0) return false;
                if (u < 0) lo = Mathf.Max(lo, u / (u - v));
                if (v < 0) hi = Mathf.Min(hi, u / (u - v));
            }
            if (lo > hi) return false;
            float t = face.H0 > face.H1 ? lo : hi;
            hit = Vector2.Lerp(face.A, face.B, t);
            // Island face includes 2 cm below road (gores.py), so low is 4 cm, full 15 cm.
            return Mathf.Lerp(face.H0, face.H1, t) >= .08f;
        }

        [Test]
        public void PaintCrossingFace_UsesHeightAtIntersection()
        {
            Vector2[] stripe = { new(-1, 0), new(1, 0), new(0, 1) };
            var a = new Vector2(0, -1);
            var b = new Vector2(0, 2);
            Assert.IsTrue(HighOverlap(new Face(a, b, .15f, .15f), stripe, out _));
            Assert.IsFalse(HighOverlap(new Face(a, b, .04f, .04f), stripe, out _));
            Assert.IsFalse(HighOverlap(new Face(a, new Vector2(0, 10), .04f, .15f), stripe, out _));
            Assert.IsFalse(HighOverlap(new Face(a, a + Vector2.right, .15f, .15f), stripe, out _));
        }

        readonly List<Face> faces = new();
        readonly List<Vector2[]> paint = new();

        readonly Dictionary<Vector2, float> paintY = new();

        // sbs-g3-a-cm92458760 (g3_poses.json index 42), absolute heights minus region anchor.
        // Normalized image coordinates from top left, independent of render resolution.
        string FramePoint(Vector2 p)
        {
            var eye = new Vector3(533.9f, 141.4541f - 131.14f, -737.1f);
            var target = new Vector3(562.319f, 142.6586f - 131.14f, -765.2231f);
            Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(target - eye)) *
                (World(p) + Vector3.up * paintY[p] - eye);
            if (local.z <= 0) return "za kamerą";
            float half = local.z * Mathf.Tan(41.26883f * .5f * Mathf.Deg2Rad);
            float x = .5f + local.x / (2 * half * 1280 / 720);
            float y = .5f - local.y / (2 * half);
            return $"cm92458760 xy=({x:F4}, {y:F4})" + (x < 0 || x > 1 || y < 0 || y > 1 ? " poza kadrem" : "");
        }

        void ReadGeometry()
        {
            faces.Clear();
            paint.Clear();
            paintY.Clear();
            var heights = new Dictionary<Vector2, float>();
            var segments = new HashSet<(Vector2, Vector2)>();
            foreach (string chunk in new[] { "6_6", "6_7" })
                Assert.IsNotNull(GameObject.Find("Chunk_" + chunk), "UNVERIFIED: brak C " + chunk);
            var window = new Bounds(World(Centre), new Vector3(32, 100, 32));
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!renderer.bounds.Intersects(window) || !renderer.TryGetComponent<MeshFilter>(out var filter)) continue;
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                var materials = renderer.sharedMaterials;
                for (int s = 0; s < Mathf.Min(materials.Length, mesh.subMeshCount); s++)
                {
                    if (!materials[s]) continue;
                    string id = materials[s].name;
                    bool kerb = id.Contains("curb_concrete");
                    if (!kerb && !id.Contains("marking_white") && !id.Contains("cycle_crossing_red")) continue;
                    // WorldMeshBake frees the readable CPU copy.
                    using var snapshot = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
                    var data = snapshot[0];
                    using var vertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                    using var indices = new NativeArray<int>(data.GetSubMesh(s).indexCount, Allocator.Temp);
                    data.GetVertices(vertices);
                    data.GetIndices(indices, s);
                    var v = new Vector3[3];
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        for (int k = 0; k < 3; k++) v[k] = filter.transform.TransformPoint(vertices[indices[i + k]]);
                        Vector2 mid = EN((v[0] + v[1] + v[2]) / 3);
                        if (Mathf.Abs(Station(mid)) > (kerb ? 9 : 5) || Mathf.Abs(Offset(mid)) > 12) continue;
                        if (!kerb)
                        {
                            foreach (var vertex in v) paintY[EN(vertex)] = vertex.y;
                            paint.Add(new[] { EN(v[0]), EN(v[1]), EN(v[2]) });
                            continue;
                        }
                        // Each of the two face triangles supplies one vertical edge.
                        for (int j = 0; j < 3; j++)
                        {
                            Vector2 a = EN(v[j]), b = EN(v[(j + 2) % 3]);
                            if (a != EN(v[(j + 1) % 3]) || a == b) continue;
                            float h = Mathf.Abs(v[j].y - v[(j + 1) % 3].y);
                            heights[a] = h;
                            segments.Add((a, b));
                        }
                    }
                }
            }
            foreach (var (a, b) in segments)
                if (heights.TryGetValue(b, out float h)) faces.Add(new Face(a, b, heights[a], h));
            Assert.IsNotEmpty(faces, "UNVERIFIED: brak pionowych lic krawężników EC");
        }

        static IEnumerator LoadEC()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameBootstrap.WorldCHighSceneName))
                Assert.Ignore("UNVERIFIED: wymagany import WorldC_High 6_6 i 6_7");
            yield return SceneManager.LoadSceneAsync(GameBootstrap.WorldCHighSceneName, LoadSceneMode.Single);
            yield return null;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator CrossingEnds_ClearHighKerbs()
        {
            yield return LoadEC();
            ReadGeometry();
            var errors = new List<string>();
            foreach (int side in new[] { -1, 1 })
            foreach (bool cycle in new[] { false, true })
            {
                string label = (side < 0 ? "W " : "E ") + (cycle ? "P-11" : "P-10");
                // Import batches by material and discards source IDs. Separate the two
                // adjacent bands by proximity to the two roads.graph.json transects.
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                Vector2 inner = default, outer = default;
                foreach (var tri in paint)
                {
                    Vector2 mid = (tri[0] + tri[1] + tri[2]) / 3;
                    if (side * Offset(mid) <= 0 || (Station(mid) < .9f) != cycle) continue;
                    foreach (var p in tri)
                    {
                        float d = side * Offset(p);
                        if (d < min) { min = d; inner = p; }
                        if (d > max) { max = d; outer = p; }
                    }
                    foreach (var face in faces)
                        if (HighOverlap(face, tri, out var hit))
                        {
                            errors.Add($"{label} farba na wysokim krawężniku EN {hit:F3}");
                            break;
                        }
                }
                if (max - min < 2)
                {
                    errors.Add($"{label} UNVERIFIED: brak pełnego pasa oznakowania");
                    continue;
                }
                foreach (var end in new[] { inner, outer })
                {
                    float gap = float.PositiveInfinity, height = 0, lowered = float.PositiveInfinity;
                    foreach (var face in faces)
                    {
                        float d = face.Distance(end, out float h);
                        if (d < gap) { gap = d; height = h; }
                        lowered = Mathf.Min(lowered, h <= .045f ? d : face.LowDistance(end));
                    }
                    Debug.Log($"EC {label} EN {end:F3} {FramePoint(end)} odstęp {gap:F3} m, lico {height:F3} m, do obniżenia {lowered:F3} m");
                    if (float.IsInfinity(lowered)) errors.Add($"{label} brak obniżenia");
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [UnityTest] public IEnumerator WestExit() => Drive(-1);
        [UnityTest] public IEnumerator EastEntry() => Drive(1);

        IEnumerator Drive(int side)
        {
            yield return LoadEC();
            ReadGeometry();
            var boot = Object.FindAnyObjectByType<DrivingLabBootstrap>();
            Assert.IsNotNull(boot);
            var body = boot.vehicle;
            Assert.IsNotNull(body);
            // One-way edges w177903961 / w177903962, in graph order, extended
            // beyond the test section so route-end braking starts after the refuge.
            var path = side < 0
                ? new[] { new Vector3(538.13f,0,-733.04f), new Vector3(532.45f,0,-745.07f),
                          new Vector3(531.13f,0,-748.29f), new Vector3(527.83f,0,-757.75f) }
                : new[] { new Vector3(535.79f,0,-761.96f), new Vector3(540.85f,0,-753.64f),
                          new Vector3(542.64f,0,-750.49f), new Vector3(548.70f,0,-739.15f) };
            var hits = Physics.RaycastAll(path[0] + Vector3.up * 40, Vector3.down,
                80, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var ground = System.Array.Find(hits, h => h.normal.y > .6f &&
                h.collider.TryGetComponent<GroundSurface>(out var surface) &&
                (surface.kind == SurfaceKind.DryAsphalt || surface.kind == SurfaceKind.WetAsphalt));
            Assert.IsNotNull(ground.collider, "EC brak asfaltu na starcie");
            for (int i = 0; i < path.Length; i++) path[i].y = ground.point.y;
            var driver = new PathFollowerDriverInput { TargetSpeedKmh = 15, StopDistance = 5 };
            driver.SetPath(path);
            driver.Enabled = true;
            var previous = Physics.simulationMode;
            bool enabled = boot.enabled;
            const float dt = .01f;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                boot.enabled = false;
                boot.SpawnAt(DrivingLabBootstrap.LabSpawn.Solo, ground.point, Quaternion.LookRotation(path[1] - path[0]));
                Physics.SyncTransforms();
                float[] gaps = { float.PositiveInfinity, float.PositiveInfinity };
                for (int step = 0; step < 2000; step++)
                {
                    var feedback = new VehicleFeedback { ForwardSpeed = (float)body.Model.SpeedForward,
                        Position = body.transform.position, Forward = body.transform.forward };
                    var intent = new DriverIntent();
                    driver.Sample(dt, feedback, ref intent);
                    var input = body.Input;
                    input.Selector = GearSelector.Drive;
                    input.ParkingBrake = input.ManualMode = false;
                    input.Throttle = intent.Throttle;
                    input.Brake = intent.Brake;
                    input.Steer = intent.Steer;
                    body.Input = input;
                    body.Tick(dt);
                    Physics.Simulate(dt);
                    foreach (var wheel in body.Model.Wheels)
                    {
                        if (!wheel.Contact) continue;
                        var p = new Vector2((float)wheel.ContactPoint.x, (float)wheel.ContactPoint.z);
                        float s = Station(p);
                        if (s < -3 || s > 4.5f) continue;
                        int band = s < .9f ? 1 : 0;
                        foreach (var face in faces)
                        {
                            float lateral = side * Offset((face.A + face.B) / 2);
                            if (lateral > 0 && lateral < 3)
                                gaps[band] = Mathf.Min(gaps[band], face.Distance(p, out _));
                        }
                    }
                    if (side * Station(EN(body.Body.position)) > 6) break;
                    if (step % 40 == 39) yield return null;
                }
                Assert.Greater(side * Station(EN(body.Body.position)), 6, "EC przejazd nieukończony");
                for (int i = 0; i < gaps.Length; i++)
                {
                    Assert.IsFalse(float.IsInfinity(gaps[i]), "EC brak pomiaru koła lub obrysu");
                    Debug.Log($"EC {(side < 0 ? "W" : "E")} P-{10+i} min. koło–azyl {gaps[i]:F3} m");
                }
            }
            finally
            {
                Physics.simulationMode = previous;
                boot.enabled = enabled;
            }
        }
    }
}
#endif
