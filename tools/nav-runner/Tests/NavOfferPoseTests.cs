using System.Collections.Generic;
using Game.UI.Navigation;
using Xunit;

namespace NavRunner.Tests
{
    public class NavOfferPoseTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnlyAvailablePickupCrossingsInvalidateSearch(bool installed)
        {
            var job = new NavTripData {
                id = "cargo", label = "Test", tiles = new[] { "A", "B" }, goalTile = "B",
                cargoPreset = "Cargo24t", surveyAccepted = true, grossKg = 39000, maxGrossKg = 40000,
                agreedGrosz = 1, companyId = "test", gateId = "test", dockYawMeasured = true,
                dockX = 175, dockY = 100, dockWidthM = 5, dockLengthM = 20,
                pickupX = 25, pickupY = 100, pickupRadiusM = 5, goalX = 175, goalY = 100,
                joins = new[] { new NavTripJoin { from = "A", to = "B", side = "E", x = 100, y = 100 } }
            };
            var catalog = new NavTripsData { trips = new[] { job }, requiredTiles = job.tiles };
            var candidates = new List<NavTripData>();
            var eligible = new List<NavTripData>();
            catalog.QualifyOffers(id => installed || id == "A", true, "A", 30.01, 100, "Empty", eligible, candidates);
            Assert.Empty(eligible);
            Assert.Equal(installed ? 1 : 0, candidates.Count);
            Assert.True(NavTripsData.SamePickupAvailability(candidates, "A", 29.99, 100, 30, 100));
            Assert.Equal(!installed, NavTripsData.SamePickupAvailability(candidates, "A", 30, 100, 30.01, 100));
            Assert.Equal(!installed, NavTripsData.SamePickupAvailability(candidates, "A", 30.01, 100, 30, 100));
        }
    }
}
