using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelCollectionWindow
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long OpenMinute;
            public readonly long CloseMinute;

            public Window(string id, long openMinute, long closeMinute)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Found }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly long? StartMinute;
            public readonly IReadOnlyList<string> Ids;

            internal Result(CargoFit.Verdict fit, Outcome status, long? start = null,
                IReadOnlyList<string> ids = null)
            {
                Fit = fit;
                Status = status;
                StartMinute = start;
                Ids = ids ?? Array.Empty<string>();
            }
        }

        // All windows belong to one warehouse. Service may start on arrival.
        public static Result Find(CargoFit.Feature? declared, IReadOnlyList<Window> windows,
            long arrivalMinute, long serviceMinutes, int requiredCount)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (windows == null || arrivalMinute < 0 || serviceMinutes <= 0 ||
                requiredCount <= 0 || arrivalMinute > long.MaxValue - serviceMinutes)
                return invalid;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var starts = new List<long>();
            var deadlines = new List<long>();
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !seen.Add(window.Id) ||
                    window.OpenMinute < 0 || window.CloseMinute <= window.OpenMinute)
                    return invalid;

                // [open, close) permits starts through close - service, inclusive.
                long first = Math.Max(arrivalMinute, window.OpenMinute);
                long last = window.CloseMinute - serviceMinutes;
                if (first > last) continue;
                starts.Add(first);
                deadlines.Add(last);
            }

            starts.Sort();
            deadlines.Sort();
            int expired = 0;
            for (int i = 0; i < starts.Count; i++)
            {
                long start = starts[i];
                while (deadlines[expired] < start) expired++;
                if (i + 1 - expired < requiredCount) continue;

                // Include every tie at this minute, even starts later in the sorted list.
                var ids = new List<string>();
                foreach (var window in windows)
                    if (window.OpenMinute <= start && start <= window.CloseMinute - serviceMinutes)
                        ids.Add(window.Id);

                ids.Sort(StringComparer.Ordinal);
                return new Result(fit, Outcome.Found, start, ids.GetRange(0, requiredCount).AsReadOnly());
            }

            return new Result(fit, Outcome.NoSolution);
        }
    }
}
