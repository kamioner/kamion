using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailBooking
    {
        public enum State { Hold, Confirmed }
        public enum Outcome { Available, Full, Unknown, Incompatible, InvalidInput }

        // Snapshot for one departure. Both states occupy places during [From, Until).
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Version;
            public readonly State Status;
            public readonly long From, Until;
            public readonly int Places;

            public Entry(string id, long version, State status, long from, long until, int places)
            {
                Id = id;
                Version = version;
                Status = status;
                From = from;
                Until = until;
                Places = places;
            }
        }

        public static (Outcome Status, int? Free) Check(CargoFit.Feature? declared,
            int capacity, long now, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null);
            if (capacity < 0 || now < 0 || entries == null) return (Outcome.InvalidInput, null);

            var latest = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var seen = new HashSet<(string, long)>();
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || entry.Version < 0 ||
                    (entry.Status != State.Hold && entry.Status != State.Confirmed) ||
                    entry.From < 0 || entry.Until <= entry.From || entry.Places <= 0 ||
                    !seen.Add((entry.Id, entry.Version)))
                    return (Outcome.InvalidInput, null);

                if (!latest.TryGetValue(entry.Id, out var previous) || entry.Version > previous.Version)
                    latest[entry.Id] = entry;
            }

            // Select versions before filtering time. Expiry never revives an older hold.
            int free = capacity;
            foreach (var entry in latest.Values)
            {
                if (now < entry.From || now >= entry.Until) continue;
                if (entry.Places > free) return (Outcome.InvalidInput, null);
                free -= entry.Places;
            }
            return (free == 0 ? Outcome.Full : Outcome.Available, free);
        }
    }
}
