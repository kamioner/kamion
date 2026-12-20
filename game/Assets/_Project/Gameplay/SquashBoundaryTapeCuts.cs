using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashBoundaryTapeCuts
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
            public readonly long TotalSegments, MissingSegments;

            internal Result(long total, long requested)
            {
                TotalSegments = total;
                MissingSegments = Math.Max(0L, requested - total);
            }
        }

        // Invalid input throws. Insufficient stock returns the actual shortage.
        public static (CargoFit.Verdict Status, Result? Cuts) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls,
            int segmentMm, int kerfMm, long requested)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (segmentMm <= 0) throw new ArgumentOutOfRangeException(nameof(segmentMm));
            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (requested < 0) throw new ArgumentOutOfRangeException(nameof(requested));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Expected unique nonblank roll IDs.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 || roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentOutOfRangeException(nameof(rolls), roll.Id, "Invalid roll dimensions.");

                // n segments need n lengths and only n - 1 kerfs on this roll.
                total = checked(total + (usable + kerfMm) / ((long)segmentMm + kerfMm));
            }
            return (status, new Result(total, requested));
        }
    }
}
