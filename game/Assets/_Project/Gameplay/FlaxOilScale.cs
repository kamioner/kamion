using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilScale
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long TareG;

            public Crate(string id, long tareG)
            {
                Id = id;
                TareG = tareG;
            }
        }

        public readonly struct Reading
        {
            public readonly long NetG;
            public readonly long DifferenceG;
            public readonly bool ExceedsTolerance;

            internal Reading(long netG, long declaredG, long toleranceG)
            {
                NetG = netG;
                // Both operands are nonnegative, so the difference cannot reach long.MinValue.
                DifferenceG = netG - declaredG;
                ExceedsTolerance = Math.Abs(DifferenceG) > toleranceG;
            }
        }

        // Only compatible trips have a reading. Inconsistent measurements are invalid input.
        public static (CargoFit.Verdict Status, Reading? Result) Weigh(
            CargoFit.Feature? declared, long beforeG, long afterG,
            IReadOnlyList<Crate> removed, long declaredG, long toleranceG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (beforeG < 0) throw new ArgumentOutOfRangeException(nameof(beforeG));
            if (afterG < 0 || afterG > beforeG) throw new ArgumentOutOfRangeException(nameof(afterG));
            if (declaredG < 0) throw new ArgumentOutOfRangeException(nameof(declaredG));
            if (toleranceG < 0) throw new ArgumentOutOfRangeException(nameof(toleranceG));
            if (removed == null) throw new ArgumentNullException(nameof(removed));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long tareG = 0;
            foreach (var crate in removed)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id))
                    throw new ArgumentException("Expected unique, nonblank crate IDs.", nameof(removed));
                if (crate.TareG < 0)
                    throw new ArgumentOutOfRangeException(nameof(removed), "Negative crate tare.");
                tareG = checked(tareG + crate.TareG);
            }

            long netG = beforeG - afterG - tareG;
            if (netG < 0)
                throw new ArgumentException("Crate tare exceeds unloaded mass.", nameof(removed));

            return (fit.Status, new Reading(netG, declaredG, toleranceG));
        }
    }
}
