using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReturnChoiceFallback
    {
        public enum Status { NoMatch, DifferentPair, Suggested }

        /// <summary>Suggests a saved ID in player order. Acceptance still requires a live check.</summary>
        public static (Status Status, string OfferId) Suggest(DepartureOffers saved,
            DepartureOffers current, IReadOnlyList<string> preferences)
        {
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (preferences == null) throw new ArgumentNullException(nameof(preferences));

            if (saved.DeliveryCompanyId != current.DeliveryCompanyId ||
                saved.BaseCompanyId != current.BaseCompanyId)
                return (Status.DifferentPair, null);

            var available = new HashSet<string>(saved.OfferIds, StringComparer.Ordinal);
            available.IntersectWith(current.OfferIds);
            foreach (var id in preferences)
                if (available.Contains(id))
                    return (Status.Suggested, id);

            return (Status.NoMatch, null);
        }
    }
}
