using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Only the signatures referenced by the unused TripNetSummary are needed.
    public class DeliveryReceipt
    {
        public decimal? Payment => throw new NotSupportedException();
        public Guid DeliveryId => throw new NotSupportedException();
    }

    public class EconomySettings
    {
        public string Currency => throw new NotSupportedException();
    }

    public class FuelLedger
    {
        public class Snapshot
        {
            public decimal? Profit(DeliveryReceipt delivery) => throw new NotSupportedException();
            public IEnumerable<(Guid DeliveryId, decimal Cost)> Costs => throw new NotSupportedException();
        }
    }
}
