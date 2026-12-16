using System.Collections.Generic;
using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class B904Tests
    {
        // WORKING_VALUE: synthetic regions, local road IDs, geometry and LRU capacity.
        const string City = "miasto", Village = "wies", Town = "miasteczko";

        static RouteLinkData Road(string region, float offset) => new RouteLinkData {
            tile = region, id = "7", e = new[] { offset, offset + 1 }, n = new[] { 0f, 0f }
        };

        [TestCase(TileSide.E)]
        [TestCase(TileSide.W)]
        public void SameLocalRoadAcrossPages(TileSide direction)
        {
            var west = new RegionPortal("west", new PortalData { from = City, to = Village, side = "E" });
            var east = new RegionPortal("east", new PortalData { from = Village, to = Town, side = "E", x = 1 });
            int villageReads = 0;
            var cache = new RegionPageCache(3, id => {
                if (id == Village)
                {
                    villageReads++;
                    return new RegionPage(id, west, east);
                }
                if (id == City) return new RegionPage(id, west);
                if (id == Town) return new RegionPage(id, east);
                return id == "extra" ? new RegionPage(id) : null;
            });

            // Neither array follows the travel order. Link indices are global, IDs are local.
            var graph = new TileGraph(new TileGraphData { tiles = new[] {
                new TileData { id = Town }, new TileData { id = City }, new TileData { id = Village }
            } });
            var links = new RouteLinks(new RouteLinksData { links = new[] {
                Road(Village, 0), Road(Town, 1), Road(City, -1)
            } }, graph);
            var expected = direction == TileSide.E
                ? new[] { (City, "7"), (Village, "7"), (Town, "7") }
                : new[] { (Town, "7"), (Village, "7"), (City, "7") };

            void Travel(string phase, int loads, int reads)
            {
                var actual = new List<(string, string)>();
                string current = expected[0].Item1;
                for (int hop = 0; ; hop++)
                {
                    for (int i = 0; i < links.Count; i++)
                        if (links.TileOf[i] == graph.IndexOf(current))
                            actual.Add((links.Links[i].tile, links.Links[i].id));

                    var step = cache.Step(current, direction, out var next, out _);
                    if (step == RegionStep.EndOfRoad) break;
                    Assert.AreEqual(RegionStep.Connected, step);
                    Assert.Less(hop + 1, expected.Length);
                    current = next;
                }
                System.Console.WriteLine($"B904 {phase} {direction} {string.Join(" -> ", actual)} loads={cache.Loads} evictions={cache.Evictions} villageReads={villageReads}");
                CollectionAssert.AreEqual(expected, actual);
                Assert.AreEqual(loads, cache.Loads);
                Assert.AreEqual(reads, villageReads);
            }

            Travel("cold", 3, 1);
            Travel("warm", 3, 1);
            // Touch both ends without crossing. The village is now the LRU page.
            foreach (string id in new[] { City, Town, "extra" })
                Assert.AreEqual(RegionStep.EndOfRoad, cache.Step(id, TileSide.N, out _, out _));
            Assert.AreEqual(1, cache.Evictions);
            Assert.AreEqual(4, cache.Loads);
            Travel("reload", 6, 2);
        }
    }
}
