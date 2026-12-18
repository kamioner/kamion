using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoSeedOrder
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, InsufficientStock, Ready }

        public readonly struct Stock
        {
            public readonly string VarietyId;
            public readonly long Bags;

            public Stock(string varietyId, long bags)
            {
                VarietyId = varietyId;
                Bags = bags;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly long RequiredBags;
            public readonly long AvailableBags;

            internal Result(Outcome status, long required = 0, long available = 0)
            {
                Status = status;
                RequiredBags = required;
                AvailableBags = available;
            }
        }

        // One stock entry per variety. All bags in this order have the same mass.
        public static Result Check(CargoFit.Feature? declared, string varietyId, int areaM2,
            int kgPerHectare, int kgPerBag, IReadOnlyList<Stock> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (string.IsNullOrWhiteSpace(varietyId) || areaM2 <= 0 ||
                kgPerHectare <= 0 || kgPerBag <= 0 || stock == null)
                return new Result(Outcome.InvalidData);

            long available = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.VarietyId) || item.Bags < 0 ||
                    !seen.Add(item.VarietyId))
                    return new Result(Outcome.InvalidData);

                if (string.Equals(item.VarietyId, varietyId, StringComparison.Ordinal))
                    available = item.Bags;
            }

            // Both products of positive Int32 values fit in Int64. Round only once.
            const long squareMetresPerHectare = 10_000;
            long demand = (long)areaM2 * kgPerHectare;
            long capacity = squareMetresPerHectare * kgPerBag;
            long required = 1 + (demand - 1) / capacity;
            return new Result(available >= required ? Outcome.Ready : Outcome.InsufficientStock,
                required, available);
        }
    }
}
