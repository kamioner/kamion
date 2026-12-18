using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoExposure
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long From, To, BudgetMinutes;
            public readonly int ThresholdTenthsC;

            public Batch(string id, long from, long to, int thresholdTenthsC, long budgetMinutes)
            {
                Id = id;
                From = from;
                To = to;
                ThresholdTenthsC = thresholdTenthsC;
                BudgetMinutes = budgetMinutes;
            }
        }

        public readonly struct Reading
        {
            public readonly long From, To;
            public readonly int TenthsC;

            public Reading(long from, long to, int tenthsC)
            {
                From = from;
                To = to;
                TenthsC = tenthsC;
            }
        }

        public enum Status { Blocked, InvalidInput, Evaluated }

        public readonly struct Exposure
        {
            public readonly string Id;
            public readonly long KnownMinutes, MissingMinutes;
            public readonly bool RequiresInspection;
            public bool MissingData => MissingMinutes > 0;

            internal Exposure(Batch batch, long knownMinutes, long missingMinutes)
            {
                Id = batch.Id;
                KnownMinutes = knownMinutes;
                MissingMinutes = missingMinutes;
                // Even incomplete observations can prove an overrun.
                RequiresInspection = knownMinutes > batch.BudgetMinutes;
            }
        }

        // Simulation minutes [From, To). Empty telemetry means no observations.
        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Exposure> Results)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Reading> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, Array.Empty<Exposure>());

            var invalid = (fit, Status.InvalidInput, Array.Empty<Exposure>());
            if (batches == null || batches.Count == 0 || readings == null) return invalid;

            var loads = new List<Batch>(batches);
            loads.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            string previous = null;
            foreach (var batch in loads)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Id != batch.Id.Trim() ||
                    batch.Id == previous || batch.From < 0 || batch.To <= batch.From ||
                    batch.BudgetMinutes < 0 || batch.ThresholdTenthsC < -2731)
                    return invalid;
                previous = batch.Id;
            }

            var samples = new List<Reading>(readings);
            samples.Sort((a, b) => a.From.CompareTo(b.From));
            long end = 0;
            foreach (var sample in samples)
            {
                if (sample.From < end || sample.To <= sample.From || sample.TenthsC < -2731)
                    return invalid;
                end = sample.To;
            }

            var results = new List<Exposure>(loads.Count);
            foreach (var batch in loads)
            {
                // Disjoint intersections bound both sums by the nonnegative trip duration.
                long missing = batch.To - batch.From;
                long known = 0;
                foreach (var sample in samples)
                {
                    if (sample.From >= batch.To) break;
                    if (sample.To <= batch.From) continue;
                    long minutes = Math.Min(batch.To, sample.To) - Math.Max(batch.From, sample.From);
                    missing -= minutes;
                    if (sample.TenthsC > batch.ThresholdTenthsC) known = checked(known + minutes);
                }
                results.Add(new Exposure(batch, known, missing));
            }
            return (fit, Status.Evaluated, results.AsReadOnly());
        }
    }
}
