using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulExposure
    {
        // Physical lower bound in 0.1 °C (-273.1 °C).
        public const int AbsoluteZeroTenthsC = -2731;

        public enum Outcome
        {
            Unknown,
            Incompatible,
            WithinLimit,
            LimitExceeded
        }

        public enum Zone
        {
            Within,
            Below,
            Above
        }

        // Contiguous half-open interval [FromMinute, ToMinute) in continuous simulation minutes.
        // Temperature is expressed in tenths of a degree Celsius (0.1 °C).
        public readonly struct Period
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;
            public readonly int TenthsC;

            public Period(string id, long fromMinute, long toMinute, int tenthsC)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                TenthsC = tenthsC;
            }
        }

        public readonly struct PeriodSummary
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;
            public readonly long DurationMinutes;
            public readonly int TenthsC;
            public readonly Zone Zone;
            public readonly long CumulativeOutsideMinutes;
            public readonly bool ExceededHere;

            internal PeriodSummary(
                string id,
                long fromMinute,
                long toMinute,
                long durationMinutes,
                int tenthsC,
                Zone zone,
                long cumulativeOutsideMinutes,
                bool exceededHere)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                DurationMinutes = durationMinutes;
                TenthsC = tenthsC;
                Zone = zone;
                CumulativeOutsideMinutes = cumulativeOutsideMinutes;
                ExceededHere = exceededHere;
            }
        }

        public sealed class Result
        {
            public long TotalDurationMinutes { get; }
            public long TotalWithinMinutes { get; }
            public long TotalOutsideMinutes { get; }
            public long MinutesBelowNorm { get; }
            public long MinutesAboveNorm { get; }
            public int OutsidePeriodCount { get; }
            public long LimitMinutes { get; }
            public long ExcessOverLimitMinutes { get; }
            // First full simulation minute where cumulative outside time strictly exceeds LimitMinutes:
            // period.FromMinute + (LimitMinutes - outsideBeforePeriod) + 1. Null when WithinLimit.
            public long? FirstExceededMinute { get; }
            public string FirstExceededPeriodId { get; }
            public IReadOnlyList<PeriodSummary> Periods { get; }

            internal Result(
                long totalDurationMinutes,
                long totalWithinMinutes,
                long totalOutsideMinutes,
                long minutesBelowNorm,
                long minutesAboveNorm,
                int outsidePeriodCount,
                long limitMinutes,
                long excessOverLimitMinutes,
                long? firstExceededMinute,
                string firstExceededPeriodId,
                IReadOnlyList<PeriodSummary> periods)
            {
                TotalDurationMinutes = totalDurationMinutes;
                TotalWithinMinutes = totalWithinMinutes;
                TotalOutsideMinutes = totalOutsideMinutes;
                MinutesBelowNorm = minutesBelowNorm;
                MinutesAboveNorm = minutesAboveNorm;
                OutsidePeriodCount = outsidePeriodCount;
                LimitMinutes = limitMinutes;
                ExcessOverLimitMinutes = excessOverLimitMinutes;
                FirstExceededMinute = firstExceededMinute;
                FirstExceededPeriodId = firstExceededPeriodId;
                Periods = periods;
            }
        }

        // Sums minutes outside the closed norm [minTenthsC, maxTenthsC] across consecutive contiguous
        // constant-temperature periods [FromMinute, ToMinute). Returning to the norm never resets
        // accumulated outside time. Equipment failures return CargoFit's verdict without a result.
        // Invalid inputs throw ArgumentNullException, ArgumentOutOfRangeException or ArgumentException;
        // arithmetic overflow throws OverflowException.
        public static (Outcome Status, IReadOnlyList<CargoFit.Feature> Missing, Result Output) Evaluate(
            CargoFit.Feature? declared,
            int minTenthsC,
            int maxTenthsC,
            long limitMinutes,
            IReadOnlyList<Period> periods)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, fit.Missing, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, fit.Missing, null);

            if (minTenthsC < AbsoluteZeroTenthsC)
                throw new ArgumentOutOfRangeException(nameof(minTenthsC), "Temperature cannot be below -273.1 C.");
            if (maxTenthsC < AbsoluteZeroTenthsC)
                throw new ArgumentOutOfRangeException(nameof(maxTenthsC), "Temperature cannot be below -273.1 C.");
            if (minTenthsC > maxTenthsC)
                throw new ArgumentException("Minimum norm temperature cannot exceed maximum norm temperature.", nameof(minTenthsC));
            if (limitMinutes < 0)
                throw new ArgumentOutOfRangeException(nameof(limitMinutes), "Exposure limit cannot be negative.");
            if (periods == null)
                throw new ArgumentNullException(nameof(periods));
            if (periods.Count == 0)
                throw new ArgumentException("At least one temperature period is required.", nameof(periods));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var summaries = new List<PeriodSummary>(periods.Count);

            long prevToMinute = 0;
            long totalDuration = 0;
            long totalWithin = 0;
            long totalOutside = 0;
            long minutesBelow = 0;
            long minutesAbove = 0;
            int outsidePeriodCount = 0;
            long? firstExceededMinute = null;
            string firstExceededPeriodId = null;

            for (int i = 0; i < periods.Count; i++)
            {
                Period p = periods[i];
                if (string.IsNullOrWhiteSpace(p.Id) || p.Id.Trim() != p.Id || !ids.Add(p.Id))
                    throw new ArgumentException("Period IDs must be nonblank, trimmed and unique (ordinal).", nameof(periods));
                if (p.FromMinute < 0 || p.ToMinute <= p.FromMinute)
                    throw new ArgumentException("Period interval must satisfy 0 <= FromMinute < ToMinute.", nameof(periods));
                if (p.TenthsC < AbsoluteZeroTenthsC)
                    throw new ArgumentOutOfRangeException(nameof(periods), "Period temperature cannot be below -273.1 C.");

                if (i > 0)
                {
                    if (p.FromMinute < prevToMinute)
                        throw new ArgumentException("Periods overlap or move backwards in time.", nameof(periods));
                    if (p.FromMinute > prevToMinute)
                        throw new ArgumentException("Periods must be contiguous without gaps.", nameof(periods));
                }

                long duration = checked(p.ToMinute - p.FromMinute);
                totalDuration = checked(totalDuration + duration);

                Zone zone;
                bool exceededHere = false;
                if (p.TenthsC < minTenthsC)
                {
                    zone = Zone.Below;
                    long before = totalOutside;
                    totalOutside = checked(totalOutside + duration);
                    minutesBelow = checked(minutesBelow + duration);
                    outsidePeriodCount = checked(outsidePeriodCount + 1);
                    if (!firstExceededMinute.HasValue && totalOutside > limitMinutes)
                    {
                        long remaining = limitMinutes - before;
                        firstExceededMinute = checked(p.FromMinute + remaining + 1);
                        firstExceededPeriodId = p.Id;
                        exceededHere = true;
                    }
                }
                else if (p.TenthsC > maxTenthsC)
                {
                    zone = Zone.Above;
                    long before = totalOutside;
                    totalOutside = checked(totalOutside + duration);
                    minutesAbove = checked(minutesAbove + duration);
                    outsidePeriodCount = checked(outsidePeriodCount + 1);
                    if (!firstExceededMinute.HasValue && totalOutside > limitMinutes)
                    {
                        long remaining = limitMinutes - before;
                        firstExceededMinute = checked(p.FromMinute + remaining + 1);
                        firstExceededPeriodId = p.Id;
                        exceededHere = true;
                    }
                }
                else
                {
                    zone = Zone.Within;
                    totalWithin = checked(totalWithin + duration);
                }

                summaries.Add(new PeriodSummary(
                    p.Id,
                    p.FromMinute,
                    p.ToMinute,
                    duration,
                    p.TenthsC,
                    zone,
                    totalOutside,
                    exceededHere));

                prevToMinute = p.ToMinute;
            }

            Outcome status = firstExceededMinute.HasValue ? Outcome.LimitExceeded : Outcome.WithinLimit;
            long excessOverLimit = firstExceededMinute.HasValue ? checked(totalOutside - limitMinutes) : 0L;

            var result = new Result(
                totalDuration,
                totalWithin,
                totalOutside,
                minutesBelow,
                minutesAbove,
                outsidePeriodCount,
                limitMinutes,
                excessOverLimit,
                firstExceededMinute,
                firstExceededPeriodId,
                summaries.AsReadOnly());

            return (status, fit.Missing, result);
        }
    }
}
