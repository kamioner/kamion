using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressGrade
    {
        public enum Status { Unknown, Incompatible, InvalidData, Success }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Kg;
            public readonly int SampleSize;
            public readonly int Defective;

            public Batch(string id, long kg, int sampleSize, int defective)
            {
                Id = id;
                Kg = kg;
                SampleSize = sampleSize;
                Defective = defective;
            }
        }

        public sealed class Group
        {
            public IReadOnlyList<string> Ids { get; }
            public long Kg { get; }

            internal Group(List<string> ids, long kg)
            {
                ids.Sort(StringComparer.Ordinal);
                Ids = ids.AsReadOnly();
                Kg = kg;
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            // Groups are available only on success.
            public Group Accepted { get; }
            public Group Recheck { get; }
            public Group Rejected { get; }

            internal Result(Status outcome, Group accepted = null, Group recheck = null, Group rejected = null)
            {
                Outcome = outcome;
                Accepted = accepted;
                Recheck = recheck;
                Rejected = rejected;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<Batch> batches,
            int recheckPermille, int rejectPermille)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (batches == null || batches.Count == 0 || recheckPermille < 0 ||
                recheckPermille >= rejectPermille || rejectPermille > 1000)
                return new Result(Status.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var accepted = new List<string>();
            var recheck = new List<string>();
            var rejected = new List<string>();
            long acceptedKg = 0, recheckKg = 0, rejectedKg = 0, totalKg = 0;

            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !seen.Add(batch.Id) ||
                    batch.SampleSize <= 0 || batch.Defective < 0 || batch.Defective > batch.SampleSize ||
                    batch.Kg <= 0 || batch.Kg > long.MaxValue - totalKg)
                    return new Result(Status.InvalidData);

                // Positive weights bound each group by the validated course total.
                totalKg += batch.Kg;
                long defects = 1000L * batch.Defective;
                if (defects >= (long)rejectPermille * batch.SampleSize)
                {
                    rejected.Add(batch.Id);
                    rejectedKg += batch.Kg;
                }
                else if (defects >= (long)recheckPermille * batch.SampleSize)
                {
                    recheck.Add(batch.Id);
                    recheckKg += batch.Kg;
                }
                else
                {
                    accepted.Add(batch.Id);
                    acceptedKg += batch.Kg;
                }
            }

            return new Result(Status.Success, new Group(accepted, acceptedKg),
                new Group(recheck, recheckKg), new Group(rejected, rejectedKg));
        }
    }
}
