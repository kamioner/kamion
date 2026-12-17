using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptReturnLoad
    {
        public enum Decision { Unknown, Incompatible, InvalidInput, Overflow, Fits, ExceedsLimits }

        // Jedna pozycja oznacza całą odrzuconą paletę z jednej dostawy.
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassKg;
            public readonly int Slots;

            public Pallet(string id, long massKg, int slots)
            {
                Id = id;
                MassKg = massKg;
                Slots = slots;
            }
        }

        // Saldo = limit minus ładunek po zabraniu całej grupy. Null oznacza brak obliczeń.
        public static (Decision Status, long? RemainingKg, int? RemainingSlots) Check(
            CargoFit.Feature? declared, long currentKg, int occupiedSlots,
            long limitKg, int slotLimit, IReadOnlyList<Pallet> rejected)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Decision.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Decision.Incompatible, null, null);

            if (currentKg < 0 || occupiedSlots < 0 || limitKg < 0 || slotLimit < 0 || rejected == null)
                return (Decision.InvalidInput, null, null);

            // Walidacja całej grupy przed sumowaniem zapewnia ten sam wynik dla każdej kolejności.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in rejected)
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    pallet.MassKg <= 0 || pallet.Slots <= 0)
                    return (Decision.InvalidInput, null, null);

            try
            {
                checked
                {
                    foreach (var pallet in rejected)
                    {
                        currentKg += pallet.MassKg;
                        occupiedSlots += pallet.Slots;
                    }
                }
            }
            catch (OverflowException)
            {
                return (Decision.Overflow, null, null);
            }

            long kg = limitKg - currentKg;
            int slots = slotLimit - occupiedSlots;
            return (kg >= 0 && slots >= 0 ? Decision.Fits : Decision.ExceedsLimits, kg, slots);
        }
    }
}
