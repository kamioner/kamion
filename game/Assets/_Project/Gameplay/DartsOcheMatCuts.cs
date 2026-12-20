using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsOcheMatCuts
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

        public readonly struct Cut
        {
            public readonly string Id;
            public readonly int Strips, TailMm;

            internal Cut(string id, int strips, int tailMm)
            {
                Id = id;
                Strips = strips;
                TailMm = tailMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Cut> Cuts { get; }
            public long TotalStrips { get; }
            public long Missing { get; }
            public bool CanFulfill => Missing == 0;

            internal Result(List<Cut> cuts, long total, long ordered)
            {
                Cuts = cuts.AsReadOnly();
                TotalStrips = total;
                Missing = Math.Max(0L, ordered - total);
            }
        }

        // Invalid data throws. A shortage still returns the complete cutting plan.
        public static (CargoFit.Verdict Status, Result Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Roll> rolls, int widthMm, int kerfMm, long ordered)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (rolls == null) throw new ArgumentNullException(nameof(rolls));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (kerfMm < 0) throw new ArgumentOutOfRangeException(nameof(kerfMm));
            if (ordered < 0) throw new ArgumentOutOfRangeException(nameof(ordered));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cuts = new List<Cut>(rolls.Count);
            long total = 0;
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id))
                    throw new ArgumentException("Expected unique nonblank roll IDs.", nameof(rolls));

                long usable = (long)roll.LengthMm - roll.StartDamageMm - roll.EndDamageMm;
                if (roll.LengthMm <= 0 || roll.StartDamageMm < 0 || roll.EndDamageMm < 0 || usable < 0)
                    throw new ArgumentException("Invalid length or damaged ends.", nameof(rolls));

                // n strips consume n widths and only n - 1 kerfs.
                long count = (usable + kerfMm) / ((long)widthMm + kerfMm);
                long tail = usable - count * widthMm - Math.Max(0L, count - 1) * kerfMm;
                cuts.Add(new Cut(roll.Id, checked((int)count), checked((int)tail)));
                total = checked(total + count);
            }

            cuts.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (status, new Result(cuts, total, ordered));
        }
    }
}
