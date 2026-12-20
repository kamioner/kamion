using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressDeadline
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoBatches, Success }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long HarvestMinute;
            public readonly long MaxAgeMinutes;

            public Batch(string id, long harvestMinute, long maxAgeMinutes)
            {
                Id = id;
                HarvestMinute = harvestMinute;
                MaxAgeMinutes = maxAgeMinutes;
            }
        }

        public readonly struct Margin
        {
            public readonly string Id;
            public readonly long Minutes;
            public bool OnTime => Minutes >= 0;

            internal Margin(string id, long minutes)
            {
                Id = id;
                Minutes = minutes;
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            public IReadOnlyList<Margin> Margins { get; }
            public Margin? MostAtRisk { get; }

            internal Result(Status outcome, Margin[] margins = null, Margin? mostAtRisk = null)
            {
                Outcome = outcome;
                Margins = Array.AsReadOnly(margins ?? Array.Empty<Margin>());
                MostAtRisk = mostAtRisk;
            }
        }

        // Absolute simulation minutes. Margins retain input order.
        public static Result Evaluate(CargoFit.Feature? declared, long pressMinute, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (pressMinute < 0 || batches == null)
                return new Result(Status.InvalidData);
            if (batches.Count == 0)
                return new Result(Status.NoBatches);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var margins = new Margin[batches.Count];
            Margin? worst = null;
            for (int i = 0; i < margins.Length; i++)
            {
                Batch batch = batches[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.HarvestMinute < 0 || batch.HarvestMinute > pressMinute ||
                    batch.MaxAgeMinutes < 0 || batch.MaxAgeMinutes > long.MaxValue - batch.HarvestMinute)
                    return new Result(Status.InvalidData);

                long deadline = batch.HarvestMinute + batch.MaxAgeMinutes;
                var margin = new Margin(batch.Id, deadline - pressMinute);
                margins[i] = margin;
                if (!worst.HasValue || margin.Minutes < worst.Value.Minutes ||
                    (margin.Minutes == worst.Value.Minutes && string.CompareOrdinal(margin.Id, worst.Value.Id) < 0))
                    worst = margin;
            }

            return new Result(Status.Success, margins, worst);
        }
    }
}
