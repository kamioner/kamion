using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourReceipt
    {
        public enum Decision { Accept = 1, Refuse = 2 }

        public readonly struct Entry
        {
            public readonly string ItemId;
            public readonly Decision Action;
            public readonly string SignerId;

            public Entry(string itemId, Decision action, string signerId)
            {
                ItemId = itemId;
                Action = action;
                SignerId = signerId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Refused { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Unreported { get; }
            public IReadOnlyList<string> Conflicts { get; }

            internal Report(List<string> accepted, List<string> refused, List<string> foreign,
                List<string> unreported, List<string> conflicts)
            {
                Accepted = accepted.AsReadOnly();
                Refused = refused.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Unreported = unreported.AsReadOnly();
                Conflicts = conflicts.AsReadOnly();
            }
        }

        // First decision classifies the item. Further signatures agreeing with it
        // have no effect. Report each opposite decision once in first-conflict order.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest, IReadOnlyList<Entry> entries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var remaining = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in manifest)
                if (!ValidId(id) || !remaining.Add(id))
                    throw new ArgumentException("Expected unique, valid item IDs.", nameof(manifest));

            var first = new Dictionary<string, Decision>(StringComparer.Ordinal);
            var disputed = new HashSet<string>(StringComparer.Ordinal);
            var accepted = new List<string>();
            var refused = new List<string>();
            var foreign = new List<string>();
            var conflicts = new List<string>();
            foreach (Entry entry in entries)
            {
                string id = entry.ItemId;
                if (!ValidId(id) || !ValidId(entry.SignerId) ||
                    (entry.Action != Decision.Accept && entry.Action != Decision.Refuse))
                    throw new ArgumentException("Invalid item ID, signer ID or decision.", nameof(entries));

                if (first.TryGetValue(id, out Decision previous))
                {
                    if (previous != entry.Action && disputed.Add(id)) conflicts.Add(id);
                    continue;
                }

                first.Add(id, entry.Action);
                if (!remaining.Remove(id)) foreign.Add(id);
                else if (entry.Action == Decision.Accept) accepted.Add(id);
                else refused.Add(id);
            }

            var unreported = new List<string>(remaining);
            unreported.Sort(StringComparer.Ordinal);
            return (status, new Report(accepted, refused, foreign, unreported, conflicts));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !Array.Exists(id.ToCharArray(), char.IsControl);
    }
}
