using System;
using System.Linq;

namespace Game.Gameplay
{
    public static class PendingByRoute
    {
        /// <summary>Identyfikatory nierozliczonych kursów według DefinitionId, w kolejności księgi.</summary>
        public static ILookup<string, Guid> Build(DeliveryLedger.Snapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));

            return snapshot.Deliveries
                .Where(delivery => !delivery.Payment.HasValue && !delivery.IsAbandoned)
                .ToLookup(delivery => delivery.DefinitionId, delivery => delivery.Id, StringComparer.Ordinal);
        }
    }
}
