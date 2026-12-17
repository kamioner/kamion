using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletPayloadMargin
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, Calculated }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly long? GrossKg;

            public Item(string id, long? grossKg)
            {
                Id = id;
                GrossKg = grossKg;
            }
        }

        // A negative margin with no crossing ID means the initial load was already over capacity.
        public static (Status State, long? TotalKg, long? MarginKg, string FirstExceededId) Calculate(
            CargoFit.Feature? declared, long capacityKg, long occupiedKg, IReadOnlyList<Item> items)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null, null);

            if (capacityKg < 0 || occupiedKg < 0 || items == null)
                return (Status.InvalidInput, null, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = occupiedKg;
            string first = null;
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[i];
                long mass = item.GrossKg.GetValueOrDefault();
                if (mass <= 0 || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    return (Status.InvalidInput, null, null, null);
                if (mass > long.MaxValue - total)
                    return (Status.Overflow, null, null, null);

                if (total <= capacityKg && total + mass > capacityKg)
                    first = item.Id;
                total += mass;
            }
            return (Status.Calculated, total, capacityKg - total, first);
        }
    }
}
