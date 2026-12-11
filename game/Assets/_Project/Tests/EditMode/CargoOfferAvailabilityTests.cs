using Game.Gameplay;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class CargoOfferAvailabilityTests
    {
        const string Start = "cargo-test-start";
        const string Neighbour = "cargo-test-neighbour";
        const string Distant = "cargo-test-distant";
        const string Outside = "cargo-test-outside";

        GameObject m_Root;
        GameObject m_Host;
        WorldStreamer m_Streamer;

        [SetUp]
        public void SetUp()
        {
            var start = Tile(Start, 100);
            var neighbour = Tile(Neighbour, 200);
            var distant = Tile(Distant, 300);
            start.neighbors = new[] { new NeighborData { id = Neighbour, side = "E" } };
            neighbour.neighbors = new[] { new NeighborData { id = Start, side = "W" }, new NeighborData { id = Distant, side = "E" } };
            distant.neighbors = new[] { new NeighborData { id = Neighbour, side = "W" } };
            var graph = new TileGraph(new TileGraphData { tiles = new[] { start, neighbour, distant } });

            m_Root = new GameObject("Cargo start");
            var root = m_Root.AddComponent<WorldRegionRoot>();
            root.regionId = Start;
            root.anchorX = start.anchorX;
            root.anchorY = start.anchorY;
            m_Host = new GameObject("Cargo streamer");
            m_Streamer = m_Host.AddComponent<WorldStreamer>();
            m_Streamer.source = new BuildTileSource(path =>
                path == RegionScenes.TileScenePathFor(Neighbour, m_Streamer.contentTier) ||
                path == RegionScenes.TileScenePathFor(Outside, m_Streamer.contentTier));
            m_Streamer.Init(graph, 0, root);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Host);
            Object.DestroyImmediate(m_Root);
        }

        static TileData Tile(string id, double anchorX) => new TileData
        {
            id = id, anchorX = anchorX, anchorY = 100,
            xmin = anchorX - 50, xmax = anchorX + 50, ymin = 50, ymax = 150,
        };

        [Test]
        public void OpenStartCountsWithoutATileScene()
        {
            Assert.IsFalse(m_Streamer.source.IsAvailable(Start, m_Streamer.contentTier));
            Assert.AreEqual(TileState.Ready, m_Streamer.Policy.StateOf(m_Streamer.StartTile));
            Assert.IsTrue(NavStreamFollower.IsCargoTileAvailable(m_Streamer, Start));
        }

        [Test]
        public void RejectsMissingDistantTile()
        {
            Assert.GreaterOrEqual(m_Streamer.Graph.IndexOf(Distant), 0);
            Assert.IsFalse(NavStreamFollower.IsCargoTileAvailable(m_Streamer, Distant));
        }

        [Test]
        public void RejectsRegionOutsideTheGraphEvenIfTheSourceHasIt()
        {
            Assert.IsTrue(m_Streamer.source.IsAvailable(Outside, m_Streamer.contentTier));
            Assert.IsFalse(NavStreamFollower.IsCargoTileAvailable(m_Streamer, Outside));
        }

        [Test]
        public void UsesSessionSourceAndRechecksPolicyAfterFailure()
        {
            Assert.IsFalse(Application.CanStreamedLevelBeLoaded(RegionScenes.TileSceneNameFor(Neighbour, m_Streamer.contentTier)));
            int neighbour = m_Streamer.Graph.IndexOf(Neighbour);
            Assert.AreEqual(TileState.Unloaded, m_Streamer.Policy.StateOf(neighbour));
            Assert.IsTrue(NavStreamFollower.IsCargoTileAvailable(m_Streamer, Neighbour));
            m_Streamer.Policy.SetUnavailable(neighbour);
            Assert.IsFalse(NavStreamFollower.IsCargoTileAvailable(m_Streamer, Neighbour));
        }
    }
}
