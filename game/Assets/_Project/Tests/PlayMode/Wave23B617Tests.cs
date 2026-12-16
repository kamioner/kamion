using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using static System.FormattableString;

namespace Game.Tests.PlayMode
{
    public class Wave23B617Tests
    {
        // B-617, ADR 0546. All synthetic dimensions and sampling choices are WORKING_VALUE.
        const int Length = 50;
        const int LiftRow = 32;
        // E,N are exact. Linear interpolation preserves the half-centimetre bound on U.
        // WORKING_VALUE: allow 32 float rounding units at the local 64 m scale for raycasts.
        const double NumericMm = 32 * 64 * 1000.0 / (1 << 23);
        static readonly int[] Columns = { -4, -3, 0, 3, 4 };
        static readonly (string name, float offset)[] Axles =
        {
            ("tractor1", 0), ("tractor2", 4), ("trailer1", 11),
            ("trailer2", 12.5f), ("trailer3", 14)
        };

        static double Height(int x, int z, bool flat) =>
            flat ? 1 : 1.002 + 0.037 * z - (x < 0 ? 0.021 : 0.026) * Math.Abs(x);

        // Independent metre mesh: only the carriageway, two planar halves over the entire run.
        static void BuildReference(Mesh mesh, bool flat)
        {
            Vector3 Vertex(int x, int z) => new Vector3(x, (float)Height(x, z, flat), z);
            mesh.vertices = new[]
            {
                Vertex(-3, 0), Vertex(0, 0), Vertex(3, 0),
                Vertex(-3, Length), Vertex(0, Length), Vertex(3, Length)
            };
            mesh.triangles = new[] { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 };
        }

        static IDisposable BuildStrip(bool flat, bool raised, int end)
        {
            var type = Type.GetType("TileLab.ContactStrip, TileLab", throwOnError: true);
            var point = type.GetNestedType("Point");
            var part = type.GetNestedType("Part");
            var rows = Array.CreateInstance(point, (end + 1) * Columns.Length);
            int i = 0;
            for (int z = 0; z <= end; z++)
            foreach (int x in Columns)
            {
                int cm = (int)Math.Round(Height(x, z, flat) * 100, MidpointRounding.ToEven);
                if (raised && z == LiftRow) cm += 4;
                rows.SetValue(Activator.CreateInstance(point, x * 100, cm, z * 100), i++);
            }
            var parts = Array.CreateInstance(part, 1);
            parts.SetValue(Activator.CreateInstance(part, 1UL, 0, rows), 0);
            return (IDisposable)Activator.CreateInstance(type, new object[] { parts });
        }

        [TestCase("flat")]
        [TestCase("grade")]
        [TestCase("raised")]
        [TestCase("short")]
        public void CompareAxleSupport(string scenario)
        {
            bool flat = scenario == "flat", raised = scenario == "raised", shortened = scenario == "short";
            double tolerance = NumericMm + (flat ? 0 : 5);
            var scene = new GameObject("B617 reference");
            var root = new GameObject("B617 KTL");
            var mesh = new Mesh();
            try
            {
                BuildReference(mesh, flat);
                var reference = scene.AddComponent<MeshCollider>();
                reference.sharedMesh = mesh;
                using var strip = BuildStrip(flat, raised, shortened ? 47 : Length);
                strip.GetType().GetMethod("Attach").Invoke(strip,
                    new object[] { root, Array.Empty<BoxCollider>(), Vector3.zero, (float)Length });
                var ktl = root.GetComponent<MeshCollider>();
                Assert.IsNotNull(ktl);
                Physics.SyncTransforms();

                string dir = Path.Combine(Application.dataPath, "..", "..", "artifacts", "g23-osie-s25");
                Directory.CreateDirectory(dir);
                int misses = 0, compared = 0, exceed = 0;
                double max = -1;
                string first = null, peak = null, firstMiss = null;
                using (var csv = new StreamWriter(Path.Combine(dir, scenario + ".csv")))
                {
                    csv.WriteLine("front_m,station_m,axle,side,scene_mm,ktl_mm,ktl_minus_scene_mm,status");
                    for (int step = 64; step <= 192; step++)
                    foreach (var axle in Axles)
                    foreach (int side in new[] { -1, 1 })
                    {
                        float front = step / 4f, z = front - axle.offset;
                        var ray = new Ray(new Vector3(side, 8, z), Vector3.down);
                        bool a = reference.Raycast(ray, out var ha, 10);
                        bool b = ktl.Raycast(ray, out var hb, 10);
                        string key = Invariant($"{front},{z},{axle.name},{(side < 0 ? "L" : "R")}");
                        double y = ha.point.y * 1000.0, u = hb.point.y * 1000.0;
                        if (!a || !b)
                        {
                            string missing = a ? "miss_ktl" : b ? "miss_scene" : "miss_both";
                            firstMiss ??= key + "," + missing;
                            misses++;
                            csv.WriteLine(Invariant($"{key},{(a ? (double?)y : null):F6},{(b ? (double?)u : null):F6},,{missing}"));
                            continue;
                        }
                        compared++;
                        double delta = u - y;
                        bool over = Math.Abs(delta) > tolerance;
                        if (over)
                        {
                            first ??= key;
                            exceed++;
                        }
                        if (Math.Abs(delta) > max)
                        {
                            max = Math.Abs(delta);
                            peak = key;
                        }
                        csv.WriteLine(Invariant($"{key},{y:F6},{u:F6},{delta:F6},{(over ? "over" : "ok")}"));
                    }
                }
                string summary = Invariant($"WORKING_VALUE {scenario} pairs={compared} tolerance_mm={tolerance:F6} max_abs_mm={max:F6} at={peak} over={exceed} first={first ?? "-"} misses={misses} first_miss={firstMiss ?? "-"}");
                File.WriteAllText(Path.Combine(dir, scenario + ".txt"), summary);
                Debug.Log(summary);
                Assert.AreEqual(129 * Axles.Length * 2, compared + misses, summary);
                Assert.AreEqual(shortened ? 8 : 0, misses, summary);
                if (shortened) Assert.AreEqual("47.25,47.25,tractor1,L,miss_ktl", firstMiss);
                if (raised)
                {
                    Assert.AreEqual("31.25,31.25,tractor1,L", first, summary);
                    Assert.AreEqual(7 * Axles.Length * 2, exceed, summary);
                    Assert.That(max, Is.EqualTo(40).Within(tolerance), summary);
                }
                else Assert.AreEqual(0, exceed, summary);
            }
            finally
            {
                UnityEngine.Object.Destroy(scene);
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(mesh);
            }
        }
    }
}
