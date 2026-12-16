using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptRegionRuns
    {
        /// <summary>Zero-based, inclusive bounds in the original receipt.</summary>
        public readonly struct Run
        {
            public string RegionId { get; }
            public int FirstIndex { get; }
            public int LastIndex { get; }
            public string FirstLabel { get; }
            public string LastLabel { get; }

            internal Run(IReadOnlyList<DeliveryReceipt.Visit> visits, int first, int last)
            {
                RegionId = visits[first].RegionId;
                FirstIndex = first;
                LastIndex = last;
                FirstLabel = visits[first].Label;
                LastLabel = visits[last].Label;
            }
        }

        public static IReadOnlyList<Run> Build(DeliveryReceipt receipt)
        {
            var visits = receipt.Visits;
            if (visits.Count == 0) return Array.Empty<Run>();

            var runs = new List<Run>();
            int first = 0;
            for (int i = 1; i < visits.Count; i++)
            {
                if (visits[i].RegionId == visits[first].RegionId) continue;
                runs.Add(new Run(visits, first, i - 1));
                first = i;
            }
            runs.Add(new Run(visits, first, visits.Count - 1));
            return runs.AsReadOnly();
        }
    }
}
