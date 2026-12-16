using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RouteRepeatDistance
    {
        public readonly struct Entry
        {
            public Guid DeliveryId { get; }
            public Guid? PreviousId { get; }
            public int? InterveningCount { get; }

            internal Entry(Guid id, Guid? previousId, int? interveningCount)
            {
                DeliveryId = id;
                PreviousId = previousId;
                InterveningCount = interveningCount;
            }
        }

        /// <summary>
        /// Supply acceptance IDs separately because settlement reorders the ledger.
        /// Both nullable fields are absent on the first occurrence of a route.
        /// </summary>
        public static Entry[] Calculate(IReadOnlyList<Guid> acceptanceOrder,
            IReadOnlyDictionary<Guid, DeliveryLedger.Delivery> deliveriesById)
        {
            if (acceptanceOrder == null) throw new ArgumentNullException(nameof(acceptanceOrder));
            if (deliveriesById == null) throw new ArgumentNullException(nameof(deliveriesById));

            var result = new Entry[acceptanceOrder.Count];
            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < result.Length; i++)
            {
                Guid id = acceptanceOrder[i];
                string route = deliveriesById[id].DefinitionId;
                result[i] = last.TryGetValue(route, out int previous)
                    ? new Entry(id, result[previous].DeliveryId, i - previous - 1)
                    : new Entry(id, null, null);
                last[route] = i;
            }
            return result;
        }
    }
}
