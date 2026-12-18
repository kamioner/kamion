using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoBay
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Available }

        public readonly struct Bay
        {
            public readonly string Id;
            public readonly IReadOnlyList<(long Start, long End)> Blocks;

            public Bay(string id, IReadOnlyList<(long Start, long End)> blocks)
            {
                Id = id;
                Blocks = blocks;
            }
        }

        // Absolute simulation minutes, half-open intervals. Only Available carries a slot.
        public static (Status Outcome, (string BayId, long Start, long End)? Slot) FindEarliest(
            CargoFit.Feature? declared, long ready, long open, long close, long duration,
            IReadOnlyList<Bay> bays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (ready < 0 || open < 0 || close <= open || duration <= 0 || bays == null)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            (string BayId, long Start, long End)? best = null;
            foreach (var bay in bays)
            {
                if (string.IsNullOrWhiteSpace(bay.Id) || bay.Id.Trim() != bay.Id ||
                    !ids.Add(bay.Id) || bay.Blocks == null)
                    return (Status.InvalidData, null);

                var blocks = new List<(long Start, long End)>(bay.Blocks);
                foreach (var block in blocks)
                    if (block.Start < 0 || block.End <= block.Start)
                        return (Status.InvalidData, null);

                blocks.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(ready, open);
                foreach (var block in blocks)
                {
                    if (block.Start - start >= duration) break;
                    // The running maximum merges overlaps, including nested blocks.
                    start = Math.Max(start, block.End);
                }

                // Check remaining space before addition, even at long.MaxValue.
                if (close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(bay.Id, best.Value.BayId) < 0))
                    best = (bay.Id, start, start + duration);
            }

            return (best.HasValue ? Status.Available : Status.Infeasible, best);
        }
    }
}
