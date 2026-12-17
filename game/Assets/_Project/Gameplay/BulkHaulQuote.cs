using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkHaulQuote
    {
        // Consecutive bands start at zero. Only the last upper bound is null.
        public readonly struct Band
        {
            public readonly long? UntilKg;
            public readonly long GroszPerTonne;

            public Band(long? untilKg, long groszPerTonne)
            {
                UntilKg = untilKg;
                GroszPerTonne = groszPerTonne;
            }
        }

        public readonly struct Line
        {
            public readonly Band Rate;
            public readonly long Kg;
            public decimal ExactGrosz => (decimal)Kg * Rate.GroszPerTonne / 1000m;

            internal Line(Band rate, long kg)
            {
                Rate = rate;
                Kg = kg;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<Line> Lines { get; }
            public long? RoundedGrosz { get; }
            public long? MinimumAdjustmentGrosz => TotalGrosz - RoundedGrosz;
            public long? TotalGrosz { get; }

            internal Result(CargoFit.Verdict status, IReadOnlyList<Line> lines,
                long? rounded = null, long? total = null)
            {
                Status = status;
                Lines = lines;
                RoundedGrosz = rounded;
                TotalGrosz = total;
            }
        }

        // Invalid tariffs throw ArgumentException. Amounts outside Int64 throw OverflowException.
        public static Result Calculate(CargoFit.Feature? declared, long acceptedKg,
            IReadOnlyList<Band> bands, long minimumGrosz)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Array.Empty<Line>());

            if (acceptedKg < 0) throw new ArgumentOutOfRangeException(nameof(acceptedKg));
            if (minimumGrosz < 0) throw new ArgumentOutOfRangeException(nameof(minimumGrosz));
            if (bands == null) throw new ArgumentNullException(nameof(bands));
            if (bands.Count == 0) throw new ArgumentException("Missing tariff.", nameof(bands));

            var lines = new List<Line>();
            long start = 0;
            decimal sum = 0;
            for (int i = 0; i < bands.Count; i++)
            {
                Band band = bands[i];
                if (band.GroszPerTonne < 0 || band.UntilKg <= start ||
                    (band.UntilKg == null) != (i == bands.Count - 1))
                    throw new ArgumentException("Invalid tariff band.", nameof(bands));

                long end = band.UntilKg ?? acceptedKg;
                long kg = Math.Min(end, acceptedKg) - start;
                if (kg > 0)
                {
                    var line = new Line(band, kg);
                    lines.Add(line);
                    sum += line.ExactGrosz;
                }
                start = end;
            }

            long rounded = (long)decimal.Round(sum, 0, MidpointRounding.AwayFromZero);
            long total = acceptedKg == 0 ? 0 : Math.Max(rounded, minimumGrosz);
            return new Result(fit.Status, lines.AsReadOnly(), rounded, total);
        }
    }
}
