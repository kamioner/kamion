using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingNetCut
    {
        public readonly struct Roll
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly int DamagedStartMm;
            public readonly int DamagedEndMm;

            public Roll(string id, int lengthMm, int damagedStartMm, int damagedEndMm)
            {
                Id = id;
                LengthMm = lengthMm;
                DamagedStartMm = damagedStartMm;
                DamagedEndMm = damagedEndMm;
            }
        }

        public static (CargoFit.Verdict Status, (long Sheets, long Shortfall)? Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int widthMm,
            int allowanceMm, long orderedSheets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (allowanceMm < 0) throw new ArgumentOutOfRangeException(nameof(allowanceMm));
            if (orderedSheets < 0) throw new ArgumentOutOfRangeException(nameof(orderedSheets));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long sheets = 0;
            long pitchMm = (long)widthMm + allowanceMm;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Roll IDs must be nonblank and unique.", nameof(rolls));

                long usableMm = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 ||
                    roll.DamagedEndMm < 0 || usableMm < 0)
                    throw new ArgumentOutOfRangeException(nameof(rolls), roll.Id, "Invalid roll dimensions.");

                // The first sheet needs no allowance. Each additional sheet needs one cut.
                if (usableMm >= widthMm)
                    sheets = checked(sheets + 1 + (usableMm - widthMm) / pitchMm);
            }

            return (fit.Status, (sheets, Math.Max(0L, orderedSheets - sheets)));
        }
    }
}
