using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryStacks
    {
        public enum Outcome { Ready, InvalidData, Infeasible, Unknown, Incompatible }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Crates;
            public readonly int CrateHeightMm, CratesPerLayer, VarietyLayerLimit;

            public Batch(string id, long crates, int crateHeightMm, int cratesPerLayer, int varietyLayerLimit)
            {
                Id = id;
                Crates = crates;
                CrateHeightMm = crateHeightMm;
                CratesPerLayer = cratesPerLayer;
                VarietyLayerLimit = varietyLayerLimit;
            }
        }

        public readonly struct Stack
        {
            public readonly string BatchId;
            public readonly int LayersPerPallet, LastLayerCrates;
            public readonly long Pallets;

            internal Stack(Batch batch, int layers)
            {
                BatchId = batch.Id;
                LayersPerPallet = layers;
                // Zero-based last crate keeps exact multiples full, even at long.MaxValue.
                long last = batch.Crates - 1;
                Pallets = last / batch.CratesPerLayer / layers + 1;
                LastLayerCrates = (int)(last % batch.CratesPerLayer) + 1;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<CargoFit.Feature> Missing { get; }
            public IReadOnlyList<Stack> Stacks { get; }
            public long? TotalPallets { get; }

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing,
                IReadOnlyList<Stack> stacks = null, long? total = null)
            {
                Status = status;
                Missing = missing;
                Stacks = stacks ?? Array.Empty<Stack>();
                TotalPallets = total;
            }
        }

        // Height includes the pallet base. Batches never share a pallet.
        public static Result Calculate(CargoFit.Feature? declared, int heightLimitMm,
            int baseHeightMm, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Unknown
                    ? Outcome.Unknown : Outcome.Incompatible, fit.Missing);

            if (heightLimitMm <= 0 || baseHeightMm <= 0 || batches == null || batches.Count == 0)
                return new Result(Outcome.InvalidData, fit.Missing);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Id.Trim() != batch.Id ||
                    !ids.Add(batch.Id) || batch.Crates <= 0 || batch.CrateHeightMm <= 0 ||
                    batch.CratesPerLayer <= 0 || batch.VarietyLayerLimit <= 0)
                    return new Result(Outcome.InvalidData, fit.Missing);
            }

            int availableMm = heightLimitMm - baseHeightMm;
            var stacks = new List<Stack>(batches.Count);
            long total = 0;
            foreach (var batch in batches)
            {
                int layers = Math.Min(availableMm / batch.CrateHeightMm, batch.VarietyLayerLimit);
                if (layers < 1)
                    return new Result(Outcome.Infeasible, fit.Missing);

                var stack = new Stack(batch, layers);
                if (stack.Pallets > long.MaxValue - total)
                    return new Result(Outcome.InvalidData, fit.Missing);
                total += stack.Pallets;
                stacks.Add(stack);
            }

            stacks.Sort((a, b) => string.CompareOrdinal(a.BatchId, b.BatchId));
            return new Result(Outcome.Ready, fit.Missing, stacks.AsReadOnly(), total);
        }
    }
}
