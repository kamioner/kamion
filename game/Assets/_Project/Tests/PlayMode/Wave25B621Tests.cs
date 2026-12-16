using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;

namespace Game.Tests
{
    // B-621. All dimensions, sampling and route coordinates are synthetic WORKING_VALUE (metres).
    public class Wave25B621Tests
    {
        const float Height = 6f;
        const int Side = 5;
        const int Count = Side * Side;
        const int Centre = Count / 2;

        static Vector2[] Footprint(float nearX) => new[]
        {
            new Vector2(nearX, 8), new Vector2(8, 8),
            new Vector2(8, 12), new Vector2(nearX, 12)
        };

        // Independent solid reference. The eye is always outside the box.
        static Func<Vector3, Vector3, bool> Solid(Vector2[] outline)
        {
            var box = new Bounds();
            box.SetMinMax(new Vector3(outline[0].x, 0, outline[0].y),
                          new Vector3(outline[2].x, Height, outline[2].y));
            return (eye, target) => box.IntersectRay(new Ray(eye, target-eye), out float distance)
                                    && distance < Vector3.Distance(eye, target);
        }

        // Two-sided Möller–Trumbore. Unnormalised direction makes t a segment fraction.
        readonly struct Wall
        {
            readonly Vector3 a, ab, ac;

            public Wall(Vector3 a, Vector3 b, Vector3 c)
            {
                this.a = a;
                ab = b-a;
                ac = c-a;
            }

            public bool Blocks(Vector3 eye, Vector3 direction)
            {
                var p = Vector3.Cross(direction, ac);
                float det = Vector3.Dot(ab, p);
                if (Mathf.Abs(det) < 1e-6f) return false;
                var offset = eye-a;
                var q = Vector3.Cross(offset, ab);
                float u = Vector3.Dot(offset, p) / det;
                float v = Vector3.Dot(direction, q) / det;
                float t = Vector3.Dot(ac, q) / det;
                return u >= -1e-6f && v >= -1e-6f && u+v <= 1.000001f && t > 0 && t < 1;
            }
        }

        // PlayMode has no asmdef reference to TileLab or Unity.Collections.NativeList.
        static Func<Vector3, Vector3, bool> Rebuild(Vector2[] outline)
        {
            var type = Type.GetType("TileLab.BuildingJobs, TileLab", throwOnError: true);
            object job = Activator.CreateInstance(type);
            var owned = new Stack<IDisposable>();
            var walls = new List<Wall>();

            object Allocate(string name, int length, bool list = false)
            {
                var field = type.GetField(name);
                var container = field.FieldType;
                object data;
                if (list)
                {
                    var handle = container.Assembly.GetType("Unity.Collections.AllocatorManager+AllocatorHandle", true);
                    var convert = handle.GetMethod("op_Implicit", new[] { typeof(Allocator) });
                    var temp = convert.Invoke(null, new object[] { Allocator.Temp });
                    data = Activator.CreateInstance(container, length, temp);
                }
                else
                    data = Activator.CreateInstance(container, length, Allocator.Temp, NativeArrayOptions.ClearMemory);
                owned.Push((IDisposable)data);
                field.SetValue(job, data);
                return data;
            }

            void SetRecord(string name, params (string key, object value)[] fields)
            {
                object data = Allocate(name, 1);
                var item = data.GetType().GetProperty("Item");
                var record = Activator.CreateInstance(item.PropertyType);
                foreach (var (key, value) in fields)
                    item.PropertyType.GetField(key).SetValue(record, value);
                item.SetValue(data, record, new object[] { 0 });
            }

            try
            {
                SetRecord("Houses", ("RingCount", 1), ("Eave", Height), ("Ridge", Height), ("Roof", 1));
                SetRecord("Rings", ("Count", outline.Length));
                var points = (NativeArray<Vector2>)Allocate("Points", outline.Length);
                var rows = (NativeArray<int>)Allocate("FirstRow", outline.Length);
                for (int i = 0; i < outline.Length; ++i)
                {
                    points[i] = outline[i];
                    rows[i] = -1;
                }
                Allocate("Rows", 0);
                Allocate("Openings", 0);
                Allocate("Cuts", outline.Length, true);
                Allocate("Hits", outline.Length, true);
                var vertices = Allocate("Vertices", 24, true);
                var triangles = Allocate("Triangles", 12, true);
                type.GetMethod("Execute").Invoke(job, null);

                var faces = triangles.GetType().GetProperty("Item");
                var verts = vertices.GetType().GetProperty("Item");
                int length = (int)triangles.GetType().GetProperty("Length").GetValue(triangles);
                for (int i = 0; i < length; ++i)
                {
                    object face = faces.GetValue(triangles, new object[] { i });
                    int Field(string key) => (int)faces.PropertyType.GetField(key).GetValue(face);
                    Vector3 Position(string key) => (Vector3)verts.PropertyType.GetField("Position")
                        .GetValue(verts.GetValue(vertices, new object[] { Field(key) }));
                    if (Field("Material") == 0)
                        walls.Add(new Wall(Position("A"), Position("B"), Position("C")));
                }
                Assert.That(walls.Count, Is.EqualTo(8));
            }
            finally
            {
                while (owned.Count > 0) owned.Pop().Dispose();
            }
            return (eye, target) => walls.Exists(w => w.Blocks(eye, target-eye));
        }

