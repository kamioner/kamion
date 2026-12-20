using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Only the loaded trailer travels by rail. Both road legs are supplied by the caller.
    public static class RailPair
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoConnection, Found }

        public readonly struct Terminal
        {
            public readonly string Id;
            public readonly int DeliveryMeters;
            public readonly int PickupMeters;

            public Terminal(string id, int deliveryMeters, int pickupMeters)
            {
                Id = id;
                DeliveryMeters = deliveryMeters;
                PickupMeters = pickupMeters;
            }
        }

        public readonly struct Connection
        {
            public readonly string From;
            public readonly string To;

            public Connection(string from, string to)
            {
                From = from;
                To = to;
            }
        }

        public static (Status Outcome, Connection? Pair, long? RoadMeters) Choose(
            CargoFit.Feature? declared, IReadOnlyList<Terminal> terminals,
            IReadOnlyList<Connection> connections)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, null, null);

            if (terminals == null || connections == null)
                return (Status.InvalidInput, null, null);

            var byId = new Dictionary<string, Terminal>(StringComparer.Ordinal);
            foreach (var terminal in terminals)
            {
                if (string.IsNullOrWhiteSpace(terminal.Id) || terminal.DeliveryMeters < 0 ||
                    terminal.PickupMeters < 0 || !byId.TryAdd(terminal.Id, terminal))
                    return (Status.InvalidInput, null, null);
            }

            Connection? best = null;
            long minimum = long.MaxValue;
            foreach (var link in connections)
            {
                if (link.From == null || link.To == null || link.From == link.To ||
                    !byId.TryGetValue(link.From, out var from) ||
                    !byId.TryGetValue(link.To, out var to))
                    return (Status.InvalidInput, null, null);

                long meters = (long)from.DeliveryMeters + to.PickupMeters;
                if (meters < minimum || (meters == minimum && ComesFirst(link, best.Value)))
                {
                    best = link;
                    minimum = meters;
                }
            }

            if (!best.HasValue) return (Status.NoConnection, null, null);
            return (Status.Found, best, minimum);
        }

        static bool ComesFirst(Connection candidate, Connection current)
        {
            int order = string.CompareOrdinal(candidate.From, current.From);
            return order < 0 || (order == 0 && string.CompareOrdinal(candidate.To, current.To) < 0);
        }
    }
}
