using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReamMass
    {
        public readonly struct Line
        {
            public readonly string Id;
            public readonly long AreaMm2, GramsPerM2, SheetsPerPack, PackCount, WrapGramsPerPack;

            public Line(string id, long areaMm2, long gramsPerM2, long sheetsPerPack,
                long packCount, long wrapGramsPerPack)
            {
                Id = id;
                AreaMm2 = areaMm2;
                GramsPerM2 = gramsPerM2;
                SheetsPerPack = sheetsPerPack;
                PackCount = packCount;
                WrapGramsPerPack = wrapGramsPerPack;
            }
        }

        public sealed class Result
        {
            public long GrossGrams { get; }
            public long MarginGrams { get; }
            public bool WithinLimit => MarginGrams >= 0;

            internal Result(long grossGrams, long limitGrams)
            {
                GrossGrams = grossGrams;
                MarginGrams = limitGrams - grossGrams;
            }
        }

        public static (CargoFit.Verdict Status, Result Mass) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Line> lines, long palletTareGrams, long limitGrams)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            if (lines.Count == 0) throw new ArgumentException("Empty pallet.", nameof(lines));
            if (palletTareGrams < 0) throw new ArgumentOutOfRangeException(nameof(palletTareGrams));
            if (limitGrams < 0) throw new ArgumentOutOfRangeException(nameof(limitGrams));

            // mm? ? g/m? gives micrograms. Decimal holds every Int64 gram total
            // with six extra digits, including fractions at the upper boundary.
            const decimal perGram = 1_000_000m;
            decimal micrograms = palletTareGrams * perGram;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Id) || !ids.Add(line.Id))
                    throw new ArgumentException("Expected a unique line ID.", nameof(lines));
                if (line.AreaMm2 <= 0 || line.GramsPerM2 <= 0 || line.SheetsPerPack <= 0 ||
                    line.PackCount <= 0 || line.WrapGramsPerPack < 0)
                    throw new ArgumentOutOfRangeException(nameof(lines));

                decimal paper = (decimal)line.AreaMm2 * line.GramsPerM2 * line.SheetsPerPack;
                micrograms += (paper + line.WrapGramsPerPack * perGram) * line.PackCount;
            }

            long gross = checked((long)decimal.Ceiling(micrograms / perGram));
            return (status, new Result(gross, limitGrams));
        }
    }
}
