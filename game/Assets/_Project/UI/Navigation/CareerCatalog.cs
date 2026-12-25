using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.Navigation
{
    /// <summary>
    /// Resources/Nav/career.authored.json: names of the clients and courses derived from the surveyed cargo catalogue.
    /// A derived course copies the measured route and dock of its base, so the geometry has one source.
    /// </summary>
    [Serializable]
    public sealed class CareerCatalog
    {
        public const string Schema = "truck-sim-pl/career/1";
        public const string ResourcePath = "Nav/career.authored", TripsPath = "Nav/cargo_trips.authored";

        [Serializable]
        public sealed class Client { public string id, name, about; }

        /// <summary>A better paid course for a regular client. Hidden until enough deliveries are paid.</summary>
        [Serializable]
        public sealed class RegularOffer
        {
            public string id, basedOn, label, cargoPreset;
            public int grossKg, agreedGrosz;
        }

        /// <summary>The last part of a course: the player takes over a loaded rig on the way.</summary>
        [Serializable]
        public sealed class Takeover
        {
            public bool enabled;
            public string id, basedOn, fromTile, label;
            public int agreedGrosz;
            public double startX, startY, pickupX, pickupY;
            public float startYawDeg;
        }

        public string schema;
        public Client[] clients = Array.Empty<Client>();
        public RegularOffer[] regularOffers = Array.Empty<RegularOffer>();
        public Takeover[] takeovers = Array.Empty<Takeover>();

        static CareerCatalog s_Default;
        static NavTripsData s_Trips;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_Default = null; s_Trips = null; }

        public static CareerCatalog LoadDefault()
        {
            if (s_Default != null) return s_Default;
            var asset = Resources.Load<TextAsset>(ResourcePath);
            return s_Default = asset != null ? JsonUtility.FromJson<CareerCatalog>(asset.text) : new CareerCatalog();
        }

        /// <summary>The cargo catalogue with the derived courses. A fresh copy each time; null without the catalogue.</summary>
        public static NavTripsData LoadTrips()
        {
            var asset = Resources.Load<TextAsset>(TripsPath);
            if (asset == null) return null;
            var trips = JsonUtility.FromJson<NavTripsData>(asset.text);
            LoadDefault().Extend(trips);
            return trips;
        }

        /// <summary>Client name for the dispatch board. The payment stays with the catalogue.</summary>
        public static (string client, decimal? paymentPln) Terms(string tripId)
        {
            s_Trips ??= LoadTrips();
            return (LoadDefault().Find(s_Trips?.Find(tripId)?.companyId)?.name, null);
        }

        public Client Find(string id)
        {
            foreach (var client in clients ?? Array.Empty<Client>())
                if (client != null && client.id == id) return client;
            return null;
        }

        // A regular load shares the entire directed route. A takeover starts elsewhere.
        public string RouteId(string id)
        {
            foreach (var offer in regularOffers ?? Array.Empty<RegularOffer>())
                if (offer != null && offer.id == id) return offer.basedOn;
            return id;
        }

        public string PreviewId(string id) => RouteId(id);

        public void Extend(NavTripsData catalog)
        {
            var added = new List<NavTripData>(catalog.trips);
            foreach (var offer in regularOffers ?? Array.Empty<RegularOffer>())
            {
                var trip = Base(catalog, offer.id, offer.basedOn);
                if (trip == null) continue;
                trip.id = offer.id;
                trip.label = offer.label;
                trip.cargoPreset = offer.cargoPreset;
                trip.grossKg = offer.grossKg;
                trip.agreedGrosz = offer.agreedGrosz;
                trip.regular = true;
                added.Add(trip);
            }
            foreach (var takeover in takeovers ?? Array.Empty<Takeover>())
            {
                if (!takeover.enabled) continue;
                var trip = Shorten(catalog, takeover);
                if (trip != null) added.Add(trip);
            }
            catalog.trips = added.ToArray();
        }

        /// <summary>The course from <see cref="Takeover.fromTile"/> to the unchanged dock, or null with a warning.</summary>
        public static NavTripData Shorten(NavTripsData catalog, Takeover takeover)
        {
            var trip = Base(catalog, takeover.id, takeover.basedOn);
            if (trip == null) return null;
            int first = Array.IndexOf(trip.tiles, takeover.fromTile);
            if (first < 0 || trip.joins.Length != trip.tiles.Length - 1)
            {
                Debug.LogWarning($"[CAREER] {takeover.id}: '{takeover.fromTile}' is not on '{takeover.basedOn}'");
                return null;
            }
            trip.id = takeover.id;
            trip.label = takeover.label;
            trip.agreedGrosz = takeover.agreedGrosz;
            trip.tiles = trip.tiles.AsSpan(first).ToArray();
            trip.joins = trip.joins.AsSpan(first).ToArray();
            trip.startX = takeover.startX;
            trip.startY = takeover.startY;
            trip.startYawDeg = takeover.startYawDeg;
            trip.pickupX = takeover.pickupX;
            trip.pickupY = takeover.pickupY;
            return trip;
        }

        static NavTripData Base(NavTripsData catalog, string id, string basedOn)
        {
            var source = catalog.Find(basedOn);
            if (source != null && !string.IsNullOrWhiteSpace(id) && catalog.Find(id) == null) return source.Copy();
            Debug.LogWarning($"[CAREER] '{id}' skipped: missing base '{basedOn}' or duplicate id");
            return null;
        }
    }
}
