using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Unrounded approach costs for the supplied set of deliveries.</summary>
    public sealed class ApproachCostTotals
    {
        public decimal OverrunsPln { get; }
        public decimal SavingsPln { get; }
        /// <summary>Positive for a net overrun. Null when no comparison is available.</summary>
        public decimal? BalancePln { get; }
        public IReadOnlyList<Guid> MissingDeliveryIds { get; }

        public ApproachCostTotals(IReadOnlyDictionary<Guid, ApproachVariance> byDelivery)
        {
            if (byDelivery == null) throw new ArgumentNullException(nameof(byDelivery));

            var missing = new List<Guid>();
            foreach (var entry in byDelivery)
            {
                if (!(entry.Value.DifferencePln is decimal difference))
                    missing.Add(entry.Key);
                else if (difference > 0m)
                    OverrunsPln += difference;
                else
                    SavingsPln -= difference;
            }

            if (missing.Count < byDelivery.Count)
                BalancePln = OverrunsPln - SavingsPln;
            MissingDeliveryIds = missing.AsReadOnly();
        }
    }
}
