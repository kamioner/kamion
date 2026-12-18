using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomYarn
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string ColorId;
            public readonly int GramsPerSkein;
            public readonly int Available;

            public Batch(string id, string colorId, int gramsPerSkein, int available)
            {
                Id = id;
                ColorId = colorId;
                GramsPerSkein = gramsPerSkein;
                Available = available;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Planned }

        public readonly struct Result
        {
            public readonly Outcome Status;
            // On failure this identifies the closest batch, never a partial shipment.
            public readonly string BatchId;
            public readonly int Skeins;
            public readonly long ShippedGrams;
            public readonly long ExcessGrams;
            public readonly long ShortageGrams;

            internal Result(Outcome status, string batchId, int skeins, long shipped,
                long excess, long shortage)
            {
                Status = status;
                BatchId = batchId;
                Skeins = skeins;
                ShippedGrams = shipped;
                ExcessGrams = excess;
                ShortageGrams = shortage;
            }
        }

        public static (CargoFit.Verdict Verdict, Result? Operation) Plan(
            CargoFit.Feature? declared, string colorId, long requestedGrams, IReadOnlyList<Batch> batches)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (string.IsNullOrWhiteSpace(colorId) || requestedGrams <= 0 || batches == null)
                return (verdict, default(Result));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Outcome.Infeasible, null, 0, 0, 0, requestedGrams);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    string.IsNullOrWhiteSpace(batch.ColorId) ||
                    batch.GramsPerSkein <= 0 || batch.Available < 0)
                    return (verdict, default(Result));

                if (batch.ColorId != colorId)
                    continue;

                // Both factors are nonnegative Int32, so the product fits Int64.
                long stock = (long)batch.Available * batch.GramsPerSkein;
                if (stock < requestedGrams)
                {
                    long shortage = requestedGrams - stock;
                    if (best.Status == Outcome.Infeasible &&
                        (best.BatchId == null || shortage < best.ShortageGrams ||
                         (shortage == best.ShortageGrams && string.CompareOrdinal(batch.Id, best.BatchId) < 0)))
                        best = new Result(Outcome.Infeasible, batch.Id, 0, 0, 0, shortage);
                    continue;
                }

                // Ceiling division without adding to the request. Count cannot exceed Available.
                int count = checked((int)(1 + (requestedGrams - 1) / batch.GramsPerSkein));
                long shipped = (long)count * batch.GramsPerSkein;
                long excess = shipped - requestedGrams;
                if (best.Status != Outcome.Planned || excess < best.ExcessGrams ||
                    (excess == best.ExcessGrams && (count < best.Skeins ||
                     (count == best.Skeins && string.CompareOrdinal(batch.Id, best.BatchId) < 0))))
                    best = new Result(Outcome.Planned, batch.Id, count, shipped, excess, 0);
            }
            return (verdict, best);
        }
    }
}
