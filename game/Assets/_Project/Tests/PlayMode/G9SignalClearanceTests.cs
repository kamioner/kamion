using System.Collections;
using System.Collections.Generic;
using Game.Gameplay;
using Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class G9SignalClearanceTests
    {
        const float Required = 5.50f; // ADR 0162, B-008
        // WORKING_VALUE: static combination envelope and sampling interval, metres.
        const float Height = 4f, HalfWidth = 1.275f, Step = .05f;

        sealed class Probe
        {
            float minimum = float.PositiveInfinity;
            string worst;
            int samples;

            public void Record(string id, string lane, float bottom, float road)
            {
                float clearance = bottom - road;
                samples++;
                if (clearance >= minimum) return;
                minimum = clearance;
                worst = $"object={id} lane={lane}";
            }

            public void Check()
            {
                if (samples == 0)
                    Assert.Inconclusive("UNVERIFIED B-008: brak kotwic nad pasem lub danych jezdni.");
                string result = System.FormattableString.Invariant(
                    $"B-008 min={minimum:F4} m roofMargin={minimum - Height:F4} m {worst} samples={samples}");
                Debug.Log(result);
                Assert.That(minimum, Is.GreaterThanOrEqualTo(Required), result);
            }
        }

        [Test]
        public void LoweredArmFailsOnRaisedRoad()
        {
            // Synthetic fixture, WORKING_VALUE. Same world Y, locally higher asphalt.
            var probe = new Probe();
            probe.Record("mast/1", "A", 15.5f, 10f);
            probe.Check();
            probe.Record("mast/1", "B", 15.5f, 10.1f);
            probe.Record("mast/2", "B", 15.25f, 10.1f);
            probe.Record("mast/3", "C", 16f, 10f);
            var error = Assert.Throws<AssertionException>(() => probe.Check());
            StringAssert.Contains("object=mast/2 lane=B", error.Message);
        }

        [Test]
        public void MissingAnchorsAreInconclusive()
        {
            Assert.Throws<InconclusiveException>(() => new Probe().Check());
        }

#if UNITY_EDITOR
        // WorldRoute is the imported lane path. Restrict the sweep to its finite segments.
        static void Sample(Probe probe, string id, WorldRoute route, Vector3[] path, Vector3 p)
        {
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 d = path[i] - path[i - 1];
                d.y = 0;
                if (d.sqrMagnitude == 0) continue;
                if (p.x < Mathf.Min(path[i].x, path[i - 1].x) - HalfWidth || p.x > Mathf.Max(path[i].x, path[i - 1].x) + HalfWidth) continue;
                float t = Mathf.Clamp01(Vector3.Dot(p - path[i - 1], d) / d.sqrMagnitude);
                Vector3 centre = Vector3.Lerp(path[i - 1], path[i], t);
                Vector3 delta = p - centre;
                if (delta.x * delta.x + delta.z * delta.z > HalfWidth * HalfWidth) continue;

                // Cast from the route level, even when a faulty arm is below the roof.
                Vector3 origin = new Vector3(p.x, centre.y + RouteGround.WindowM, p.z);
                float road = float.NegativeInfinity;
                foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 2 * RouteGround.WindowM,
                             Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (hit.collider is MeshCollider && hit.collider.name == "col_asphalt")
                        road = Mathf.Max(road, hit.point.y);
                if (float.IsNegativeInfinity(road)) continue;
                probe.Record(id, $"{route.routeId}/segment-{i - 1}", p.y, road);
                return;
            }
        }

        // LOD0 is uploaded without a CPU copy. The mast collider only covers the post.
        static IEnumerable<Vector3> Arm(Mesh mesh)
        {
            var points = new List<Vector3>();
            using (var snapshot = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh))
            using (var vertices = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp))
            {
                var data = snapshot[0];
                data.GetVertices(vertices);
                for (int s = 0; s < data.subMeshCount; s++)
                {
                    using (var indices = new Unity.Collections.NativeArray<int>(data.GetSubMesh(s).indexCount,
                               Unity.Collections.Allocator.Temp))
                    {
                        data.GetIndices(indices, s);
                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                            // Only the upright spans more than the bend radius (streetscape/props.py).
                            if (Mathf.Max(a.y, b.y, c.y) - Mathf.Min(a.y, b.y, c.y) > 1.5f) continue;
                            Edge(a, b);
                            Edge(b, c);
                            Edge(c, a);
                        }
                    }
                }
            }
            return points;

            void Edge(Vector3 a, Vector3 b)
            {
                int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / Step));
                for (int j = 0; j <= count; j++)
                    points.Add(Vector3.Lerp(a, b, (float)j / count));
            }
        }

        static IEnumerable<Vector3> Head(Bounds bounds)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / Step));
            int nz = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / Step));
            for (int x = 0; x <= nx; x++)
                for (int z = 0; z <= nz; z++)
                    yield return bounds.min + new Vector3(bounds.size.x * x / nx, 0, bounds.size.z * z / nz);
        }

        static bool NearPath(Vector3[] path, Vector3 centre, float reach)
        {
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], b = path[i];
                if (centre.x >= Mathf.Min(a.x, b.x) - reach && centre.x <= Mathf.Max(a.x, b.x) + reach &&
                    centre.z >= Mathf.Min(a.z, b.z) - reach && centre.z <= Mathf.Max(a.z, b.z) + reach)
                    return true;
            }
            return false;
        }

        Scene loadedWorld;

        [UnityTearDown]
        public IEnumerator UnloadWorld()
        {
            if (loadedWorld.IsValid() && loadedWorld.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loadedWorld);
        }

        [UnityTest]
        public IEnumerator WorldC_LaneClearance()
        {
            const string scenePath = "Assets/_Generated/World/bialystok-industrial-c/WorldC.unity";
            if (!System.IO.File.Exists(scenePath))
                Assert.Inconclusive("UNVERIFIED B-008: brak importu WorldC.");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            loadedWorld = SceneManager.GetSceneByPath(scenePath);
            Assert.IsTrue(loadedWorld.isLoaded);
            yield return null;
            yield return null;
            Physics.SyncTransforms();
            var routes = Object.FindObjectsByType<WorldRoute>(FindObjectsSortMode.None);
            var probe = new Probe();
            var cache = new Dictionary<Mesh, IEnumerable<Vector3>>();
            foreach (var route in routes)
            {
                if (route.gameObject.scene != loadedWorld) continue;
                var path = route.WorldPoints();
                foreach (var world in Object.FindObjectsByType<WorldInstances>(FindObjectsSortMode.None))
                {
                    if (world.gameObject.scene != loadedWorld) continue;
                    var set = world.set;
                    if (!set) continue;
                    foreach (var run in set.runs)
                    {
                        var proto = set.prototypes[run.prototype];
                        string name = proto.name;
                        bool mast = name == "signal_mast" || name == "signal_mast_9m";
                        if (!mast && !(name.StartsWith("signal_head") && !name.StartsWith("signal_head_side"))) continue;
                        if (proto.lods.Length == 0 || !proto.lods[0])
                            Assert.Inconclusive("UNVERIFIED B-008: brak LOD0 " + name);
                        Mesh mesh = proto.lods[0];
                        if (!cache.TryGetValue(mesh, out var samples))
                            cache[mesh] = samples = mast ? Arm(mesh) : Head(mesh.bounds);
                        for (int i = run.start; i < run.start + run.count; i++)
                        {
                            Matrix4x4 matrix = world.transform.localToWorldMatrix * set.LocalMatrix(i);
                            Vector3 centre = matrix.MultiplyPoint3x4(mesh.bounds.center);
                            float reach = HalfWidth + mesh.bounds.extents.magnitude * matrix.lossyScale.magnitude;
                            if (!NearPath(path, centre, reach)) continue;
                            string id = $"{set.name}/{name}/{i}";
                            foreach (var local in samples)
                                Sample(probe, id, route, path, matrix.MultiplyPoint3x4(local));
                        }
                    }
                }
            }
            probe.Check();
        }
#endif
    }
}
