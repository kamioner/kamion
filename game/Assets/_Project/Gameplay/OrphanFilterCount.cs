using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Unique delivery IDs in two snapshots of OrphanFilter.Rows.</summary>
    public readonly struct OrphanFilterCount
    {
        public int Visible { get; }
        public int Hidden { get; }

        public OrphanFilterCount(string fullProfileId, IReadOnlyList<DeliveryLedger.Delivery> full,
            string visibleProfileId, IReadOnlyList<DeliveryLedger.Delivery> visible)
        {
            if (string.IsNullOrWhiteSpace(fullProfileId))
                throw new ArgumentException("Missing profile ID.", nameof(fullProfileId));
            if (!string.Equals(fullProfileId, visibleProfileId, StringComparison.Ordinal))
                throw new ArgumentException("Profiles differ.", nameof(visibleProfileId));

            var allIds = CollectIds(full, nameof(full));
            var visibleIds = CollectIds(visible, nameof(visible));
            if (!visibleIds.IsSubsetOf(allIds))
                throw new ArgumentException("Delivery outside full report.", nameof(visible));

            Visible = visibleIds.Count;
            Hidden = allIds.Count - Visible;
        }

        static HashSet<Guid> CollectIds(IReadOnlyList<DeliveryLedger.Delivery> rows, string parameter)
        {
            if (rows == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<Guid>();
            foreach (var row in rows)
            {
                if (row == null) throw new ArgumentException("Missing delivery.", parameter);
                ids.Add(row.Id);
            }
            return ids;
        }
    }
}
