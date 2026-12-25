using System;
using System.Collections.Generic;
using Game.UI.Navigation;

namespace Game.Gameplay
{
    /// <summary>D102: paid deliveries per client and the better offers they open. Rebuild after a ledger change.</summary>
    public sealed class CareerProgress
    {
        readonly NavTripData[] trips;
        readonly PaidClients history;
        readonly DeliveryLedger.Snapshot ledger;
        public int Threshold { get; }

        public CareerProgress(DeliveryLedger.Snapshot ledger, NavTripData[] trips, int threshold)
        {
            this.trips = trips ?? throw new ArgumentNullException(nameof(trips));
            if (threshold < 1) throw new ArgumentOutOfRangeException(nameof(threshold));
            Threshold = threshold;
            this.ledger = ledger;
            var clients = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var trip in trips)
                if (!string.IsNullOrWhiteSpace(trip?.id)) clients[trip.id] = trip.companyId;
            history = new PaidClients(ledger, clients);
        }

        public int Paid(string client)
        {
            foreach (var row in history.Clients)
                if (row.ClientId == client) return row.DeliveryCount;
            return 0;
        }

        public bool IsOpen(NavTripData trip) => !trip.regular || Paid(trip.companyId) >= Threshold;

        public (decimal? lastPayment, decimal? bonus) OfferHistory(NavTripData trip, CareerCatalog catalog)
        {
            if (trip == null || !IsOpen(trip) || string.IsNullOrWhiteSpace(trip.companyId)) return default;
            decimal? last = null;
            foreach (var row in history.Clients)
                if (row.ClientId == trip.companyId) { last = row.LastPaymentPln; break; }
            decimal? bonus = ledger.KnowsRoute(trip.id, catalog.RouteId) ? DeliveryLedger.MemoryBonusGrosz / 100m : null;
            return (last, bonus);
        }

        /// <summary>The better offer of a client, or null when the client has none.</summary>
        public NavTripData RegularOffer(string client)
        {
            foreach (var trip in trips)
                if (trip != null && trip.regular && trip.companyId == client) return trip;
            return null;
        }
    }
}
