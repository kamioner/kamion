using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicLayers
    {
        public enum Outcome { Skipped, InvalidData, NoFit, Planned }

        public readonly struct Definition
        {
            public readonly string Id;
            public readonly long CartonsPerLayer, LayerMm, CartonGrams, TareGrams, BaseMm;
            public readonly long MaxGrossGrams, MaxHeightMm;

            public Definition(string id, long cartonsPerLayer, long layerMm, long cartonGrams,
                long tareGrams, long baseMm, long maxGrossGrams, long maxHeightMm)
            {
                Id = id;
                CartonsPerLayer = cartonsPerLayer;
                LayerMm = layerMm;
                CartonGrams = cartonGrams;
                TareGrams = tareGrams;
                BaseMm = baseMm;
                MaxGrossGrams = maxGrossGrams;
                MaxHeightMm = maxHeightMm;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && CartonsPerLayer > 0 &&
                LayerMm > 0 && CartonGrams > 0 && TareGrams >= 0 && BaseMm >= 0 &&
                MaxGrossGrams > 0 && MaxHeightMm > 0;

            internal long Capacity()
            {
                if (MaxGrossGrams <= TareGrams || MaxHeightMm <= BaseMm) return 0;
                long byMass = (MaxGrossGrams - TareGrams) / CartonGrams;
                long layers = (MaxHeightMm - BaseMm) / LayerMm;
                // Multiply only when the product cannot exceed the mass bound.
                return layers > byMass / CartonsPerLayer ? byMass : checked(layers * CartonsPerLayer);
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly string Id;
            public readonly long Capacity, Pallets, LastCartons, LastFullLayers;
            // Zero means the last pallet ends with a complete layer.
            public readonly long LastPartialCartons;

            internal Result(CargoFit.Verdict fit, Outcome status, Definition d = default,
                long capacity = 0, long cartons = 0)
            {
                Fit = fit;
                Status = status;
                Id = d.Id;
                Capacity = capacity;
                Pallets = LastCartons = LastFullLayers = LastPartialCartons = 0;
                if (status != Outcome.Planned) return;

                Pallets = 1 + (cartons - 1) / capacity;
                LastCartons = 1 + (cartons - 1) % capacity;
                LastFullLayers = LastCartons / d.CartonsPerLayer;
                LastPartialCartons = LastCartons % d.CartonsPerLayer;
            }
        }

        // Use one definition for the whole shipment. Minimize pallets, then ordinal ID.
        public static Result Plan(CargoFit.Feature? declared, long cartons, params Definition[] definitions)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit, Outcome.Skipped);
            if (cartons <= 0 || definitions == null || definitions.Length == 0)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(fit, Outcome.NoFit);
            foreach (var d in definitions)
            {
                if (!d.Valid || !ids.Add(d.Id)) return new Result(fit, Outcome.InvalidData);
                long capacity = d.Capacity();
                if (capacity == 0) continue;
                var candidate = new Result(fit, Outcome.Planned, d, capacity, cartons);
                if (best.Status == Outcome.NoFit || candidate.Pallets < best.Pallets ||
                    (candidate.Pallets == best.Pallets && string.CompareOrdinal(candidate.Id, best.Id) < 0))
                    best = candidate;
            }
            return best;
        }
    }
}
