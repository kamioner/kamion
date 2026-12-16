using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>First paid delivery in journal order after one or more full days without one.</summary>
    public readonly struct DeliveryAfterGap
    {
        public Guid DeliveryId { get; }
        public int GapDays { get; }

        private DeliveryAfterGap(Guid deliveryId, int gapDays)
        {
            DeliveryId = deliveryId;
            GapDays = gapDays;
        }

        public static IReadOnlyList<DeliveryAfterGap> Find(
            IEnumerable<CompanyDaySeries.Day> days, ISet<Guid> paidDeliveryIds)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));
            if (paidDeliveryIds == null) throw new ArgumentNullException(nameof(paidDeliveryIds));

            var results = new List<DeliveryAfterGap>();
            int? previousDay = null;
            int? lastPaidDay = null;
            foreach (var day in days)
            {
                if (day == null || (previousDay.HasValue && day.SimulationDay != previousDay.Value + 1))
                    throw new ArgumentException("Expected consecutive simulation days.", nameof(days));

                previousDay = day.SimulationDay;
                foreach (var id in day.EventIds)
                {
                    if (!paidDeliveryIds.Contains(id)) continue;

                    if (lastPaidDay.HasValue)
                    {
                        int gap = day.SimulationDay - lastPaidDay.Value - 1;
                        if (gap > 0) results.Add(new DeliveryAfterGap(id, gap));
                    }
                    lastPaidDay = day.SimulationDay;
                    break;
                }
            }
            return results.AsReadOnly();
        }
    }
}
