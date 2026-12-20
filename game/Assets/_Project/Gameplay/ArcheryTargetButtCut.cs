using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArcheryTargetButtCut
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Fulfilled }

        public readonly struct Roll
        {
            public readonly string Id;
            public readonly long LengthMm, StartDamageMm, EndDamageMm;

            public Roll(string id, long lengthMm, long startDamageMm = 0, long endDamageMm = 0)
            {
                Id = id;
                LengthMm = lengthMm;
                StartDamageMm = startDamageMm;
                EndDamageMm = endDamageMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string Id, long Strips)> ByRoll { get; }
            public long Total { get; }
            public long Shortage { get; }

            internal Result(List<(string Id, long Strips)> counts, long total, long requested)
            {
                ByRoll = counts.AsReadOnly();
                Total = total;
                Shortage = Math.Max(0L, requested - total);
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Result Cut) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, long widthMm,
            long kerfMm, long requested)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitBlocked, null);
            if (rolls == null || widthMm <= 0 || kerfMm < 0 || requested < 0)
                return (fit, Outcome.InvalidData, null);

            var counts = new List<(string Id, long Strips)>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id) ||
                    roll.LengthMm <= 0 || roll.StartDamageMm < 0 || roll.EndDamageMm < 0 ||
                    roll.StartDamageMm > roll.LengthMm ||
                    roll.EndDamageMm > roll.LengthMm - roll.StartDamageMm)
                    return (fit, Outcome.InvalidData, null);

                long usable = roll.LengthMm - roll.StartDamageMm - roll.EndDamageMm;
                // Pierwszy pas bez rzazu. Każdy kolejny wymaga rzazu przed pasem.
                // Gdy krok przekracza long.MaxValue, drugi pas nie może się zmieścić.
                long strips = 0;
                if (usable >= widthMm)
                {
                    strips = 1;
                    if (kerfMm <= long.MaxValue - widthMm)
                        strips += (usable - widthMm) / (widthMm + kerfMm);
                }
                if (strips > long.MaxValue - total)
                    return (fit, Outcome.InvalidData, null);
                total += strips;
                counts.Add((roll.Id, strips));
            }

            counts.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit, total < requested ? Outcome.Infeasible : Outcome.Fulfilled,
                new Result(counts, total, requested));
        }
    }
}
