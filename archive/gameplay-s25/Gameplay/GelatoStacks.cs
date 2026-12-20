using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoStacks
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Packed }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int Cartons, Layers, HeightMm, GrossG;

            internal Pallet(string id, int cartons, int layers, int heightMm, int grossG)
            {
                Id = id;
                Cartons = cartons;
                Layers = layers;
                HeightMm = heightMm;
                GrossG = grossG;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int FullLayersPerPallet;
            public readonly IReadOnlyList<Pallet> Loads;

            internal Result(CargoFit.Verdict fit, Outcome status, int capacity = 0, Pallet[] loads = null)
            {
                Fit = fit;
                Status = status;
                FullLayersPerPallet = capacity;
                Loads = Array.AsReadOnly(loads ?? Array.Empty<Pallet>());
            }
        }

        // All available pallets share one specification. Height and mass limits include the base.
        public static Result Pack(CargoFit.Feature? declared, IReadOnlyList<string> palletIds,
            int cartons, int cartonsPerLayer, int layerHeightMm, int cartonG,
            int baseHeightMm, int tareG, int maxHeightMm, int maxGrossG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (palletIds == null || cartons <= 0 || cartonsPerLayer <= 0 || layerHeightMm <= 0 ||
                cartonG <= 0 || baseHeightMm < 0 || tareG < 0 || maxHeightMm <= 0 || maxGrossG <= 0)
                return new Result(fit, Outcome.InvalidData);

            var ids = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in palletIds)
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                    return new Result(fit, Outcome.InvalidData);

            // Divide before multiplying. The gross limit bounds even a full load to Int32.
            int byHeight = Math.Max(0, maxHeightMm - baseHeightMm) / layerHeightMm;
            int byMass = Math.Max(0, maxGrossG - tareG) / cartonG / cartonsPerLayer;
            int capacity = Math.Min(byHeight, byMass);
            if (capacity == 0)
                return new Result(fit, Outcome.Infeasible);

            checked
            {
                int perPallet = capacity * cartonsPerLayer;
                int needed = 1 + (cartons - 1) / perPallet;
                if (needed > ids.Count)
                    return new Result(fit, Outcome.Infeasible, capacity);

                var loads = new Pallet[needed];
                int index = 0;
                foreach (string id in ids)
                {
                    int count = Math.Min(cartons, perPallet);
                    int layers = 1 + (count - 1) / cartonsPerLayer;
                    loads[index++] = new Pallet(id, count, layers,
                        baseHeightMm + layers * layerHeightMm, tareG + count * cartonG);
                    cartons -= count;
                    if (cartons == 0) break;
                }
                return new Result(fit, Outcome.Packed, capacity, loads);
            }
        }
    }
}
