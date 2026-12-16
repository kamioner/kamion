using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DepartureRetention
    {
        /// <summary>False for a different directed pair. A valid comparison may yield no IDs.</summary>
        public static bool TryFind(DepartureOffers before, DepartureOffers current,
            out IReadOnlyList<string> retained)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (current == null) throw new ArgumentNullException(nameof(current));

            if (before.DeliveryCompanyId != current.DeliveryCompanyId ||
                before.BaseCompanyId != current.BaseCompanyId)
            {
                retained = Array.Empty<string>();
                return false;
            }

            var remaining = new HashSet<string>(current.OfferIds, StringComparer.Ordinal);
            var ids = new List<string>();
            foreach (var id in before.OfferIds)
                if (remaining.Remove(id)) ids.Add(id);

            retained = ids.AsReadOnly();
            return true;
        }
    }
}
