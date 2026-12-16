using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NextClientMilestone
    {
        /// <summary>All client IDs tied for the fewest outstanding deliveries in one profile.</summary>
        public static IReadOnlyList<string> Find(IReadOnlyDictionary<string, ClientUnlockEvidence> evidence)
        {
            if (evidence == null || evidence.Count == 0) return Array.Empty<string>();

            var ids = new List<string>();
            int minimum = int.MaxValue;
            foreach (var pair in evidence)
            {
                int remaining = pair.Value?.Remaining ?? 0;
                if (remaining <= 0 || remaining > minimum) continue;
                if (remaining < minimum)
                {
                    ids.Clear();
                    minimum = remaining;
                }
                ids.Add(pair.Key);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }
    }
}
