using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetShade
    {
        public enum Status { InvalidData, Unknown, Incompatible, Shortage, Ready }

        public readonly struct Batch
        {
            public readonly string Id, PatternId;
            public readonly long Stock, Reserved, Blocked;

            // All quantities count packs. Reserved and blocked packs are disjoint.
            public Batch(string id, string patternId, long stock, long reserved, long blocked)
            {
                Id = id;
                PatternId = patternId;
                Stock = stock;
                Reserved = reserved;
                Blocked = blocked;
            }
        }

        public readonly struct Plan
        {
            public readonly string BatchId;
            public readonly long Packs, Remaining;

            internal Plan(string batchId, long packs, long remaining)
            {
                BatchId = batchId;
                Packs = packs;
                Remaining = remaining;
            }
        }

        public static (Status Status, Plan? Plan, long Shortfall, string BestBatchId) Select(
            CargoFit.Feature? declared, string patternId, long packs, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, 0, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, 0, null);

            if (string.IsNullOrWhiteSpace(patternId) || packs <= 0 || batches == null)
                return (Status.InvalidData, null, 0, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestFree = 0;
            foreach (var batch in batches)
            {
                // Validate by subtraction so even invalid totals cannot overflow.
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    string.IsNullOrWhiteSpace(batch.PatternId) || batch.Stock < 0 ||
                    batch.Reserved < 0 || batch.Reserved > batch.Stock ||
                    batch.Blocked < 0 || batch.Blocked > batch.Stock - batch.Reserved)
                    return (Status.InvalidData, null, 0, null);

                if (batch.PatternId != patternId) continue;
                long free = batch.Stock - batch.Reserved - batch.Blocked;
                bool better = bestFree < packs
                    ? free > bestFree
                    : free >= packs && free < bestFree;
                if (bestId == null || better ||
                    (free == bestFree && string.CompareOrdinal(batch.Id, bestId) < 0))
                {
                    bestFree = free;
                    bestId = batch.Id;
                }
            }

            if (bestFree < packs)
                return (Status.Shortage, null, packs - bestFree, bestId);
            return (Status.Ready, new Plan(bestId, packs, bestFree - packs), 0, bestId);
        }
    }
}
