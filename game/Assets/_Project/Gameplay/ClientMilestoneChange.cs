using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public readonly struct ClientMilestoneChange
    {
        public string ClientId { get; }
        public Guid? UnlockingDeliveryId { get; }

        ClientMilestoneChange(string clientId, Guid? unlockingDeliveryId)
        {
            ClientId = clientId;
            UnlockingDeliveryId = unlockingDeliveryId;
        }

        /// <summary>Compare consecutive snapshots keyed by ordinal client ID.
        /// Use the current snapshot as the baseline for the next comparison.</summary>
        public static IReadOnlyList<ClientMilestoneChange> Compare(
            string previousProfileId, int previousThreshold, IReadOnlyDictionary<string, ClientUnlockEvidence> previous,
            string currentProfileId, int currentThreshold, IReadOnlyDictionary<string, ClientUnlockEvidence> current)
        {
            if (string.IsNullOrWhiteSpace(previousProfileId) ||
                !string.Equals(previousProfileId, currentProfileId, StringComparison.Ordinal) ||
                previousThreshold != currentThreshold || currentThreshold <= 0 ||
                previous == null || current == null)
                return Array.Empty<ClientMilestoneChange>();

            var changes = new List<ClientMilestoneChange>();
            foreach (var pair in current)
            {
                if (pair.Value?.Remaining == 0 &&
                    previous.TryGetValue(pair.Key, out var before) && before?.Remaining > 0)
                    changes.Add(new ClientMilestoneChange(pair.Key, pair.Value.UnlockingDeliveryId));
            }
            return changes.AsReadOnly();
        }
    }
}
