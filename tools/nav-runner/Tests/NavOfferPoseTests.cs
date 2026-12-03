using Game.Core.Navigation;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class NavOfferPoseTests
    {
        const double AnchorX = 750000;
        const double AnchorY = 600000;
        const string Preset = "Cargo24t";

        static NavOfferPose Sample(float x = 25f, float y = 0f, float heading = 90f,
            string tile = "A", int trailer = 1, int preset = 1, int extraWeight = 0)
        {
            var limits = TruckLimits.Default;
            limits.WeightCt += extraWeight;
            return new NavOfferPose(tile, new Vector2(x, y), heading, limits, trailer, preset);
        }

        static NavTripData Offer() => new NavTripData
        {
            id = "cargo", tiles = new[] { "A", "B" }, goalTile = "B", cargoPreset = Preset, surveyAccepted = true,
            pickupX = AnchorX + 25, pickupY = AnchorY, pickupRadiusM = 5, goalX = AnchorX + 175, goalY = AnchorY,
            joins = new[] { new NavTripJoin { from = "A", to = "B", side = "E", x = AnchorX + 100, y = AnchorY } },
        };

        [Fact]
        public void JitterAllowsTwoLegSearchAndOnlyExactPoseReusesPlan()
        {
            var offer = Offer();
            var catalog = new NavTripsData { trips = new[] { offer }, requiredTiles = offer.tiles };
            var start = Sample();
            var trip = new NavTrip(offer, id => (true, AnchorX + (id == "A" ? 0 : 100), AnchorY), strict: true);
            trip.Legs[0].Graph = Eastbound();
            trip.Legs[1].Graph = Eastbound();
            trip.SetCurrent(start.Tile);
            int creates = 0;
            var offers = catalog.AvailableOffers(start.Tile, Preset, _ => true);
            using var scan = NavTrip.PlanOffers(offers, _ =>
            {
                creates++;
                return trip;
            }, start.Position, start.Heading).GetEnumerator();
            Assert.Equal(0, creates);

            var samples = new[] { Sample(25.08f, -0.02f, 90.5f), Sample(24.91f, 0.04f, 89.2f) };
            for (int i = 0; i < samples.Length; i++)
            {
                var now = samples[i];
                Assert.True(start.KeepsSearch(now));
                Assert.True(NavTripsData.SamePickupAvailability(offers, AnchorX, AnchorY, start.Position, now.Position));
                Assert.True(scan.MoveNext());
                Assert.Equal(i + 1, trip.StepCount);
                Assert.Same(i == 0 ? null : trip, scan.Current);
                Assert.False(start.CanReusePlan(now));
            }
            Assert.False(scan.MoveNext());
            Assert.Equal(1, creates);
            Assert.True(start.CanReusePlan(start));
            Assert.True(catalog.DeliveryAvailable(offer, "A", _ => true));
            Assert.False(catalog.DeliveryAvailable(offer, "A", id => id != "B"));
        }

        [Fact]
        public void CrossingUnavailablePickupBoundaryKeepsSearch()
        {
            var available = Offer();
            var unavailable = Offer();
            unavailable.id = "missing-scene";
            unavailable.pickupX -= 5;
            unavailable.stage = 1;
            var catalog = new NavTripsData
            {
                trips = new[] { available, unavailable },
                requiredTiles = available.tiles,
                stages = new[] { new CargoStage { id = 1, requiredTiles = new[] { "A", "B", "C" } } },
            };
            bool InBuild(string id) => id == "A" || id == "B";
            var start = Sample(24.95f);
            var current = Sample(25.05f);

            Assert.True(start.KeepsSearch(current));
            Assert.True(catalog.DeliveryAvailable(available, start.Tile, InBuild));
            Assert.False(catalog.DeliveryAvailable(unavailable, start.Tile, InBuild));
            Assert.True(available.IsWithinPickup(AnchorX, AnchorY, start.Position));
            Assert.True(available.IsWithinPickup(AnchorX, AnchorY, current.Position));
            Assert.True(unavailable.IsWithinPickup(AnchorX, AnchorY, start.Position));
            Assert.False(unavailable.IsWithinPickup(AnchorX, AnchorY, current.Position));
            var offers = catalog.AvailableOffers(start.Tile, Preset, InBuild);
            Assert.Same(available, Assert.Single(offers));
            Assert.True(NavTripsData.SamePickupAvailability(offers, AnchorX, AnchorY, start.Position, current.Position));

            // Including the missing scene makes the same boundary relevant again.
            var allOffers = catalog.AvailableOffers(start.Tile, Preset, _ => true);
            Assert.Equal(2, allOffers.Count);
            Assert.False(NavTripsData.SamePickupAvailability(allOffers, AnchorX, AnchorY, start.Position, current.Position));
        }

        [Fact]
        public void CrossingPickupBoundaryInvalidatesSearchEvenInsidePoseTolerance()
        {
            var offer = Offer();
            var catalog = new NavTripsData { trips = new[] { offer }, requiredTiles = offer.tiles };
            var offers = catalog.AvailableOffers("A", Preset, _ => true);
            var start = Sample(29.95f);
            var edge = Sample(30f);
            var outside = Sample(30.05f);
            Assert.True(start.KeepsSearch(outside));
            Assert.True(offer.IsWithinPickup(AnchorX, AnchorY, edge.Position));
            Assert.False(offer.IsWithinPickup(AnchorX, AnchorY, outside.Position));
            Assert.True(NavTripsData.SamePickupAvailability(offers, AnchorX, AnchorY, start.Position, edge.Position));
            Assert.False(NavTripsData.SamePickupAvailability(offers, AnchorX, AnchorY, start.Position, outside.Position));
            Assert.False(NavTripsData.SamePickupAvailability(offers, AnchorX, AnchorY, outside.Position, start.Position));
        }

        [Theory]
        [InlineData("B", 1, 1, 0)]  // same local coordinates, different tile
        [InlineData("A", 0, 1, 0)]  // uncoupled
        [InlineData("A", 2, 1, 0)]  // replacement with identical limits and preset
        [InlineData("A", 1, 2, 0)]  // change of preset
        [InlineData("A", 1, 1, 1)]  // change of limits
        public void ContextChangesInvalidateEvenAtIdenticalPose(string tile, int trailer, int preset, int extraWeight)
        {
            var start = Sample();
            var current = Sample(tile: tile, trailer: trailer, preset: preset, extraWeight: extraWeight);
            Assert.False(start.KeepsSearch(current));
            Assert.False(start.CanReusePlan(current));
        }

        [Fact]
        public void ToleranceUsesOriginalPositionAndShortestHeadingArc()
        {
            var start = Sample(heading: 179f);
            Assert.True(start.KeepsSearch(Sample(25.25f, heading: -179f)));
            Assert.False(start.KeepsSearch(Sample(25.251f, heading: -179f)));
            Assert.False(start.KeepsSearch(Sample(25.20f, 0.20f, heading: -179f)));
            Assert.False(start.KeepsSearch(Sample(heading: -178.99f)));
            var intermediate = Sample(25.2f, heading: 179f);
            var final = Sample(25.4f, heading: 179f);
            Assert.True(start.KeepsSearch(intermediate));
            Assert.True(intermediate.KeepsSearch(final));
            Assert.False(start.KeepsSearch(final));
        }

        static RouteGraph Eastbound()
        {
            var nodes = new[] { new Vector2(0, 0), new Vector2(50, 0), new Vector2(100, 0) };
            var graph = new RouteGraph
            {
                NodePos = nodes, NodeFlags = new[] { RouteGraph.FlagNodeBoundary, (byte)0, RouteGraph.FlagNodeBoundary },
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 }, EdgeLength = new[] { 50f, 50f },
                EdgeClass = new byte[2], EdgeFlags = new[] { RouteGraph.FlagOneway, RouteGraph.FlagOneway }, EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 50, 50 }, EdgeMaxSpeedOsm = new bool[2], EdgeStart = new[] { 0, 2, 4 },
                Names = new[] { "" }, Points = new[] { nodes[0], nodes[1], nodes[1], nodes[2] },
            };
            graph.BuildAdjacency();
            return graph;
        }
    }
}
