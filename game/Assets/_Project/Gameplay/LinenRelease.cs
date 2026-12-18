using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenRelease
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string SizeId;
            public readonly int Pieces;
            public readonly long ReadyMinute;
            public readonly bool PassedInspection;

            public Batch(string id, string sizeId, int pieces, long readyMinute, bool passedInspection)
            {
                Id = id;
                SizeId = sizeId;
                Pieces = pieces;
                ReadyMinute = readyMinute;
                PassedInspection = passedInspection;
            }
        }

        public readonly struct Pick
        {
            public readonly string BatchId;
            public readonly int Pieces;

            internal Pick(string batchId, int pieces)
            {
                BatchId = batchId;
                Pieces = pieces;
            }
        }

        public enum Outcome { Blocked, InvalidData, Shortage, Released }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int MissingPieces;
            public readonly IReadOnlyList<Pick> Picks;

            internal Result(CargoFit.Verdict fit, Outcome status, int missing = 0,
                IReadOnlyList<Pick> picks = null)
            {
                Fit = fit;
                Status = status;
                MissingPieces = missing;
                Picks = picks ?? Array.Empty<Pick>();
            }
        }

        public static Result Plan(CargoFit.Feature? declared, string sizeId, int requiredPieces,
            long departureMinute, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (string.IsNullOrWhiteSpace(sizeId) || requiredPieces <= 0 ||
                departureMinute < 0 || batches == null)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Batch>();
            int missing = requiredPieces;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.SizeId) ||
                    batch.Pieces <= 0 || batch.ReadyMinute < 0 || !ids.Add(batch.Id))
                    return new Result(fit, Outcome.InvalidData);

                if (batch.PassedInspection && batch.SizeId == sizeId && batch.ReadyMinute <= departureMinute)
                {
                    eligible.Add(batch);
                    // Bound the count by demand even if total stock exceeds Int32.MaxValue.
                    missing -= Math.Min(missing, batch.Pieces);
                }
            }

            if (missing > 0)
                return new Result(fit, Outcome.Shortage, missing);

            eligible.Sort((left, right) =>
            {
                int time = left.ReadyMinute.CompareTo(right.ReadyMinute);
                return time != 0 ? time : string.CompareOrdinal(left.Id, right.Id);
            });

            var picks = new List<Pick>();
            int remaining = requiredPieces;
            foreach (var batch in eligible)
            {
                int count = Math.Min(remaining, batch.Pieces);
                picks.Add(new Pick(batch.Id, count));
                remaining -= count;
                if (remaining == 0) break;
            }
            return new Result(fit, Outcome.Released, picks: picks.AsReadOnly());
        }
    }
}
