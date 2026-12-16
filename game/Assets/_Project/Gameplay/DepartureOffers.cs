using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Historical IDs only. Acceptance requires a separate live availability check.</summary>
    public sealed class DepartureOffers
    {
        public string DeliveryCompanyId { get; }
        public string BaseCompanyId { get; }
        public IReadOnlyList<string> OfferIds { get; }

        public DepartureOffers(BackhaulIndex index, string deliveryCompanyId, string baseCompanyId)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (string.IsNullOrWhiteSpace(deliveryCompanyId))
                throw new ArgumentException("Missing delivery company ID", nameof(deliveryCompanyId));
            if (string.IsNullOrWhiteSpace(baseCompanyId))
                throw new ArgumentException("Missing base company ID", nameof(baseCompanyId));

            DeliveryCompanyId = deliveryCompanyId;
            BaseCompanyId = baseCompanyId;
            // Find returns an immutable route list owned by this version of the index.
            OfferIds = index.Find(deliveryCompanyId, baseCompanyId);
        }
    }
}
