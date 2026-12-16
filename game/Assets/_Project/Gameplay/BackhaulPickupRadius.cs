using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BackhaulPickupRadius
    {
        /// <summary>
        /// Use the availability snapshot for the requested simulation instant.
        /// Returns null if no pickup qualifies. Equal distances keep the first match.
        /// </summary>
        public static (string CompanyId, double DistanceKm, IReadOnlyList<string> OfferIds)? Find(
            BackhaulIndex index, string baseCompanyId,
            IEnumerable<(string CompanyId, double DistanceKm)> pickups, double radiusKm)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (pickups == null) throw new ArgumentNullException(nameof(pickups));
            if (string.IsNullOrWhiteSpace(baseCompanyId))
                throw new ArgumentException("Missing base company ID", nameof(baseCompanyId));
            if (!(radiusKm >= 0) || double.IsInfinity(radiusKm))
                throw new ArgumentOutOfRangeException(nameof(radiusKm));

            (string CompanyId, double DistanceKm, IReadOnlyList<string> OfferIds)? best = null;
            foreach (var pickup in pickups)
            {
                double km = pickup.DistanceKm;
                if (!(km >= 0 && km <= radiusKm) || (best.HasValue && km >= best.Value.DistanceKm))
                    continue;

                var ids = index.Find(pickup.CompanyId, baseCompanyId);
                if (ids.Count > 0)
                    best = (pickup.CompanyId, km, ids);
            }
            return best;
        }
    }
}
