using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Loading times in continuous simulation seconds, in Find order.</summary>
    public static class BackhaulClosingWindow
    {
        public enum Status { Fits, TooLate, MissingWindow }

        public readonly struct Result
        {
            public readonly string OfferId;
            public readonly Status Decision;
            // A rejected attempt still shows when loading would finish.
            public readonly long? Start, End, WaitSeconds;

            internal Result(string id, Status decision, long? start, long? end, long? wait)
            {
                OfferId = id;
                Decision = decision;
                Start = start;
                End = end;
                WaitSeconds = wait;
            }
        }

        /// <summary>One inclusive window per offer. Use next-day timestamps across midnight.</summary>
        public static IReadOnlyList<Result> Evaluate(BackhaulIndex index, string deliveryCompanyId,
            string baseCompanyId, long arrival, long serviceSeconds,
            IEnumerable<(string OfferId, long Open, long Close)> windows)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (windows == null) throw new ArgumentNullException(nameof(windows));
            if (serviceSeconds < 0) throw new ArgumentOutOfRangeException(nameof(serviceSeconds));

            var ids = index.Find(deliveryCompanyId, baseCompanyId);
            if (ids.Count == 0) return Array.Empty<Result>();

            var byId = new Dictionary<string, (long Open, long Close)>(StringComparer.Ordinal);
            foreach (var window in windows)
            {
                if (window.Close < window.Open)
                    throw new ArgumentException("Closing precedes opening.", nameof(windows));
                byId.Add(window.OfferId, (window.Open, window.Close));
            }

            var results = new List<Result>(ids.Count);
            foreach (var id in ids)
            {
                if (!byId.TryGetValue(id, out var window))
                {
                    results.Add(new Result(id, Status.MissingWindow, null, null, null));
                    continue;
                }

                long start = Math.Max(arrival, window.Open);
                long end = checked(start + serviceSeconds);
                var decision = end <= window.Close ? Status.Fits : Status.TooLate;
                results.Add(new Result(id, decision, start, end, checked(start - arrival)));
            }
            return results.AsReadOnly();
        }
    }
}