        // A missing sample has no mask. A measured zero means complete occlusion.
        static uint? Sample(Vector3? eye, Func<Vector3, Vector3, bool> blocked)
        {
            if (!eye.HasValue) return null;
            uint mask = 0;
            for (int i = 0; i < Count; ++i)
            {
                var target = new Vector3(6.03f + (i % Side - Side/2)*0.2f,
                                         2.5f + (i / Side - Side/2)*0.2f, 18);
                if (!blocked(eye.Value, target)) mask |= 1u << i;
            }
            return mask;
        }

        static int Visible(uint mask)
        {
            int n = 0;
            for (; mask != 0; mask >>= 1) n += (int)(mask & 1);
            return n;
        }

        [Test]
        public void MissingEyeIsDistinctFromOccludedSign()
        {
            var solid = Solid(Footprint(3));
            Assert.That(Sample(null, solid), Is.Null);
            Assert.That(Sample(new Vector3(0, 2, -10), solid), Is.EqualTo(0u));
        }

        [Test]
        public void SameFootprintMatchesAndProjectingCornerDelaysSign()
        {
            var original = Footprint(3);
            var extended = Footprint(2.5f);
            var models = new[] { Solid(original), Rebuild(original), Rebuild(extended), Solid(extended) };
            var first = new float?[models.Length];
            var centre = new float?[models.Length];
            var masks = new uint[models.Length];
            var csv = new StringBuilder("B621 WORKING_VALUE\ns_m,solid,ktl,ktl_extended,solid_extended,centre_solid,centre_ktl,centre_ktl_extended,centre_solid_extended\n");
            bool partial = false;
            const uint middle = 1u << Centre;
            for (int step = 0; step <= 96; ++step)
            {
                float s = step * 0.25f;
                var eye = new Vector3(0, 2, s-10);
                csv.Append(FormattableString.Invariant($"{s:F2}"));
                for (int i = 0; i < models.Length; ++i)
                {
                    uint mask = Sample(eye, models[i]).Value;
                    Assert.That(mask & masks[i], Is.EqualTo(masks[i]), $"Lost visibility at {s} m, model {i}");
                    masks[i] = mask;
                    int n = Visible(mask);
                    if (n > 0) first[i] ??= s;
                    if ((mask & middle) != 0) centre[i] ??= s;
                    csv.Append(FormattableString.Invariant($",{n/(float)Count:F2}"));
                }
                foreach (uint mask in masks) csv.Append((mask & middle) != 0 ? ",1" : ",0");
                csv.AppendLine();
                Assert.That(masks[1], Is.EqualTo(masks[0]), $"Control at {s} m");
                Assert.That(masks[2], Is.EqualTo(masks[3]), $"Extension at {s} m");
                Assert.That(masks[2] & ~masks[0], Is.Zero, $"Unexpected gain at {s} m");
                partial |= Visible(masks[0]) > 0 && Visible(masks[0]) < Count;
            }
            Debug.Log(csv.ToString());
            Assert.That(partial, Is.True);
            Assert.That(Visible(masks[2]), Is.EqualTo(Count));
            for (int i = 1; i <= 2; ++i)
            {
                Debug.Log(FormattableString.Invariant($"B621 model={i} first_m={first[i]} delta_m={first[i]-first[0]} centre_m={centre[i]} centre_delta_m={centre[i]-centre[0]}"));
                Assert.That(first[i].Value - first[0].Value, i == 1 ? (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(0f) : Is.GreaterThan(0f));
                Assert.That(centre[i].Value - centre[0].Value, i == 1 ? (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(0f) : Is.GreaterThan(0f));
            }
        }
    }
}
