using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoDryingWindow
    {
        public enum Status { Unknown, Incompatible, InvalidData, Insufficient, Ready }

        public readonly struct Period
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Period(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? DriedMinutes;
            public readonly long? MissingMinutes;

            internal Result(Status state, long? dried = null, long? missing = null)
            {
                State = state;
                DriedMinutes = dried;
                MissingMinutes = missing;
            }
        }

        // One lot per call. Period IDs identify definitions, even when their times coincide.
        public static Result Evaluate(CargoFit.Feature? declared, string lotId, long dugMinute,
            long arrivalMinute, long requiredMinutes, IReadOnlyList<Period> periods)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (string.IsNullOrWhiteSpace(lotId) || dugMinute < 0 || arrivalMinute < dugMinute ||
                requiredMinutes < 0 || periods == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Period>();
            foreach (var period in periods)
            {
                if (string.IsNullOrWhiteSpace(period.Id) || !ids.Add(period.Id) ||
                    period.StartMinute < 0 || period.EndMinute <= period.StartMinute)
                    return new Result(Status.InvalidData);

                if (period.EndMinute > dugMinute && period.StartMinute < arrivalMinute)
                    ordered.Add(period);
            }

            ordered.Sort((a, b) =>
            {
                int byStart = a.StartMinute.CompareTo(b.StartMinute);
                return byStart != 0 ? byStart : string.CompareOrdinal(a.Id, b.Id);
            });

            // Only count uncovered tails in [dugMinute, arrivalMinute).
            // Their total cannot exceed arrivalMinute - dugMinute, even at long.MaxValue.
            long cursor = dugMinute;
            long dried = 0;
            foreach (var period in ordered)
            {
                long start = Math.Max(cursor, period.StartMinute);
                long end = Math.Min(arrivalMinute, period.EndMinute);
                if (end <= start) continue;

                dried = checked(dried + (end - start));
                cursor = end;
            }

            long missing = Math.Max(0L, requiredMinutes - dried);
            return new Result(missing == 0 ? Status.Ready : Status.Insufficient, dried, missing);
        }
    }
}
