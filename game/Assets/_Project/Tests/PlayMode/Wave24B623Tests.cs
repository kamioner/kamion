using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.PlayMode
{
    public class Wave24B623Tests
    {
        // WORKING_VALUE: synthetic profiles in cm, five distinct columns, no collapsed shoulders.
        const int Seed = 623;
        const int Width = 5;

        class Piece
        {
            public ulong Id;
            public int Index;
            public int Rows;
            public object Part;
            public string Key => $"{Id}/{Index}";
        }

        class Snapshot
        {
            public Vector3[] Vertices;
            public int[] Indices;
            public string Hash;
        }

        static Snapshot Capture(Type strip, Piece[] order, string label)
        {
            var parts = Array.CreateInstance(strip.GetNestedType("Part"), order.Length);
            for (int i = 0; i < order.Length; i++) parts.SetValue(order[i].Part, i);
            var root = new GameObject("B623");
            IDisposable instance = null;
            try
            {
                instance = (IDisposable)Activator.CreateInstance(strip, new object[] { parts });
                strip.GetMethod("Attach").Invoke(instance, new object[]
                    { root, Array.Empty<BoxCollider>(), Vector3.zero, 1f });
                var mesh = root.GetComponent<MeshCollider>().sharedMesh;
                Assert.IsTrue(mesh);
                var hash = (byte[])strip.GetMethod("BufferHash").Invoke(instance, null);
                var result = new Snapshot
                {
                    Vertices = mesh.vertices, Indices = mesh.triangles,
                    Hash = BitConverter.ToString(hash).Replace("-", "")
                };
                Debug.Log($"B623 {label} order={string.Join(",", order.Select(p => p.Key))} " +
                          $"BufferHash={result.Hash} V={result.Vertices.Length} I={result.Indices.Length}");
                return result;
            }
            finally
            {
                try { instance?.Dispose(); }
                finally { UnityEngine.Object.Destroy(root); }
            }
        }

        static string First<T>(string buffer, T[] a, T[] b, List<string> owners) where T : struct
        {
            for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                if (i < a.Length && i < b.Length && a[i].Equals(b[i])) continue;
                string Format(T[] values) => i >= values.Length ? "missing" :
                    values[i] is Vector3 v ? FormattableString.Invariant($"({v.x:R},{v.y:R},{v.z:R})") :
                    values[i].ToString();
                string key = i < owners.Count ? owners[i] : "outside";
                return $"{buffer}[{i}] part={key} {Format(a)} -> {Format(b)}";
            }
            return null;
        }

        [Test]
        public void DeliveryOrderPreservesContactAndHeightChangeIsLocated()
        {
            var strip = Type.GetType("TileLab.ContactStrip, TileLab", true);
            var point = strip.GetNestedType("Point");
            var part = strip.GetNestedType("Part");
            Piece Make(ulong id, int index, int rows, bool edited = false)
            {
                var points = Array.CreateInstance(point, Width * rows);
                for (int i = 0; i < points.Length; i++)
                {
                    int east = (int)id * 1000 + i % Width * 100;
                    int up = 100 + (edited && i == 7 ? 25 : 0);
                    int north = index * 1000 + i / Width * 200;
                    points.SetValue(Activator.CreateInstance(point, east, up, north), i);
                }
                return new Piece { Id = id, Index = index, Rows = rows,
                    Part = Activator.CreateInstance(part, id, index, points) };
            }

            var source = new[] { Make(8, 2, 2), Make(3, 0, 2), Make(8, 1, 3), Make(8, 0, 4), Make(12, 0, 3) };
            var vertices = new List<string>();
            var indices = new List<string>();
            Debug.Log($"B623 WORKING_VALUE seed={Seed}");
            foreach (var p in source.OrderBy(p => p.Id).ThenBy(p => p.Index))
            {
                int v = vertices.Count, t = indices.Count;
                vertices.AddRange(Enumerable.Repeat(p.Key, Width * p.Rows));
                indices.AddRange(Enumerable.Repeat(p.Key, (p.Rows - 1) * (Width - 1) * 6));
                Debug.Log($"B623 {p.Key} V=[{v},{vertices.Count}) I=[{t},{indices.Count})");
            }

            var baseline = Capture(strip, source, "base");
            Assert.AreEqual(vertices.Count, baseline.Vertices.Length);
            Assert.AreEqual(indices.Count, baseline.Indices.Length);
            string Difference(Snapshot other) =>
                First("vertices", baseline.Vertices, other.Vertices, vertices) ??
                First("triangles", baseline.Indices, other.Indices, indices);

            void Check(Piece[] order, string label)
            {
                var other = Capture(strip, order, label);
                var diff = Difference(other);
                Debug.Log($"B623 {label} first={diff ?? "none"}");
                Assert.IsNull(diff, label);
                Assert.AreEqual(baseline.Hash, other.Hash, label);
            }

            var reverse = source.Reverse().ToArray();
            Check(reverse, "reverse");
            var shuffled = source.ToArray();
            var rng = new System.Random(Seed);
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            Assert.IsFalse(shuffled.SequenceEqual(source) || shuffled.SequenceEqual(reverse));
            Check(shuffled, "shuffle");

            var copy = source.ToArray();
            copy[2] = Make(8, 1, 3, true);
            var changed = Capture(strip, copy, "height");
            var first = Difference(changed);
            Debug.Log($"B623 height first={first}");
            // 2 + 4 rows precede part 8/1. Local point 7 is the crown of its second row.
            Assert.AreEqual("vertices[37] part=8/1 (82,1,12) -> (82,1.25,12)", first);
            Assert.AreNotEqual(baseline.Hash, changed.Hash);
            CollectionAssert.AreEqual(baseline.Indices, changed.Indices);
            changed.Vertices[37] = baseline.Vertices[37];
            Assert.IsNull(Difference(changed));
        }
    }
}
