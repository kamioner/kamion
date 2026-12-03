using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using Game.World;
using Game.World.Streaming;
using Xunit;

namespace NavRunner.Tests
{
    public sealed class CargoSceneAvailabilityTests
    {
        const string Base = "start";
        const string Next = "next";
        const string Low = RegionScenes.LowTier;
        const string High = RegionScenes.HighTier;

        static TileGraph TwoTiles() => new TileGraph(new TileGraphData
        {
            tiles = new[]
            {
                new TileData
                {
                    id = Base, xmin = 1000, xmax = 2000, ymin = 1000, ymax = 2000,
                    neighbors = new[] { new NeighborData { id = Next, side = "E" } },
                },
                new TileData
                {
                    id = Next, xmin = 2000, xmax = 3000, ymin = 1000, ymax = 2000,
                    neighbors = new[] { new NeighborData { id = Base, side = "W" } },
                },
            },
        });

        static ITileSceneSource Scenes(params (string region, string tier)[] scenes)
        {
            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (region, tier) in scenes)
                paths.Add(RegionScenes.TileScenePathFor(region, tier));
            return new BuildTileSource(paths.Contains);
        }

        static StreamingPolicy Start(TileGraph graph, ITileSceneSource source, string tier)
        {
            var policy = new StreamingPolicy(graph, new StreamingSettings());
            policy.InitResident(graph.IndexOf(Base), source, tier);
            return policy;
        }

        static bool OfferAvailable(StreamingPolicy policy, string pickup = Base, string goal = Next,
            string extraStageTile = null)
        {
            var trip = new NavTripData
            {
                stage = 1, surveyAccepted = true, tiles = new[] { pickup, goal }, goalTile = goal,
                joins = new[] { new NavTripJoin { from = pickup, to = goal, side = pickup == Base ? "E" : "W", x = 2000, y = 1500 } },
                pickupX = pickup == Base ? 1500 : 2500, pickupY = 1500, pickupRadiusM = 25,
                goalX = goal == Base ? 1500 : 2500, goalY = 1500,
            };
            var catalog = new NavTripsData
            {
                stages = new[] { new CargoStage { id = 1, requiredTiles = extraStageTile == null
                    ? new[] { Base, Next } : new[] { Base, Next, extraStageTile } } },
            };
            return catalog.DeliveryAvailable(trip, pickup, policy.IsTileAvailable);
        }

        [Fact]
        public void BaseSceneSuppliesTheStartTileWithoutAnAdditiveScene()
        {
            var source = Scenes((Next, Low));
            var policy = Start(TwoTiles(), source, Low);

            Assert.False(source.IsAvailable(Base, Low));
            Assert.Equal(TileState.Ready, policy.StateOf(0));
            Assert.True(OfferAvailable(policy));
        }

        [Fact]
        public void QualifyingOfferUsesTheTileThatStreamingLoadsAtTheSeam()
        {
            var policy = Start(TwoTiles(), Scenes((Base, Low), (Next, Low)), Low);
            var commands = new StreamCommand[2];

            Assert.True(OfferAvailable(policy));
            Assert.False(policy.NeighborReady(0, TileSide.E));
            Assert.Equal(1, policy.Decide(1900, 1500, 10, 0, commands));
            Assert.Equal(StreamOp.Load, commands[0].op);
            Assert.Equal(1, commands[0].tile);
            policy.SetState(1, TileState.Ready);
            Assert.True(policy.NeighborReady(0, TileSide.E));
            Assert.Equal(1, policy.UpdateCurrent(2100, 1500));
            policy.SetState(0, TileState.Unloaded);
            Assert.True(OfferAvailable(policy, Next, Base));
        }

        [Fact]
        public void MissingNextSceneBlocksTheOfferAndStreaming()
        {
            var policy = Start(TwoTiles(), Scenes((Base, Low), (Next, High)), Low);

            Assert.False(OfferAvailable(policy));
            Assert.Equal(0, policy.Decide(1900, 1500, 10, 0, new StreamCommand[2]));
            Assert.False(policy.NeighborReady(0, TileSide.E));
        }

        [Fact]
        public void HighQualityFallbackQualifiesAgainstTheChosenLowContent()
        {
            var graph = TwoTiles();
            var source = Scenes((Base, High), (Next, Low));
            bool highAvailable = StreamingContentChoice.HighCoversLow(graph, Base, source, out string missing);
            var content = StreamingContentChoice.Choose(true, High, false, highAvailable, missing);
            var policy = Start(graph, source, content.contentTier);

            Assert.True(content.highFallback);
            Assert.Equal(Next, missing);
            Assert.Equal(Low, content.contentTier);
            Assert.True(OfferAvailable(policy));
        }

        [Fact]
        public void UnloadedBaseCountsOnlyIfItsAdditiveSceneCanBeLoaded()
        {
            var policy = Start(TwoTiles(), Scenes((Next, Low)), Low);
            policy.SetState(1, TileState.Ready);
            Assert.True(OfferAvailable(policy, Next, Base));

            policy.SetState(0, TileState.Unloaded);

            Assert.False(OfferAvailable(policy, Next, Base));
            Assert.Equal(0, policy.Decide(2100, 1500, -10, 0, new StreamCommand[2]));
            Assert.Equal(0, policy.Decide(1900, 1500, -10, 0, new StreamCommand[2]));
        }

        [Fact]
        public void SourceFailureAfterQualificationInvalidatesTheOffer()
        {
            var policy = Start(TwoTiles(), Scenes((Base, Low), (Next, Low)), Low);
            Assert.True(OfferAvailable(policy));

            policy.SetUnavailable(1);

            Assert.False(OfferAvailable(policy));
        }

        [Fact]
        public void RequiredStageTileOutsideTheStreamingGraphBlocksTheOffer()
        {
            const string outsideGraph = "outside";
            var policy = Start(TwoTiles(), Scenes((Base, Low), (Next, Low), (outsideGraph, Low)), Low);

            Assert.False(OfferAvailable(policy, extraStageTile: outsideGraph));
        }
    }
}
