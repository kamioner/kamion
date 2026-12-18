using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoReserve
    {
        public enum Outcome { Skipped, InvalidData, BelowReserve, Completed }

        // Consecutive [FromMinute, ToMinute) intervals. Positive rates charge, negative rates drain.
        public readonly struct Segment
        {
            public readonly string Id;
            public readonly int FromMinute, ToMinute, DeltaWhPerMinute;

            public Segment(string id, int fromMinute, int toMinute, int deltaWhPerMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                DeltaWhPerMinute = deltaWhPerMinute;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly int? RemainingWh;
            public readonly int? FirstBelowMinute;
            public readonly string FailedSegmentId;

            internal Result(CargoFit.Verdict fit, Outcome status, int? remainingWh = null,
                int? firstBelowMinute = null, string failedSegmentId = null)
            {
                Fit = fit;
                Status = status;
                RemainingWh = remainingWh;
                FirstBelowMinute = firstBelowMinute;
                FailedSegmentId = failedSegmentId;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, int capacityWh, int initialWh,
            int reserveWh, IReadOnlyList<Segment> segments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (capacityWh <= 0 || initialWh < 0 || initialWh > capacityWh ||
                reserveWh < 0 || reserveWh > capacityWh || segments == null || segments.Count == 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < segments.Count; i++)
            {
                var s = segments[i];
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id) ||
                    s.FromMinute < 0 || s.ToMinute <= s.FromMinute ||
                    (i > 0 && s.FromMinute != segments[i - 1].ToMinute))
                    return invalid;
            }

            // Already below at departure: no full minute has elapsed.
            if (initialWh < reserveWh)
                return new Result(fit, Outcome.BelowReserve, initialWh);

            long energy = initialWh;
            for (int i = 0; i < segments.Count; i++)
            {
                var s = segments[i];
                long duration = s.ToMinute - s.FromMinute;
                long rate = s.DeltaWhPerMinute;
                // Both factors originate from int, so even the full product fits in long.
                long end = energy + duration * rate;
                if (end < reserveWh)
                {
                    // Only a drain can cross the threshold. Equality is still safe.
                    long elapsed = (energy - reserveWh) / -rate + 1;
                    long remaining = Math.Max(0L, energy + elapsed * rate);
                    return new Result(fit, Outcome.BelowReserve, (int)remaining,
                        checked(s.FromMinute + (int)elapsed), s.Id);
                }
                energy = Math.Min(capacityWh, end);
            }
            return new Result(fit, Outcome.Completed, (int)energy);
        }
    }
}
