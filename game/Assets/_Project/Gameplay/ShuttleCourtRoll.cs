using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleCourtRoll
    {
        public readonly struct Roll
        {
            public readonly string Id;
            public readonly int LengthMm, StartDamageMm, EndDamageMm;

            public Roll(string id, int lengthMm, int startDamageMm, int endDamageMm)
            {
                Id = id;
                LengthMm = lengthMm;
                StartDamageMm = startDamageMm;
                EndDamageMm = endDamageMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, int> StripsByRoll { get; }
            public long Total { get; }
            public long Missing { get; }

            internal Result(SortedDictionary<string, int> counts, long total, long requested)
            {
                StripsByRoll = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(counts);
                Total = total;
                Missing = Math.Max(0L, requested - total);
            }
        }

        // A non-compatible declaration returns no result. Invalid cutting data throws.
        public static (CargoFit.Verdict Status, Result Output) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int stripMm, int kerfMm, long requested)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (stripMm <= 0) throw new ArgumentOutOfRangeException(nameof(stripMm));
            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (requested < 0) throw new ArgumentOutOfRangeException(nameof(requested));

            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || counts.ContainsKey(roll.Id))
                    throw new ArgumentException("Roll IDs must be nonblank and unique.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.StartDamageMm - roll.EndDamageMm;
                if (roll.LengthMm <= 0 || roll.StartDamageMm < 0 || roll.EndDamageMm < 0 || usable < 0)
                    throw new ArgumentException("Invalid dimensions for roll " + roll.Id, nameof(rolls));

                // n strips consume n * stripMm + (n - 1) * kerfMm on this roll alone.
                int count = checked((int)((usable + kerfMm) / ((long)stripMm + kerfMm)));
                counts.Add(roll.Id, count);
                total = checked(total + count);
            }
            return (status, new Result(counts, total, requested));
        }
    }
}
