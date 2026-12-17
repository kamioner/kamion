using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptReceiptRevision
    {
        public readonly struct Revision
        {
            public readonly string Id;
            public readonly string PreviousId;
            public readonly bool Signed;

            public Revision(string id, string previousId, bool signed)
            {
                Id = id;
                PreviousId = previousId;
                Signed = signed;
            }
        }

        [Flags]
        public enum Issue { None = 0, InvalidInput = 1, Fork = 2, Cycle = 4, Orphan = 8 }

        // One delivery. Only a complete, unambiguous chain has a current receipt.
        public static (CargoFit.Verdict Fit, Issue Issues, string CurrentId) Resolve(
            CargoFit.Feature? declared, string originalId, IReadOnlyList<Revision> revisions,
            int maxSigned)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Issue.None, null);
            if (string.IsNullOrWhiteSpace(originalId) || revisions == null || maxSigned < 0)
                return (fit, Issue.InvalidInput, null);

            var ids = StringComparer.Ordinal;
            var parent = new Dictionary<string, string>(ids);
            var next = new Dictionary<string, string>(ids);
            var issues = Issue.None;
            foreach (var row in revisions)
            {
                if (!row.Signed) continue;
                if (parent.Count >= maxSigned || string.IsNullOrWhiteSpace(row.Id) ||
                    string.IsNullOrWhiteSpace(row.PreviousId) || ids.Equals(row.Id, originalId) ||
                    parent.ContainsKey(row.Id))
                    return (fit, Issue.InvalidInput, null);

                parent.Add(row.Id, row.PreviousId);
                if (next.ContainsKey(row.PreviousId)) issues |= Issue.Fork;
                else next.Add(row.PreviousId, row.Id);
            }

            // Follow predecessors in every component, including disconnected cycles.
            var done = new HashSet<string>(ids) { originalId };
            var path = new HashSet<string>(ids);
            foreach (var start in parent.Keys)
            {
                if (done.Contains(start)) continue;
                var node = start;
                while (!done.Contains(node))
                {
                    if (!path.Add(node))
                    {
                        issues |= Issue.Cycle;
                        break;
                    }
                    if (!parent.TryGetValue(node, out node))
                    {
                        issues |= Issue.Orphan;
                        break;
                    }
                }
                done.UnionWith(path);
                path.Clear();
            }

            if (issues != Issue.None) return (fit, issues, null);
            var current = originalId;
            while (next.TryGetValue(current, out var successor)) current = successor;
            return (fit, Issue.None, current);
        }
    }
}
