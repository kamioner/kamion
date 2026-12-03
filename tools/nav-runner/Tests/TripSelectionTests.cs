using System;
using System.Collections.Generic;
using Game.UI.Navigation;
using Xunit;

namespace NavRunner.Tests
{
    public class TripSelectionTests
    {
        static NavTrip Trip(string id, bool cargo) =>
            new NavTrip(new NavTripData { id = id, label = id, tiles = new[] { "pickup" } },
                _ => (true, 0, 0), strict: cargo);

        [Fact]
        public void ReopenOutsidePickupKeepsTheActiveTripAndPreviewsWithoutRequesting()
        {
            var cargo = Trip("cargo", true);
            var choice = new TripSelection();
            var requested = new List<string>();
            string[] outsidePickup = { "corridor-a", "corridor-b" };
            choice.Cycle(cargo, new[] { "corridor-a", cargo.Id }, requested.Add);

            choice.Reset(); // Reopen the map after leaving the pickup radius.
            Assert.Equal(-1, choice.ProposalIndex(cargo, outsidePickup));
            Assert.True(choice.CanCycle(cargo, outsidePickup));
            choice.Cycle(cargo, outsidePickup, requested.Add);
            Assert.Equal(0, choice.ProposalIndex(cargo, outsidePickup));
            Assert.Empty(requested);
        }

        [Fact]
        public void ExplicitConfirmationRequestsThePreviewedReplacement()
        {
            var cargo = Trip("cargo", true);
            var choice = new TripSelection();
            var requested = new List<string>();
            string[] offers = { cargo.Id, "corridor", "other-job" };
            Assert.False(choice.CanCycle(cargo, new[] { cargo.Id }));
            Assert.False(choice.CanCycle(cargo, Array.Empty<string>()));

            choice.Cycle(cargo, offers, requested.Add);
            Assert.Equal(1, choice.ProposalIndex(cargo, offers));
            choice.Cycle(cargo, offers, requested.Add);
            Assert.Equal(2, choice.ProposalIndex(cargo, offers));
            choice.Cycle(cargo, offers, requested.Add);
            Assert.Equal(-1, choice.ProposalIndex(cargo, offers));
            Assert.Empty(requested);

            choice.Cycle(cargo, offers, requested.Add);
            choice.Confirm(cargo, new[] { "other-job", "corridor" }, requested.Add);
            Assert.Equal("corridor", Assert.Single(requested));
            Assert.Equal(-1, choice.ProposalIndex(Trip("corridor", false), offers));
        }

        [Fact]
        public void RemovedProposalCannotBeConfirmedAndNewChoicesCanStillBeBrowsed()
        {
            var cargo = Trip("cargo", true);
            var choice = new TripSelection();
            var requested = new List<string>();
            choice.Cycle(cargo, new[] { "expired-job" }, requested.Add);

            string[] refreshed = { "corridor" };
            choice.Confirm(cargo, refreshed, requested.Add);
            Assert.Empty(requested);
            Assert.Equal(-1, choice.ProposalIndex(cargo, refreshed));
            choice.Cycle(cargo, refreshed, requested.Add);
            Assert.Equal(0, choice.ProposalIndex(cargo, refreshed));
        }

        [Fact]
        public void ExplicitClearDiscardsThePreviewAndClearsTheActiveTrip()
        {
            var active = Trip("cargo", true);
            var choice = new TripSelection();
            var requested = new List<string>();
            string[] offers = { "corridor" };
            choice.Cycle(active, offers, requested.Add);

            choice.Clear(() =>
            {
                Assert.Equal(-1, choice.ProposalIndex(active, offers));
                active = null;
            });
            Assert.Null(active);
            Assert.Empty(requested);
        }

        [Fact]
        public void OrdinaryDestinationsStillCycleThroughNone()
        {
            var choice = new TripSelection();
            var requested = new List<string>();
            string[] corridors = { "corridor-a", "corridor-b" };
            choice.Cycle(null, corridors, requested.Add);
            choice.Cycle(Trip("corridor-a", false), corridors, requested.Add);
            choice.Cycle(Trip("corridor-b", false), corridors, requested.Add);
            Assert.Equal(new[] { "corridor-a", "corridor-b", null }, requested);
        }
    }
}
