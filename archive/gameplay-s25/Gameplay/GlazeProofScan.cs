using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeProofScan
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public enum Kind { Accepted, Foreign, OtherSite, Duplicate }

        public sealed class Report
        {
            public IReadOnlyList<(string Id, Kind Kind)> Events { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Report(List<(string, Kind)> events, List<string> missing)
            {
                Events = events.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // A blocked course has no report. Invalid input on a compatible course throws.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, string recipientId,
            IEnumerable<Pallet> manifest, IEnumerable<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            RequireId(recipientId, nameof(recipientId));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var recipients = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pallet in manifest)
            {
                RequireId(pallet.Id, nameof(manifest));
                RequireId(pallet.RecipientId, nameof(manifest));
                if (!recipients.TryAdd(pallet.Id, pallet.RecipientId))
                    throw new ArgumentException("Duplicate pallet ID.", nameof(manifest));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(string, Kind)>();
            foreach (string id in scans)
            {
                RequireId(id, nameof(scans));
                if (events.Count == int.MaxValue) throw new OverflowException();

                Kind kind;
                if (!seen.Add(id)) kind = Kind.Duplicate;
                else if (!recipients.TryGetValue(id, out string destination)) kind = Kind.Foreign;
                else if (destination != recipientId) kind = Kind.OtherSite;
                else kind = Kind.Accepted;
                events.Add((id, kind));
            }

            var missing = new List<string>();
            foreach (var entry in recipients)
                if (entry.Value == recipientId && !seen.Contains(entry.Key))
                    missing.Add(entry.Key);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(events, missing));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Expected a non-blank ID.", parameter);
        }
    }
}
