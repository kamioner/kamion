using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkBinDraw
    {
        public readonly struct Bin
        {
            public readonly string Id;
            public readonly string GradeId;
            public readonly long StockKg;
            public readonly long ReserveKg;

            public Bin(string id, string gradeId, long stockKg, long reserveKg)
            {
                Id = id;
                GradeId = gradeId;
                StockKg = stockKg;
                ReserveKg = reserveKg;
            }
        }

        // A null shortage means the declaration prevented planning.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string BinId, long Kg)> Draws,
            long? ShortageKg) Plan(CargoFit.Feature? declared, string gradeId, long requiredKg,
                IReadOnlyList<Bin> bins)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, long)>(), null);

            if (string.IsNullOrWhiteSpace(gradeId))
                throw new ArgumentException("Missing grade ID.", nameof(gradeId));
            if (requiredKg < 0) throw new ArgumentOutOfRangeException(nameof(requiredKg));
            if (bins == null) throw new ArgumentNullException(nameof(bins));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var draws = new List<(string, long)>();
            long remaining = requiredKg;
            for (int i = 0; i < bins.Count; i++)
            {
                Bin bin = bins[i];
                // Validate the entire input, including bins after the demand is met.
                if (string.IsNullOrWhiteSpace(bin.Id) || string.IsNullOrWhiteSpace(bin.GradeId)
                    || bin.StockKg < 0 || bin.ReserveKg < 0 || !seen.Add(bin.Id))
                    throw new ArgumentException($"Invalid or duplicate bin at index {i}.", nameof(bins));

                if (remaining == 0 || bin.StockKg <= bin.ReserveKg
                    || !StringComparer.Ordinal.Equals(gradeId, bin.GradeId))
                    continue;

                // Bound each draw by demand without summing potentially overflowing stocks.
                long kg = Math.Min(remaining, checked(bin.StockKg - bin.ReserveKg));
                draws.Add((bin.Id, kg));
                remaining = checked(remaining - kg);
            }
            return (status, draws.AsReadOnly(), remaining);
        }
    }
}
