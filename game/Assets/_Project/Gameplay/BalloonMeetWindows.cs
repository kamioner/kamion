using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetWindows
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long FromMinute, UntilMinute;

            public Window(string id, long fromMinute, long untilMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        public readonly struct Plan
        {
            public readonly string WindowId;
            public readonly long StartMinute, EndMinute;

            internal Plan(string windowId, long startMinute, long endMinute)
            {
                WindowId = windowId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        // Continuous simulation minutes. Invalid data throws after cargo approval.
        // A compatible trip with no plan cannot fit in any single window.
        public static (CargoFit.Verdict Verdict, Plan? Unloading) Schedule(
            CargoFit.Feature? declared, long arrivalMinute, long showMinute,
            long preparationMinutes, long unloadingMinutes, IReadOnlyList<Window> windows)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (windows == null) throw new ArgumentNullException(nameof(windows));
            if (arrivalMinute < 0) throw new ArgumentOutOfRangeException(nameof(arrivalMinute));
            if (showMinute < 0) throw new ArgumentOutOfRangeException(nameof(showMinute));
            if (preparationMinutes < 0) throw new ArgumentOutOfRangeException(nameof(preparationMinutes));
            if (unloadingMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(unloadingMinutes));

            // Subtract in stages so even two maximal durations cannot overflow.
            long deadline = showMinute - preparationMinutes;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || window.Id.Trim() != window.Id ||
                    !ids.Add(window.Id))
                    throw new ArgumentException("Expected a unique, trimmed window ID.", nameof(windows));
                if (window.FromMinute < 0 || window.UntilMinute <= window.FromMinute)
                    throw new ArgumentException("Invalid window bounds.", nameof(windows));

                long end = Math.Min(deadline, window.UntilMinute);
                if (end < unloadingMinutes) continue;
                long start = end - unloadingMinutes;
                if (start < arrivalMinute || start < window.FromMinute) continue;
                if (!best.HasValue || start > best.Value.StartMinute ||
                    (start == best.Value.StartMinute && string.CompareOrdinal(window.Id, best.Value.WindowId) < 0))
                    best = new Plan(window.Id, start, end);
            }
            return (verdict, best);
        }
    }
}
