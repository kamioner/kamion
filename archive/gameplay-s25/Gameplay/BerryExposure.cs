using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryExposure
    {
        // Absolute simulation minutes [FromMinute, ToMinute). Temperatures in 0.1 °C.
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute, BudgetTenthsCMinutes;
            public readonly int ThresholdTenthsC;

            public Batch(string id, long fromMinute, long toMinute, int thresholdTenthsC, long budgetTenthsCMinutes)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                ThresholdTenthsC = thresholdTenthsC;
                BudgetTenthsCMinutes = budgetTenthsCMinutes;
            }
        }

        public readonly struct Reading
        {
            public readonly long FromMinute, ToMinute;
            public readonly int TenthsC;

            public Reading(long fromMinute, long toMinute, int tenthsC)
            {
                FromMinute = fromMinute;
                ToMinute = toMinute;
                TenthsC = tenthsC;
            }
        }

        // A null total indicates a gap. A crossing before that gap is still certain.
        public readonly struct Result
        {
            public readonly string Id;
            public readonly long? TotalTenthsCMinutes, FirstExceededMinute;
            public bool Incomplete => !TotalTenthsCMinutes.HasValue;

            internal Result(string id, long? total, long? first)
            {
                Id = id;
                TotalTenthsCMinutes = total;
                FirstExceededMinute = first;
            }
        }

        // Invalid data throws ArgumentException or OverflowException. Equipment failures
        // return CargoFit's verdict and missing features without batch results.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing,
            IReadOnlyList<Result> Results) Evaluate(CargoFit.Feature? declared,
            IReadOnlyList<Batch> batches, IReadOnlyList<Reading> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, Array.Empty<Result>());

            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (readings == null) throw new ArgumentNullException(nameof(readings));
            if (batches.Count == 0) throw new ArgumentException("No batches.", nameof(batches));

            var ordered = new List<Reading>(readings);
            ordered.Sort((a, b) => a.FromMinute.CompareTo(b.FromMinute));
            long end = 0;
            foreach (var r in ordered)
            {
                if (r.FromMinute < end || r.ToMinute <= r.FromMinute || r.TenthsC < -2731)
                    throw new ArgumentException("Invalid or overlapping readings.", nameof(readings));
                end = r.ToMinute;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Result>(batches.Count);
            foreach (var b in batches)
            {
                if (string.IsNullOrWhiteSpace(b.Id) || b.Id.Trim() != b.Id || !ids.Add(b.Id))
                    throw new ArgumentException("Invalid or duplicate batch ID.", nameof(batches));
                if (b.FromMinute < 0 || b.ToMinute <= b.FromMinute ||
                    b.ThresholdTenthsC < -2731 || b.BudgetTenthsCMinutes < 0)
                    throw new ArgumentException("Invalid batch interval, temperature or budget.", nameof(batches));
                results.Add(Measure(b, ordered));
            }

            results.Sort((a, b) =>
            {
                int order = b.FirstExceededMinute.HasValue.CompareTo(a.FirstExceededMinute.HasValue);
                if (order == 0) order = Nullable.Compare(a.FirstExceededMinute, b.FirstExceededMinute);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            return (fit.Status, fit.Missing, results.AsReadOnly());
        }

        private static Result Measure(Batch batch, List<Reading> readings)
        {
            long cursor = batch.FromMinute, total = 0;
            long? first = null;
            foreach (var r in readings)
            {
                if (r.ToMinute <= cursor) continue;
                if (r.FromMinute > cursor) break;
                long end = Math.Min(batch.ToMinute, r.ToMinute);
                long excess = Math.Max(0L, (long)r.TenthsC - batch.ThresholdTenthsC);
                checked
                {
                    long next = total + excess * (end - cursor);
                    // Integer division counts complete minutes still within budget.
                    if (!first.HasValue && next > batch.BudgetTenthsCMinutes)
                        first = cursor + (batch.BudgetTenthsCMinutes - total) / excess + 1;
                    total = next;
                }
                cursor = end;
                if (cursor == batch.ToMinute) return new Result(batch.Id, total, first);
            }
            return new Result(batch.Id, null, first);
        }
    }
}
