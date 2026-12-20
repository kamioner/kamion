using System;

namespace Game.Gameplay
{
    public static class CratePickupCap
    {
        [Flags]
        public enum Limit { None = 0, Stock = 1, Mass = 2, Slots = 4 }

        // Counts are unavailable until the trailer is known to accept pallets.
        // RemainingCrates includes full pallets left behind due to mass or space.
        public static (CargoFit.Verdict Status, long? FullPallets, long? RemainingCrates, Limit Binding)
            Calculate(CargoFit.Feature? declared, long tareGrams, long crateGrams,
                long cratesPerPallet, long availableCrates, long freeGrams, long freeSlots)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null, null, Limit.None);

            if (tareGrams < 0) throw new ArgumentOutOfRangeException(nameof(tareGrams));
            if (crateGrams <= 0) throw new ArgumentOutOfRangeException(nameof(crateGrams));
            if (cratesPerPallet <= 0) throw new ArgumentOutOfRangeException(nameof(cratesPerPallet));
            if (availableCrates < 0) throw new ArgumentOutOfRangeException(nameof(availableCrates));
            if (freeGrams < 0) throw new ArgumentOutOfRangeException(nameof(freeGrams));
            if (freeSlots < 0) throw new ArgumentOutOfRangeException(nameof(freeSlots));

            long palletGrams = checked(tareGrams + crateGrams * cratesPerPallet);
            long byMass = freeGrams / palletGrams;
            long byStock = availableCrates / cratesPerPallet;
            long count = Math.Min(byMass, Math.Min(byStock, freeSlots));

            Limit binding = Limit.None;
            if (count == byStock) binding |= Limit.Stock;
            if (count == byMass) binding |= Limit.Mass;
            if (count == freeSlots) binding |= Limit.Slots;

            return (status, count, checked(availableCrates - count * cratesPerPallet), binding);
        }
    }
}
