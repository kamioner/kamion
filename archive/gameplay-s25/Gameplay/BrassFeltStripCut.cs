using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassFeltStripCut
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

        public sealed class Result
        {
            public IReadOnlyList<(string Id, int Strips)> ByRoll { get; }
            public long Total { get; }
            public long Shortage { get; }

            internal Result(List<(string Id, int Strips)> counts, long total, long ordered)
            {
                ByRoll = counts.AsReadOnly();
                Total = total;
                Shortage = Math.Max(0L, ordered - total);
            }
        }

        // Invalid data throws. A valid but infeasible order returns a positive shortage.
        public static (CargoFit.Verdict Status, Result Output) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int stripMm, int kerfMm, long ordered)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (stripMm <= 0) throw new ArgumentOutOfRangeException(nameof(stripMm));
            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (ordered < 0) throw new ArgumentOutOfRangeException(nameof(ordered));

            var counts = new List<(string Id, int Strips)>(rolls.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Expected unique nonblank roll IDs.", nameof(rolls));
                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 || roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentException("Invalid length or damaged ends.", nameof(rolls));

                // n strips consume n lengths and only n - 1 kerfs.
                int strips = checked((int)((usable + kerfMm) / ((long)stripMm + kerfMm)));
                counts.Add((roll.Id, strips));
                total = checked(total + strips);
            }
            counts.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return (status, new Result(counts, total, ordered));
        }
    }
}
