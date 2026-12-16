using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Settled payouts in PLN for one profile.</summary>
    public readonly struct PayoutConcentration
    {
        public decimal RoutePayout { get; }
        public decimal CompanyPayout { get; }

        /// <summary>Fraction of company payouts, undefined when their sum is zero.</summary>
        public decimal? Share => CompanyPayout == 0m ? (decimal?)null : RoutePayout / CompanyPayout;

        PayoutConcentration(decimal route, decimal company)
        {
            RoutePayout = route;
            CompanyPayout = company;
        }

        public static PayoutConcentration Calculate(
            IReadOnlyList<DeliveryLedger.Delivery> deliveries, string definitionId)
        {
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing delivery definition.", nameof(definitionId));

            decimal route = 0m, company = 0m;
            for (int i = 0; i < deliveries.Count; i++)
            {
                var delivery = deliveries[i];
                if (!delivery.Payment.HasValue) continue;

                decimal amount = delivery.Payment.Value;
                company += amount;
                if (string.Equals(delivery.DefinitionId, definitionId, StringComparison.Ordinal))
                    route += amount;
            }
            return new PayoutConcentration(route, company);
        }
    }
}
