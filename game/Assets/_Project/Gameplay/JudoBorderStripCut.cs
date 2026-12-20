using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoBorderStripCut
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
            public IReadOnlyList<(string Id, int Strips, int RemainderMm)> Rolls { get; }
            public long TotalStrips { get; }
            public long MissingStrips { get; }

            internal Result((string Id, int Strips, int RemainderMm)[] rolls, long total, long requested)
            {
                Rolls = Array.AsReadOnly(rolls);
                TotalStrips = total;
                MissingStrips = Math.Max(0L, requested - total);
            }
        }

        // Invalid input throws. Insufficient stock still yields the full cutting plan.
        public static (CargoFit.Verdict Verdict, Result Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int stripMm, int kerfMm, long requested)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (stripMm <= 0) throw new ArgumentOutOfRangeException(nameof(stripMm));
            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (requested < 0) throw new ArgumentOutOfRangeException(nameof(requested));

            var cuts = new (string Id, int Strips, int RemainderMm)[rolls.Count];
            long total = 0;
            for (int i = 0; i < cuts.Length; i++)
            {
                Roll roll = rolls[i];
                if (string.IsNullOrWhiteSpace(roll.Id))
                    throw new ArgumentException("Missing roll ID.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.DamagedStartMm - roll.DamagedEndMm;
                if (roll.LengthMm <= 0 || roll.DamagedStartMm < 0 || roll.DamagedEndMm < 0 || usable < 0)
                    throw new ArgumentOutOfRangeException(nameof(rolls), roll.Id, "Invalid roll dimensions.");

                // n strips consume n lengths and only n - 1 kerfs. Widen before adding.
                long count = (usable + kerfMm) / ((long)stripMm + kerfMm);
                long remainder = usable - count * stripMm - Math.Max(0L, count - 1) * kerfMm;
                cuts[i] = (roll.Id, checked((int)count), checked((int)remainder));
                total = checked(total + count);
            }

            Array.Sort(cuts, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            for (int i = 1; i < cuts.Length; i++)
                if (cuts[i - 1].Id == cuts[i].Id)
                    throw new ArgumentException("Duplicate roll ID: " + cuts[i].Id, nameof(rolls));

            return (fit.Status, new Result(cuts, total, requested));
        }
    }
}
