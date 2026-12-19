using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulMidnight
    {
        public const long MinutesPerDay = 24L * 60L;

        public enum Outcome
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Calculated
        }

        public readonly struct Rate
        {
            public readonly string Id;
            public readonly long GroszePerMinute;

            public Rate(string id, long groszePerMinute)
            {
                Id = id;
                GroszePerMinute = groszePerMinute;
            }
        }

        public readonly struct Run
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly string RateId;

            public Run(string id, long startMinute, long endMinute, string rateId)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
                RateId = rateId;
            }
        }

        public readonly struct DayTotal
        {
            public readonly long DayIndex;
            public readonly long Minutes;
            public readonly long CostGrosze;

            internal DayTotal(long dayIndex, long minutes, long costGrosze)
            {
                DayIndex = dayIndex;
                Minutes = minutes;
                CostGrosze = costGrosze;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<DayTotal> Days { get; }
            public long PeriodCount { get; }
            public long TotalMinutes { get; }
            public long TotalCostGrosze { get; }
            public long ChecksumMinutes { get; }
            public long ChecksumCostGrosze { get; }
            public bool ChecksumValid => ChecksumMinutes == TotalMinutes && ChecksumCostGrosze == TotalCostGrosze;

            internal Report(IReadOnlyList<DayTotal> days, long periodCount,
                long totalMinutes, long totalCostGrosze,
                long checksumMinutes, long checksumCostGrosze)
            {
                Days = days;
                PeriodCount = periodCount;
                TotalMinutes = totalMinutes;
                TotalCostGrosze = totalCostGrosze;
                ChecksumMinutes = checksumMinutes;
                ChecksumCostGrosze = checksumCostGrosze;
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<CargoFit.Feature> Missing { get; }
            public Report Output { get; }
            public string Error { get; }

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing, Report output, string error)
            {
                Status = status;
                Missing = missing;
                Output = output;
                Error = error;
            }
        }

        // Splits non-overlapping half-open refrigeration unit runs [StartMinute, EndMinute)
        // across continuous simulation days [d * 1440, (d + 1) * 1440).
        // A run ending exactly at midnight does not create an entry for the next day.
        public static Result Calculate(
            CargoFit.Feature? declared,
            IReadOnlyList<Rate> rates,
            IReadOnlyList<Run> runs)
        {
            const CargoFit.Feature required = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, Array.Empty<CargoFit.Feature>(), null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
            {
                var missingCopy = new CargoFit.Feature[fit.Missing.Count];
                for (int i = 0; i < fit.Missing.Count; i++)
                    missingCopy[i] = fit.Missing[i];
                return new Result(Outcome.Incompatible, Array.AsReadOnly(missingCopy), null, null);
            }

            if (rates == null)
                return Invalid("Rates collection is null.");
            if (runs == null)
                return Invalid("Runs collection is null.");

            var rateMap = new Dictionary<string, long>(rates.Count, StringComparer.Ordinal);
            for (int i = 0; i < rates.Count; i++)
            {
                var rate = rates[i];
                if (!IsValidId(rate.Id))
                    return Invalid("Rate ID must be non-empty and trimmed.");
                if (rate.GroszePerMinute < 0)
                    return Invalid("Rate '" + rate.Id + "' must be non-negative.");
                if (rateMap.ContainsKey(rate.Id))
                    return Invalid("Duplicate rate ID '" + rate.Id + "'.");
                rateMap.Add(rate.Id, rate.GroszePerMinute);
            }

            var runIds = new HashSet<string>(StringComparer.Ordinal);
            var orderedRuns = new List<Run>(runs.Count);
            for (int i = 0; i < runs.Count; i++)
            {
                var run = runs[i];
                if (!IsValidId(run.Id))
                    return Invalid("Run ID must be non-empty and trimmed.");
                if (!runIds.Add(run.Id))
                    return Invalid("Duplicate run ID '" + run.Id + "'.");
                if (!IsValidId(run.RateId) || !rateMap.ContainsKey(run.RateId))
                    return Invalid("Run '" + run.Id + "' references unknown rate ID '" + (run.RateId ?? string.Empty) + "'.");
                if (run.StartMinute < 0)
                    return Invalid("Run '" + run.Id + "' has negative start minute.");
                if (run.EndMinute <= run.StartMinute)
                    return Invalid("Run '" + run.Id + "' must have end minute greater than start minute.");
                orderedRuns.Add(run);
            }

            orderedRuns.Sort(CompareRuns);

            // Detect overlapping runs [StartMinute, EndMinute). Touching boundaries are valid.
            for (int i = 1; i < orderedRuns.Count; i++)
            {
                var prev = orderedRuns[i - 1];
                var curr = orderedRuns[i];
                if (curr.StartMinute < prev.EndMinute)
                {
                    return new Result(
                        Outcome.Infeasible,
                        Array.Empty<CargoFit.Feature>(),
                        null,
                        "Runs '" + prev.Id + "' and '" + curr.Id + "' overlap.");
                }
            }

            var dayBuckets = new SortedDictionary<long, (long Minutes, long CostGrosze)>();
            long totalMinutes = 0;
            long totalCostGrosze = 0;

            for (int i = 0; i < orderedRuns.Count; i++)
            {
                var run = orderedRuns[i];
                long rate = rateMap[run.RateId];
                long cursor = run.StartMinute;

                while (cursor < run.EndMinute)
                {
                    long dayIndex = cursor / MinutesPerDay;
                    long remainingInDay = MinutesPerDay - (cursor % MinutesPerDay);
                    long remainingInRun = run.EndMinute - cursor;
                    long slice = remainingInRun < remainingInDay ? remainingInRun : remainingInDay;
                    long sliceCost = checked(slice * rate);

                    dayBuckets.TryGetValue(dayIndex, out var bucket);
                    dayBuckets[dayIndex] = (
                        checked(bucket.Minutes + slice),
                        checked(bucket.CostGrosze + sliceCost));

                    totalMinutes = checked(totalMinutes + slice);
                    totalCostGrosze = checked(totalCostGrosze + sliceCost);
                    cursor = checked(cursor + slice);
                }
            }

            var days = new List<DayTotal>(dayBuckets.Count);
            long checksumMinutes = 0;
            long checksumCostGrosze = 0;
            foreach (var entry in dayBuckets)
            {
                var total = new DayTotal(entry.Key, entry.Value.Minutes, entry.Value.CostGrosze);
                days.Add(total);
                checksumMinutes = checked(checksumMinutes + total.Minutes);
                checksumCostGrosze = checked(checksumCostGrosze + total.CostGrosze);
            }

            var report = new Report(
                days.AsReadOnly(),
                orderedRuns.Count,
                totalMinutes,
                totalCostGrosze,
                checksumMinutes,
                checksumCostGrosze);

            return new Result(Outcome.Calculated, Array.Empty<CargoFit.Feature>(), report, null);
        }

        private static int CompareRuns(Run a, Run b)
        {
            int cmp = a.StartMinute.CompareTo(b.StartMinute);
            if (cmp != 0) return cmp;
            cmp = a.EndMinute.CompareTo(b.EndMinute);
            if (cmp != 0) return cmp;
            return string.Compare(a.Id, b.Id, StringComparison.Ordinal);
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(Outcome.InvalidData, Array.Empty<CargoFit.Feature>(), null, error);
        }
    }
}
