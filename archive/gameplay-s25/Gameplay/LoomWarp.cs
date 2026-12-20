using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomWarp
    {
        public readonly struct Spool
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly long DeadEndMm;

            public Spool(string id, long lengthMm, long deadEndMm)
            {
                Id = id;
                LengthMm = lengthMm;
                DeadEndMm = deadEndMm;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<(string Id, long Segments, long RemainderMm)> Rows;
            public readonly long TotalSegments;
            public readonly long Shortfall;
            public bool Feasible => Shortfall == 0;

            internal Result((string Id, long Segments, long RemainderMm)[] rows, long total, long requested)
            {
                Rows = Array.AsReadOnly(rows);
                TotalSegments = total;
                Shortfall = Math.Max(0L, requested - total);
            }
        }

        // Full yield in input order. Invalid definitions throw; insufficient stock still yields a result.
        public static (CargoFit.Verdict Status, Result Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Spool> spools, long segmentMm, long requested)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (spools == null) throw new ArgumentNullException(nameof(spools));
            if (segmentMm <= 0) throw new ArgumentOutOfRangeException(nameof(segmentMm));
            if (requested <= 0) throw new ArgumentOutOfRangeException(nameof(requested));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new (string Id, long Segments, long RemainderMm)[spools.Count];
            long total = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                Spool spool = spools[i];
                if (string.IsNullOrWhiteSpace(spool.Id) || spool.Id != spool.Id.Trim() || !ids.Add(spool.Id))
                    throw new ArgumentException($"Invalid or duplicate spool ID at index {i}.", nameof(spools));
                if (spool.LengthMm <= 0 || spool.DeadEndMm < 0 || spool.DeadEndMm > spool.LengthMm)
                    throw new ArgumentOutOfRangeException(nameof(spools), $"Invalid lengths at index {i}.");

                long usable = spool.LengthMm - spool.DeadEndMm;
                long segments = usable / segmentMm;
                rows[i] = (spool.Id, segments, usable % segmentMm);
                total = checked(total + segments);
            }
            return (fit.Status, new Result(rows, total, requested));
        }
    }
}
