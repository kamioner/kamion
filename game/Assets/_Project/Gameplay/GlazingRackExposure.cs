using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackExposure
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Exhausted }

        // Half-open simulation minutes [FromMinute, ToMinute).
        public readonly struct Span
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Span(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? TotalMinutes;
            public readonly long? ExhaustedAtMinute;

            internal Result(Status state, long? totalMinutes = null, long? exhaustedAtMinute = null)
            {
                State = state;
                TotalMinutes = totalMinutes;
                ExhaustedAtMinute = exhaustedAtMinute;
            }
        }

        // WORKING_VALUE inputs are fictional. Overlapping rain or cover gaps count once.
        // NoSolution means valid data whose exposure never reaches the positive limit.
        public static Result Evaluate(CargoFit.Feature? declared, long limitMinutes,
            IReadOnlyList<Span> rain, IReadOnlyList<Span> uncovered)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown)
                return new Result(Status.Unknown);
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(Status.Incompatible);

            if (limitMinutes <= 0 || rain == null || uncovered == null)
                return new Result(Status.InvalidInput);

            if (!TryUnion(rain, out var rainUnion) || !TryUnion(uncovered, out var coverGaps))
                return new Result(Status.InvalidInput);

            try
            {
                long total = 0;
                long? exhausted = null;
                int i = 0, j = 0;
                while (i < rainUnion.Count && j < coverGaps.Count)
                {
                    long from = Math.Max(rainUnion[i].From, coverGaps[j].From);
                    long to = Math.Min(rainUnion[i].To, coverGaps[j].To);
                    if (from < to)
                    {
                        long duration = to - from;
                        if (!exhausted.HasValue && duration >= limitMinutes - total)
                            exhausted = checked(from + (limitMinutes - total));
                        total = checked(total + duration);
                    }

                    if (rainUnion[i].To < coverGaps[j].To) i++;
                    else j++;
                }

                if (!exhausted.HasValue)
                    return new Result(Status.NoSolution, total);
                return new Result(Status.Exhausted, total, exhausted);
            }
            catch (OverflowException)
            {
                return new Result(Status.InvalidInput);
            }
        }

        static bool TryUnion(IReadOnlyList<Span> spans, out List<(long From, long To)> merged)
        {
            merged = new List<(long From, long To)>();
            var copy = new Span[spans.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < spans.Count; i++)
            {
                var span = spans[i];
                if (string.IsNullOrWhiteSpace(span.Id) || !ids.Add(span.Id) ||
                    span.FromMinute < 0 || span.ToMinute <= span.FromMinute)
                    return false;
                copy[i] = span;
            }

            Array.Sort(copy, (a, b) =>
            {
                int order = a.FromMinute.CompareTo(b.FromMinute);
                if (order != 0) return order;
                order = a.ToMinute.CompareTo(b.ToMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            foreach (var span in copy)
            {
                if (merged.Count == 0 || span.FromMinute > merged[merged.Count - 1].To)
                    merged.Add((span.FromMinute, span.ToMinute));
                else if (span.ToMinute > merged[merged.Count - 1].To)
                    merged[merged.Count - 1] = (merged[merged.Count - 1].From, span.ToMinute);
            }
            return true;
        }
    }
}
