using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueBorderTapeCut
    {
        public readonly struct Roll
        {
            public readonly string Id;
            public readonly int LengthMm, DamagedStartMm, DamagedEndMm;

            public Roll(string id, int lengthMm, int damagedStartMm, int damagedEndMm)
            {
                Id = id;
                LengthMm = lengthMm;
                DamagedStartMm = damagedStartMm;
                DamagedEndMm = damagedEndMm;
            }
        }

        // Invalid data throws. A valid but insufficient supply has a positive shortage.
        public static (CargoFit.Verdict Verdict, (long Total, long Shortage)? Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int segmentMm, int gapMm, long requested)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (segmentMm <= 0) throw new ArgumentOutOfRangeException(nameof(segmentMm));
            if (gapMm < 0) throw new ArgumentOutOfRangeException(nameof(gapMm));
            if (requested < 0) throw new ArgumentOutOfRangeException(nameof(requested));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Roll IDs must be nonblank and unique.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 || roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentException("Invalid roll length or damage.", nameof(rolls));

                // n segments need n - 1 gaps. Adding one gap to both sides gives the exact quotient.
                total = checked(total + (usable + gapMm) / ((long)segmentMm + gapMm));
            }

            return (verdict, (total, Math.Max(0L, requested - total)));
        }
    }
}
