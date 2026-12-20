using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishShelterCut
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

        public readonly struct Result
        {
            public readonly long FullCovers;
            public readonly long Shortfall;

            internal Result(long fullCovers, long ordered)
            {
                FullCovers = fullCovers;
                Shortfall = Math.Max(0L, ordered - fullCovers);
            }
        }

        // Invalid data throws. A valid but insufficient supply returns a positive shortfall.
        public static (CargoFit.Verdict Status, Result? Output) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls,
            int widthMm, int allowanceMm, long ordered)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (allowanceMm < 0) throw new ArgumentOutOfRangeException(nameof(allowanceMm));
            if (ordered < 0) throw new ArgumentOutOfRangeException(nameof(ordered));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            long pitch = (long)widthMm + allowanceMm;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Roll IDs must be nonblank and unique.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 ||
                    roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentException("Invalid roll length or damage.", nameof(rolls));

                // Only covers after the first require a gap on this roll.
                if (usable >= widthMm)
                    total = checked(total + 1 + (usable - widthMm) / pitch);
            }

            return (status, new Result(total, ordered));
        }
    }
}
