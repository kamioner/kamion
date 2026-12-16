using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public readonly struct RegionReturnSpan
    {
        public int ReturnIndex { get; }
        public int DistinctRegionCount { get; }

        RegionReturnSpan(int returnIndex, int distinctRegionCount)
        {
            ReturnIndex = returnIndex;
            DistinctRegionCount = distinctRegionCount;
        }

        /// <summary>
        /// First re-entry on a completed delivery, indexed from zero in the original visits.
        /// Returns null if the region was never left or never revisited.
        /// </summary>
        public static RegionReturnSpan? Find(IReadOnlyList<DeliveryReceipt.Visit> visits, string regionId)
        {
            if (visits == null) throw new ArgumentNullException(nameof(visits));
            if (string.IsNullOrWhiteSpace(regionId)) throw new ArgumentException(nameof(regionId));

            bool seen = false;
            HashSet<string> between = null;
            for (int i = 0; i < visits.Count; i++)
            {
                string id = visits[i].RegionId;
                if (id == regionId)
                {
                    if (between != null) return new RegionReturnSpan(i, between.Count);
                    seen = true;
                }
                else if (seen)
                {
                    between ??= new HashSet<string>(StringComparer.Ordinal);
                    between.Add(id);
                }
            }
            return null;
        }
    }
}
