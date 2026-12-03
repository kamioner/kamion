using System;
using System.Collections.Generic;
using System.Linq;
using Game.Rendering;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace LampCheck
{
    public class LampHeadRegistryTests
    {
        readonly ITestOutputHelper m_Output;
        public LampHeadRegistryTests(ITestOutputHelper output) => m_Output = output;

        record Tile(int Id, Transform Root, Vector3[] Heads, Vector4[] Axes)
        {
            public IEnumerable<(Vector3 Position, Vector4 Axis)> Placed =>
                Heads.Select((head, i) => (head + Root.position, Axes[i]));

            public void Register(LampHeadRegistry registry) =>
                registry.Register(Id, Root, Heads, Axes, Heads.Length);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Tile MakeTile(int id, Vector3 origin, Vector4 axis) =>
            new Tile(id, new Transform { position = origin },
                Enumerable.Range(0, 10).Select(i => V(i * 2, 8, 0)).ToArray(),
                Enumerable.Repeat(axis, 10).ToArray());

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TwoTilesKeepPositionsAxesAndCameraLimitsThroughStreaming(bool aFirst)
        {
            var a = MakeTile(1, V(0, 0, -4), new Vector4(0, 1, 0, 1));
            var b = MakeTile(2, V(1, 0, 4), new Vector4(0, -1, 1, 1));
            var first = aFirst ? a : b;
            var last = aFirst ? b : a;
            var registry = new LampHeadRegistry();
            var camera = V(0, 1, 0);
            var baseline = first.Placed.ToArray();

            first.Register(registry);
            Check("first", first);
            last.Register(registry);
            baseline = last.Placed.ToArray();
            Check("both", a, b);

            var offset = V(-2048, 37, 512);
            a.Root.position += offset;
            b.Root.position += offset;
            camera += offset;
            baseline = last.Placed.ToArray();
            Check("rebase", a, b);

            registry.Remove(a.Id);
            Check("detach", b);
            a.Register(registry);
            baseline = a.Placed.ToArray();
            Check("reattach", a, b);

            registry.Remove(a.Id);
            registry.Remove(b.Id);
            Check("empty");

            void Check(string step, params Tile[] active)
            {
                Assert.True(registry.Sync());
                var expected = active.SelectMany(t => t.Placed).ToHashSet();
                var actual = Enumerable.Range(0, registry.Count)
                    .Select(i => (Position: registry.Heads[i], Axis: registry.Axes[i])).ToArray();
                Assert.Equal(expected.Count, actual.Length);
                Assert.True(expected.SetEquals(actual));

                // PC High: six spots at the camera and sixteen pools focused 60 m ahead.
                // The seventeenth candidate supplies the pool fade distance.
                var spotPicks = Select(camera, 6);
                var poolFocus = camera + V(60, 0, 0);
                var poolPicks = Select(poolFocus, Math.Min(registry.Count, 17)).Take(16).ToArray();
                Write("before", baseline, Nearest(baseline, camera, 6), Nearest(baseline, poolFocus, 16));
                Write("after", actual, spotPicks, poolPicks);
                Assert.False(registry.Sync());

                (Vector3 Position, Vector4 Axis)[] Select(Vector3 focus, int limit)
                {
                    if (limit == 0) return Array.Empty<(Vector3, Vector4)>();
                    var picks = new int[limit];
                    var distances = new float[limit];
                    registry.PickNearest(focus, limit, picks, distances);
                    var selected = picks.Where(i => i >= 0).Select(i => actual[i]).ToArray();
                    Assert.Equal(Nearest(expected, focus, limit), selected);
                    Assert.Equal(selected.Select(head => (head.Position - focus).sqrMagnitude),
                        distances.Take(selected.Length));
                    Assert.All(picks.Skip(selected.Length), i => Assert.Equal(-1, i));
                    return selected;
                }

                void Write(string version, (Vector3 Position, Vector4 Axis)[] heads,
                    (Vector3 Position, Vector4 Axis)[] spots, (Vector3 Position, Vector4 Axis)[] pools)
                {
                    if (step == "empty") return;
                    string order = aFirst ? "AB" : "BA";
                    foreach (var head in heads)
                    {
                        Vector3 relative = head.Position - camera;
                        m_Output.WriteLine(FormattableString.Invariant(
                            $"HEAD,{version},{order},{step},{relative.x},{relative.z},{head.Axis.y},{(spots.Contains(head) ? 1 : 0)},{(pools.Contains(head) ? 1 : 0)}"));
                    }
                }
            }
        }

        static (Vector3 Position, Vector4 Axis)[] Nearest(
            IEnumerable<(Vector3 Position, Vector4 Axis)> heads, Vector3 focus, int count) =>
            heads.OrderBy(h => (h.Position - focus).sqrMagnitude).Take(count).ToArray();

        [Fact]
        public void RegisteringSameOwnerReplacesItsSnapshotAndSteadySelectionDoesNotAllocate()
        {
            var tile = MakeTile(1, V(32, 0, 10), new Vector4(1, 0, 0, 1));
            var registry = new LampHeadRegistry();
            tile.Register(registry);
            Assert.True(registry.Sync());
            var heads = registry.Heads;
            var alternatives = new[] { V(2, 9, 6), V(4, 9, 7) };
            registry.Register(tile.Id, tile.Root, alternatives, tile.Axes, 1);
            Assert.True(registry.Sync());
            Assert.Equal(1, registry.Count);
            Assert.Same(heads, registry.Heads);
            Assert.Equal(V(34, 9, 16), registry.Heads[0]);
            Assert.Equal(tile.Axes[0], registry.Axes[0]);

            var picks = new int[6];
            var distances = new float[6];
            registry.PickNearest(default, picks.Length, picks, distances);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                registry.Sync();
                registry.PickNearest(default, picks.Length, picks, distances);
            }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}

// Minimal API surface used by the linked registry. No scene lifecycle or rendering is simulated.
namespace UnityEngine
{
    internal readonly record struct Vector3(float x, float y, float z)
    {
        public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
    }

    internal readonly record struct Vector4(float x, float y, float z, float w);
    internal sealed class Transform { public Vector3 position { get; set; } }
}
