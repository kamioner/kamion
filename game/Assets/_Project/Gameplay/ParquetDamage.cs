using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetDamage
    {
        public enum Status { Unknown, Incompatible, InvalidData, Shortage, Complete }

        public sealed class Pack
        {
            public readonly string Id;
            public readonly string BatchId;
            public readonly long Pieces;
            // Each entry is one reported defect. Piece numbers start at one.
            public readonly IReadOnlyList<long> DamagedNumbers;

            public Pack(string id, string batchId, long pieces, IReadOnlyList<long> damagedNumbers)
            {
                Id = id;
                BatchId = batchId;
                Pieces = pieces;
                DamagedNumbers = damagedNumbers;
            }
        }

        public readonly struct Need
        {
            public readonly string BatchId;
            public readonly long Pieces;

            public Need(string batchId, long pieces)
            {
                BatchId = batchId;
                Pieces = pieces;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Usable;
            public readonly long Missing;

            internal Batch(string id, long usable, long required)
            {
                Id = id;
                Usable = usable;
                Missing = Math.Max(0L, required - usable);
            }
        }

        // Include both unrequested stock and requests with no stock.
        public static (Status Status, IReadOnlyList<Batch> Plan) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pack> packs, IReadOnlyList<Need> needs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (packs == null || needs == null) return (Status.InvalidData, null);

            var required = new Dictionary<string, long>(StringComparer.Ordinal);
            var usable = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var need in needs)
            {
                if (string.IsNullOrWhiteSpace(need.BatchId) || need.Pieces < 0 ||
                    required.ContainsKey(need.BatchId))
                    return (Status.InvalidData, null);
                required.Add(need.BatchId, need.Pieces);
                usable.Add(need.BatchId, 0);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pack in packs)
            {
                if (pack == null || string.IsNullOrWhiteSpace(pack.Id) || !ids.Add(pack.Id) ||
                    string.IsNullOrWhiteSpace(pack.BatchId) || pack.Pieces <= 0 ||
                    pack.DamagedNumbers == null)
                    return (Status.InvalidData, null);

                var damaged = new HashSet<long>();
                foreach (long number in pack.DamagedNumbers)
                {
                    if (number < 1 || number > pack.Pieces) return (Status.InvalidData, null);
                    damaged.Add(number);
                }
                long good = pack.Pieces - damaged.Count;
                usable.TryGetValue(pack.BatchId, out long previous);
                if (good > long.MaxValue - previous) return (Status.InvalidData, null);
                usable[pack.BatchId] = previous + good;
            }

            var plan = new List<Batch>(usable.Count);
            var status = Status.Complete;
            foreach (var entry in usable)
            {
                required.TryGetValue(entry.Key, out long target);
                var batch = new Batch(entry.Key, entry.Value, target);
                if (batch.Missing > 0) status = Status.Shortage;
                plan.Add(batch);
            }
            return (status, plan.AsReadOnly());
        }
    }
}
