using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Wave24
{
    public class Wave24B618Tests
    {
        // WORKING_VALUE: synthetic quarter circle, dimensions in metres.
        const int Segments = 16, Width = 5;
        const float Radius = 48f, Bank = 0.06f;
        static readonly float[] Offsets = { -4.5f, -3.5f, 0f, 3.5f, 4.5f };

        static float Angle(float station, int direction) =>
            (direction > 0 ? station : Segments - station) * Mathf.PI / (2 * Segments);

        static IDisposable Build(Type strip, int direction)
        {
            var point = strip.GetNestedType("Point");
            var part = strip.GetNestedType("Part");
            Assert.NotNull(point);
            Assert.NotNull(part);
            var rows = Array.CreateInstance(point, (Segments + 1) * Width);
            for (int s = 0; s <= Segments; s++)
            {
                float angle = Angle(s, direction);
                for (int col = 0; col < Width; col++)
                {
                    float x = direction * Offsets[col];
                    float height = Bank * x - (Mathf.Abs(x) > 3.5f ? 0.1f : 0f);
                    float r = Radius - x;
                    rows.SetValue(Activator.CreateInstance(point,
                        Mathf.RoundToInt(100 * (Radius - r * Mathf.Cos(angle))),
                        Mathf.RoundToInt(100 * height),
                        Mathf.RoundToInt(100 * r * Mathf.Sin(angle))), s * Width + col);
                }
            }
            var parts = Array.CreateInstance(part, 1);
            parts.SetValue(Activator.CreateInstance(part, 618UL, 0, rows), 0);
            return (IDisposable)Activator.CreateInstance(strip, new object[] { parts });
        }

        static string Classify(Vector3 normal, Vector3 up, out string dot)
        {
            dot = "";
            if (normal.sqrMagnitude == 0f) return "degenerate";
            float value = Vector3.Dot(normal.normalized, up);
            dot = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            return value < 0 ? "inverted" : value > 0 ? "ok" : "perpendicular";
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void CheckCurve(int direction)
        {
            var type = Type.GetType("TileLab.ContactStrip, TileLab", true);
            var root = new GameObject("B618");
            IDisposable strip = null;
            try
            {
                strip = Build(type, direction);
                var attach = type.GetMethod("Attach");
                Assert.NotNull(attach);
                attach.Invoke(strip, new object[] { root, Array.Empty<BoxCollider>(), Vector3.zero, Radius });
                var mesh = root.GetComponent<MeshCollider>().sharedMesh;
                Assert.NotNull(mesh);
                var vertices = mesh.vertices;
                var source = mesh.triangles;
                Assert.AreEqual((Segments + 1) * Width, vertices.Length);
                Assert.AreEqual(Segments * 8 * 3, source.Length);

                var directory = Directory.CreateDirectory(Path.Combine(Application.dataPath,
                    "..", "..", "artifacts", "g24-normalne-s25"));
                using var csv = File.CreateText(Path.Combine(directory.FullName, $"curve_{direction}.csv"));
                csv.WriteLine("part,segment,triangle,dot,classification,scenario,direction");
                var road = new List<int>();
                for (int t = 0; t < source.Length / 3; t++)
                {
                    // Outer columns belong exclusively to shoulders.
                    int i = 3 * t;
                    if (IsRoad(source[i]) && IsRoad(source[i+1]) && IsRoad(source[i+2])) road.Add(t);
                }
                Assert.AreEqual(Segments * 4, road.Count);
                int target = road[road.Count / 2];
                int k = target * 3;
                foreach (string scenario in new[] { "original", "swap", "collapse" })
                {
                    var indices = (int[])source.Clone();
                    if (scenario == "swap") (indices[k], indices[k+1]) = (indices[k+1], indices[k]);
                    if (scenario == "collapse") indices[k+1] = indices[k];
                    var errors = new List<string>();
                    var counts = new int[Segments];
                    foreach (int t in road)
                    {
                        int a = indices[t*3], b = indices[t*3+1], c = indices[t*3+2];
                        int segment = Math.Min(a, Math.Min(b, c)) / Width;
                        counts[segment]++;
                        // Analytic normal at mid-station, independent of mesh vertices and winding.
                        float angle = Angle(segment + 0.5f, direction);
                        var up = new Vector3(-Bank * Mathf.Cos(angle), 1f, Bank * Mathf.Sin(angle)).normalized;
                        var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                        string result = Classify(cross, up, out string dot);
                        csv.WriteLine($"618/0,{segment},{t},{dot},{result},{scenario},{direction}");
                        if (result != "ok") errors.Add($"{t} {result}");
                    }
                    Assert.That(counts, Is.All.EqualTo(4));
                    string[] expected = scenario == "original" ? Array.Empty<string>() :
                        new[] { target + (scenario == "swap" ? " inverted" : " degenerate") };
                    CollectionAssert.AreEqual(expected, errors, scenario);
                }
            }
            finally
            {
                try { strip?.Dispose(); }
                finally { UnityEngine.Object.Destroy(root); }
            }
        }

        static bool IsRoad(int index) => index % Width >= 1 && index % Width <= 3;
    }
}
