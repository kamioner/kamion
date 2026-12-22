using System.Collections.Generic;
using Game.World.Streaming;
using NUnit.Framework;

namespace SpawnRunner.Tests
{
    public class TileGraphScaleTests
    {
        [Test]
        public void Constructor_MatchesLinearFirstMatchSemantics_WithDuplicatesEmptyAndUnknownIds()
        {
            var data = new TileGraphData
            {
                schema = TileGraph.Schema,
                tiles = new[]
                {
                    new TileData
                    {
                        id = "dup",
                        neighbors = new[]
                        {
                            new NeighborData { id = "target", side = "E" },
                            new NeighborData { id = "dup", side = "W" },
                            new NeighborData { id = "missing", side = "N" },
                            new NeighborData { id = "", side = "S" },
                            new NeighborData { id = null, side = "S" },
                            new NeighborData { id = "target", side = "INVALID" },
                        },
                    },
                    new TileData
                    {
                        id = "dup",
                        neighbors = new[] { new NeighborData { id = "target", side = "N" } },
                    },
                    new TileData
                    {
                        id = "target",
                        neighbors = new[] { new NeighborData { id = "dup", side = "W" } },
                    },
                },
            };

            var graph = new TileGraph(data);
            Assert.AreEqual(new[] { 2, 0 }, graph.Neighbors[0]);
            Assert.AreEqual(new[] { TileSide.E, TileSide.W }, graph.NeighborSides[0]);
            Assert.AreEqual(new[] { 2 }, graph.Neighbors[1]);
            Assert.AreEqual(new[] { TileSide.N }, graph.NeighborSides[1]);
            Assert.AreEqual(new[] { 0 }, graph.Neighbors[2]);
            Assert.AreEqual(new[] { TileSide.W }, graph.NeighborSides[2]);
        }

        [Test]
        public void Constructor_LargeGrid_ResolvesAllSymmetricEdges()
        {
            const int cols = 28, rows = 29; // 812 tiles (> 786)
            var tiles = new List<TileData>(cols * rows);
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var nbs = new List<NeighborData>(4);
                if (c > 0) nbs.Add(new NeighborData { id = $"t-{c - 1}-{r}", side = "W" });
                if (c + 1 < cols) nbs.Add(new NeighborData { id = $"t-{c + 1}-{r}", side = "E" });
                if (r > 0) nbs.Add(new NeighborData { id = $"t-{c}-{r - 1}", side = "S" });
                if (r + 1 < rows) nbs.Add(new NeighborData { id = $"t-{c}-{r + 1}", side = "N" });
                tiles.Add(new TileData { id = $"t-{c}-{r}", neighbors = nbs.ToArray() });
            }

            var graph = new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = tiles.ToArray() });
            Assert.AreEqual(cols * rows, graph.Count);
            for (int i = 0; i < graph.Count; i++)
                for (int k = 0; k < graph.Neighbors[i].Length; k++)
                {
                    int j = graph.Neighbors[i][k];
                    Assert.AreEqual(TileGraph.Opposite(graph.NeighborSides[i][k]), graph.SideOf(j, i));
                }
        }
    }
}
