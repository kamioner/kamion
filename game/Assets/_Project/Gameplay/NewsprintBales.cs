using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintBales
    {
        public enum Status { Unknown, Incompatible, InvalidData, NegativeNet, Overflow, InsufficientSlots, Fits }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string PointId;
            public readonly long AcceptedGrams;
            public readonly long RejectedInsertGrams;

            public Batch(string id, string pointId, long acceptedGrams, long rejectedInsertGrams)
            {
                Id = id;
                PointId = pointId;
                AcceptedGrams = acceptedGrams;
                RejectedInsertGrams = rejectedInsertGrams;
            }
        }

        public readonly struct Result
        {
            public readonly Status Decision;
            public readonly long FullBales;
            public readonly long RemainderGrams;
            public readonly string NegativeBatchId;

            internal Result(Status decision, long fullBales = 0, long remainderGrams = 0,
                string negativeBatchId = null)
            {
                Decision = decision;
                FullBales = fullBales;
                RemainderGrams = remainderGrams;
                NegativeBatchId = negativeBatchId;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Batch> batches,
            long baleGrams, long returnSlots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            if (batches == null || baleGrams <= 0 || returnSlots < 0)
                return new Result(Status.InvalidData);

            // Validate every batch before accumulation, even if an earlier subtotal would overflow.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string negativeId = null;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.PointId) ||
                    !ids.Add(batch.Id) || batch.AcceptedGrams < 0 || batch.RejectedInsertGrams < 0)
                    return new Result(Status.InvalidData);

                if (batch.RejectedInsertGrams > batch.AcceptedGrams &&
                    (negativeId == null || string.CompareOrdinal(batch.Id, negativeId) < 0))
                    negativeId = batch.Id;
            }
            if (negativeId != null) return new Result(Status.NegativeNet, negativeBatchId: negativeId);

            long total = 0;
            foreach (var batch in batches)
            {
                long net = batch.AcceptedGrams - batch.RejectedInsertGrams;
                if (net > long.MaxValue - total) return new Result(Status.Overflow);
                total += net;
            }

            long full = total / baleGrams;
            return new Result(full <= returnSlots ? Status.Fits : Status.InsufficientSlots,
                full, total % baleGrams);
        }
    }
}
