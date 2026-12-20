using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetCurtainCuts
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
            public long Missing { get; }

            internal Result(List<(string Id, int Strips)> cuts, long total, long ordered)
            {
                ByRoll = cuts.AsReadOnly();
                Total = total;
                Missing = Math.Max(0L, ordered - total);
            }
        }

        // Invalid input throws after the cargo check. A valid shortage retains the full result.
        public static (CargoFit.Verdict Status, Result Cuts) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int stripMm, int seamMm, long ordered)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (stripMm <= 0) throw new ArgumentOutOfRangeException(nameof(stripMm));
            if (seamMm < 0) throw new ArgumentOutOfRangeException(nameof(seamMm));
            if (ordered < 0) throw new ArgumentOutOfRangeException(nameof(ordered));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cuts = new List<(string Id, int Strips)>();
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Roll IDs must be nonblank and unique.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 || roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentOutOfRangeException(nameof(rolls), roll.Id, "Invalid roll or damage length.");

                // Only strips after the first consume a seam on this roll.
                int count = usable < stripMm ? 0 : checked(1 + (int)((usable - stripMm) / ((long)stripMm + seamMm)));
                cuts.Add((roll.Id, count));
                total = checked(total + count);
            }

            cuts.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (fit.Status, new Result(cuts, total, ordered));
        }
    }
}
