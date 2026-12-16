using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Snapshot of the highest unrounded rate and clients without driving time.</summary>
    public sealed class ClientRateLeaders
    {
        public decimal? HighestPlnPerHour { get; }
        public IReadOnlyList<string> LeaderIds { get; }
        public IReadOnlyList<string> WithoutDrivingTimeIds { get; }

        public ClientRateLeaders(IReadOnlyDictionary<string, ClientDrivingEarnings.Total> clients)
        {
            if (clients == null) throw new ArgumentNullException(nameof(clients));

            var leaders = new List<string>();
            var missing = new List<string>();
            foreach (var client in clients)
            {
                var rate = client.Value.PlnPerHour;
                if (!rate.HasValue)
                {
                    missing.Add(client.Key);
                    continue;
                }

                if (!HighestPlnPerHour.HasValue || rate.Value > HighestPlnPerHour.Value)
                {
                    HighestPlnPerHour = rate;
                    leaders.Clear();
                }
                if (rate == HighestPlnPerHour)
                    leaders.Add(client.Key);
            }

            leaders.Sort(StringComparer.Ordinal);
            missing.Sort(StringComparer.Ordinal);
            LeaderIds = leaders.AsReadOnly();
            WithoutDrivingTimeIds = missing.AsReadOnly();
        }
    }
}
