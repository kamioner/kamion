using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BayClosureImpact
    {
        public readonly struct Result
        {
            public readonly string RigId;
            public readonly int Before;
            public readonly int After;
            public bool LostLastOption => Before > 0 && After == 0;

            internal Result(string rigId, int before, int after)
            {
                RigId = rigId;
                Before = before;
                After = after;
            }
        }

        // Bays are initially available. Each rig is evaluated independently in input order.
        // Dimensions and total margin per axis are in metres. IDs use ordinal comparison.
        public static IReadOnlyList<Result> Evaluate(
            IReadOnlyList<(string Id, double Length, double Width)> rigs,
            IReadOnlyList<(string Id, double Length, double Width)> bays,
            IEnumerable<string> closedBayIds, double margin)
        {
            if (closedBayIds == null) throw new ArgumentNullException(nameof(closedBayIds));
            if (!double.IsFinite(margin) || margin < 0)
                throw new ArgumentOutOfRangeException(nameof(margin));

            Validate(rigs, nameof(rigs));
            var bayIds = Validate(bays, nameof(bays));
            var closed = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in closedBayIds)
            {
                if (!bayIds.Contains(id))
                    throw new ArgumentException($"Missing or unknown bay ID '{id}'.", nameof(closedBayIds));
                closed.Add(id);
            }

            var results = new List<Result>(rigs.Count);
            foreach (var rig in rigs)
            {
                int before = 0, after = 0;
                foreach (var bay in bays)
                {
                    if (!TruckBayFit.Fits(bay.Length, bay.Width, rig.Length, rig.Width, margin))
                        continue;
                    before++;
                    if (!closed.Contains(bay.Id)) after++;
                }
                results.Add(new Result(rig.Id, before, after));
            }
            return results.AsReadOnly();
        }

        static HashSet<string> Validate(IReadOnlyList<(string Id, double Length, double Width)> items,
            string parameter)
        {
            if (items == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException($"Missing or duplicate ID '{item.Id}'.", parameter);
                if (!double.IsFinite(item.Length) || item.Length <= 0 ||
                    !double.IsFinite(item.Width) || item.Width <= 0)
                    throw new ArgumentException($"Invalid dimensions for '{item.Id}'.", parameter);
            }
            return ids;
        }
    }
}
