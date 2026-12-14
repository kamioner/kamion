using System.Collections.Generic;
using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave21RegionPageCacheTests
    {
        // WORKING_VALUE: synthetic spoke like Wave19VillageNetworkTests.
        // Names, IDs, coordinates, directions and capacities are fixture data.
        readonly string[] ids = { "bialystok", "wies", "miasteczko", "suwalki" };
        readonly Dictionary<string, int> reads = new Dictionary<string, int>();
        TileGraph full;
        string missing, stale;

        [SetUp]
        public void Build()
        {
            reads.Clear();
            missing = stale = null;
            var tiles = new TileData[ids.Length];
            var portals = new PortalData[ids.Length - 1];
            for (int i = 0; i < ids.Length; i++)
            {
                var neighbors = new List<NeighborData>();
                if (i > 0) neighbors.Add(new NeighborData { id = ids[i - 1], side = "S" });
                if (i < portals.Length)
                {
                    neighbors.Add(new NeighborData { id = ids[i + 1], side = "N" });
                    portals[i] = new PortalData {
                        from = ids[i], to = ids[i + 1], side = "N",
                        x = 700000.001 + i, y = 600000.003 + i * 2048
                    };
                }
                tiles[i] = new TileData { id = ids[i], neighbors = neighbors.ToArray() };
            }
            full = new TileGraph(new TileGraphData { tiles = tiles, portals = portals });
        }

        RegionPage Read(string id)
        {
            if (id == missing || full.IndexOf(id) < 0) return null;
            reads.TryGetValue(id, out int count);
            reads[id] = count + 1;
            var entries = new List<RegionPortal>();
            for (int i = 0; i < full.Portals.Length; i++)
            {
                var p = full.Portals[i];
                if (p.from == id || p.to == id)
                    entries.Add(new RegionPortal((id == stale ? "old-" : "gate-") + i, p));
            }
            return new RegionPage(id, entries.ToArray());
        }

        [TestCase(4, 0, 0)]
        [TestCase(2, 4, 2)]
        [TestCase(1, 6, 3)]
        public void RoundTrip(int capacity, int evictions, int reloads)
        {
            var cache = new RegionPageCache(capacity, Read);
            int index = 0;
            string current = ids[index];
            foreach (var direction in new[] { TileSide.N, TileSide.S })
            {
                for (int step = 0; step < full.Count - 1; step++)
                {
                    int target = full.NeighborOn(index, direction);
                    Assert.That(target, Is.GreaterThanOrEqualTo(0));
                    int gate = System.Math.Min(index, target);
                    var expected = full.Portals[gate];
                    Assert.AreEqual(RegionStep.Connected,
                        cache.Step(current, direction, out var next, out var portal));
                    Assert.AreEqual(full.Tiles[target].id, next);
                    Assert.AreEqual("gate-" + gate, portal.Id);
                    Assert.AreEqual(expected.from, portal.From);
                    Assert.AreEqual(expected.to, portal.To);
                    Assert.AreEqual(expected.x, portal.X);
                    Assert.AreEqual(expected.y, portal.Y);
                    Assert.AreEqual(direction, current == portal.From
                        ? portal.Side : TileGraph.Opposite(portal.Side));
                    Assert.LessOrEqual(cache.Count, capacity);
                    index = target;
                    current = next;
                }
                Assert.AreEqual(-1, full.NeighborOn(index, direction));
                Assert.AreEqual(RegionStep.EndOfRoad, cache.Step(current, direction, out _, out _));
            }
            Assert.AreEqual(ids[0], current);
            int repeats = 0;
            foreach (int count in reads.Values) repeats += count - 1;
            TestContext.WriteLine($"full={full.Count} capacity={capacity} peak={cache.Peak} " +
                $"loads={cache.Loads} evictions={cache.Evictions} reloads={repeats}");
            Assert.AreEqual(capacity, cache.Peak);
            Assert.AreEqual(evictions, cache.Evictions);
            Assert.AreEqual(reloads, repeats);
            Assert.AreEqual(full.Count + repeats, cache.Loads);
        }

        [TestCase(0, TileSide.N, 1)]
        [TestCase(3, TileSide.S, 2)]
        public void GapStopsTraversalUntilRestored(int start, TileSide direction, int gap)
        {
            var cache = new RegionPageCache(2, Read);
            missing = ids[gap];
            Assert.AreEqual(RegionStep.MissingPage,
                cache.Step(ids[start], direction, out var next, out var portal));
            Assert.IsNull(next);
            Assert.IsNull(portal.Id);
            Assert.AreEqual(RegionStep.MissingPage, cache.Step(missing, direction, out _, out _));
            Assert.AreEqual(1, reads.Count);
            missing = null;
            Assert.AreEqual(RegionStep.Connected, cache.Step(ids[start], direction, out next, out _));
            Assert.AreEqual(ids[gap], next);
        }

        [Test]
        public void StalePortalCannotConnectEvenAtSameCoordinates()
        {
            stale = ids[1];
            var cache = new RegionPageCache(2, Read);
            Assert.AreEqual(RegionStep.BrokenPortal,
                cache.Step(ids[0], TileSide.N, out var next, out var portal));
            Assert.IsNull(next);
            Assert.IsNull(portal.Id);
        }
    }
}
