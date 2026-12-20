using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressVariety
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Fulfilled, Shortage }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string VarietyId;
            public readonly long HarvestMinute;
            public readonly int Crates;
            public readonly bool Blocked;

            public Batch(string id, string varietyId, long harvestMinute, int crates, bool blocked = false)
            {
                Id = id;
                VarietyId = varietyId;
                HarvestMinute = harvestMinute;
                Crates = crates;
                Blocked = blocked;
            }
        }

        public readonly struct Pick
        {
            public readonly string BatchId;
            public readonly int Crates;

            public Pick(string batchId, int crates)
            {
                BatchId = batchId;
                Crates = crates;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<Pick> Picks { get; }
            // Null when no allocation was attempted.
            public int? UnfilledCrates { get; }

            internal Result(Outcome status, IReadOnlyList<Pick> picks = null, int? unfilled = null)
            {
                Status = status;
                Picks = picks ?? Array.Empty<Pick>();
                UnfilledCrates = unfilled;
            }
        }

        public static Result Allocate(CargoFit.Feature? declared, string varietyId, int requestedCrates,
            IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (string.IsNullOrWhiteSpace(varietyId) || requestedCrates <= 0 || batches == null)
                return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Batch>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.VarietyId)
                    || batch.HarvestMinute < 0 || batch.Crates < 0 || !ids.Add(batch.Id))
                    return new Result(Outcome.InvalidData);

                if (!batch.Blocked && batch.Crates > 0 && batch.VarietyId == varietyId)
                    eligible.Add(batch);
            }

            eligible.Sort((left, right) =>
            {
                int byTime = left.HarvestMinute.CompareTo(right.HarvestMinute);
                return byTime != 0 ? byTime : string.CompareOrdinal(left.Id, right.Id);
            });

            // Subtract bounded picks instead of summing stock, which can exceed Int32.MaxValue.
            int remaining = requestedCrates;
            var picks = new List<Pick>();
            foreach (var batch in eligible)
            {
                int take = Math.Min(remaining, batch.Crates);
                picks.Add(new Pick(batch.Id, take));
                remaining -= take;
                if (remaining == 0) break;
            }

            return new Result(remaining == 0 ? Outcome.Fulfilled : Outcome.Shortage,
                picks.AsReadOnly(), remaining);
        }
    }
}
