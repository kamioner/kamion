using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BookRelayMidnight
    {
        public enum Kind { Dispatch, Receipt }

        // One crate ID identifies one transfer. Both events name the destination.
        public readonly struct Entry
        {
            public readonly string CrateId;
            public readonly string DestinationId;
            public readonly long Minute;
            public readonly Kind Action;

            public Entry(string crateId, string destinationId, long minute, Kind action)
            {
                CrateId = crateId;
                DestinationId = destinationId;
                Minute = minute;
                Action = action;
            }
        }

        // Minute zero is midnight. Validate the entire chronological log, including
        // later receipts. Equal-minute events retain the caller's sequence.
        public static (CargoFit.Verdict Status, IReadOnlyList<Entry> InTransit) Report(
            CargoFit.Feature? declared, long midnight, IEnumerable<Entry> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (midnight < 0 || midnight % (24 * 60) != 0)
                throw new ArgumentOutOfRangeException(nameof(midnight));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var sent = new Dictionary<string, string>(StringComparer.Ordinal);
            var received = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Entry>();
            var closed = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var entry in events)
            {
                if (!ValidId(entry.CrateId) || !ValidId(entry.DestinationId))
                    throw new ArgumentException("Invalid crate or destination ID.", nameof(events));
                if (entry.Minute < previous)
                    throw new ArgumentOutOfRangeException(nameof(events), "Expected nonnegative chronological minutes.");
                previous = entry.Minute;

                switch (entry.Action)
                {
                    case Kind.Dispatch:
                        if (!sent.TryAdd(entry.CrateId, entry.DestinationId))
                            throw new ArgumentException("Duplicate dispatch.", nameof(events));
                        if (entry.Minute < midnight) candidates.Add(entry);
                        break;
                    case Kind.Receipt:
                        if (!sent.TryGetValue(entry.CrateId, out var destination) ||
                            destination != entry.DestinationId || !received.Add(entry.CrateId))
                            throw new ArgumentException("Unmatched or duplicate receipt.", nameof(events));
                        if (entry.Minute < midnight) closed.Add(entry.CrateId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(events), "Unknown action.");
                }
            }

            // Stable ordering keeps dispatch order within each destination.
            return (fit.Status, candidates.Where(e => !closed.Contains(e.CrateId))
                .OrderBy(e => e.DestinationId, StringComparer.Ordinal).ToList().AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !id.Any(char.IsControl);
    }
}
