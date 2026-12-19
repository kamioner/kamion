using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmReturnRack
    {
        public readonly struct RackType
        {
            public readonly string Id;
            public readonly int Count, FirstHeightMm, IncrementMm;

            public RackType(string id, int count, int firstHeightMm, int incrementMm)
            {
                Id = id;
                Count = count;
                FirstHeightMm = firstHeightMm;
                IncrementMm = incrementMm;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Success }

        public static (CargoFit.Verdict Fit, Outcome Status, long? PalletSpaces) Calculate(
            CargoFit.Feature? declared, int heightLimitMm, IReadOnlyList<RackType> types)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);
            if (heightLimitMm <= 0 || types == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long spaces = 0;
            bool infeasible = false;
            foreach (var type in types)
            {
                if (string.IsNullOrWhiteSpace(type.Id) || !ids.Add(type.Id) ||
                    type.Count < 0 || type.FirstHeightMm <= 0 || type.IncrementMm <= 0)
                    return (fit, Outcome.InvalidData, null);
                if (type.Count == 0) continue;
                if (type.FirstHeightMm > heightLimitMm)
                {
                    // Validate remaining definitions before reporting infeasibility.
                    infeasible = true;
                    continue;
                }

                // Fill each type separately. Both the number of types and counts are Int32.
                int capacity = 1 + (heightLimitMm - type.FirstHeightMm) / type.IncrementMm;
                spaces += 1 + (type.Count - 1) / capacity;
            }

            if (infeasible) return (fit, Outcome.Infeasible, null);
            return (fit, Outcome.Success, spaces);
        }
    }
}
