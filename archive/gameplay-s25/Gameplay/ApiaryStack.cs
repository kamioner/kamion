using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryStack
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int HeightMm, MassKg, CapacityKg;

            public Pallet(string id, int heightMm, int massKg, int capacityKg)
            {
                Id = id;
                HeightMm = heightMm;
                MassKg = massKg;
                CapacityKg = capacityKg;
            }
        }

        public enum Outcome { Skipped, InvalidData, Fits, ExceedsLimits }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Heights follow input column order. Overloads are ordered by ordinal ID.
            public IReadOnlyList<long> HeightsMm { get; }
            public IReadOnlyList<(string Id, long ExcessKg)> Overloads { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, long[] heights = null,
                List<(string Id, long ExcessKg)> overloads = null)
            {
                Fit = fit;
                Status = status;
                HeightsMm = heights ?? Array.Empty<long>();
                Overloads = overloads ?? (IReadOnlyList<(string, long)>)Array.Empty<(string, long)>();
            }
        }

        // Every column is supplied bottom first. Pallet IDs are unique across the trip.
        public static Result Check(CargoFit.Feature? declared, int maxHeightMm,
            IReadOnlyList<IReadOnlyList<Pallet>> columns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);
            if (maxHeightMm <= 0 || columns == null || columns.Count == 0)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var heights = new long[columns.Count];
            var overloads = new List<(string Id, long ExcessKg)>();
            bool tooTall = false;
            for (int c = 0; c < columns.Count; c++)
            {
                var column = columns[c];
                if (column == null || column.Count == 0)
                    return new Result(fit, Outcome.InvalidData);

                // Count and each measurement are Int32, so both sums fit in Int64.
                long aboveKg = 0;
                for (int i = column.Count - 1; i >= 0; i--)
                {
                    var pallet = column[i];
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        pallet.HeightMm <= 0 || pallet.MassKg <= 0 || pallet.CapacityKg < 0)
                        return new Result(fit, Outcome.InvalidData);

                    heights[c] += pallet.HeightMm;
                    if (aboveKg > pallet.CapacityKg)
                        overloads.Add((pallet.Id, aboveKg - pallet.CapacityKg));
                    aboveKg += pallet.MassKg;
                }
                tooTall |= heights[c] > maxHeightMm;
            }

            overloads.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var status = tooTall || overloads.Count > 0 ? Outcome.ExceedsLimits : Outcome.Fits;
            return new Result(fit, status, heights, overloads);
        }
    }
}
