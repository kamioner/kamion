using System;

namespace Game.Gameplay
{
    public static class ClientProgress
    {
        /// <summary>Paid deliveries still needed by a catalogue client, including one with no history.</summary>
        public static int Remaining(PaidClients history, string clientId, int threshold)
        {
            if (history == null) throw new ArgumentNullException(nameof(history));
            if (string.IsNullOrWhiteSpace(clientId)) throw new ArgumentException("Missing client ID.", nameof(clientId));
            if (threshold < 0) throw new ArgumentOutOfRangeException(nameof(threshold));

            foreach (var row in history.Clients)
                if (string.Equals(row.ClientId, clientId, StringComparison.Ordinal))
                    return Math.Max(0, threshold - row.DeliveryCount);

            return threshold;
        }
    }
}
