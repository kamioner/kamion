using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Inclusive range of consecutive completed days with journal events.</summary>
    public readonly struct OperatingStreak
    {
        public int StartDay { get; }
        public int EndDay { get; }
        public int Length => EndDay - StartDay + 1;

        private OperatingStreak(int startDay, int endDay)
        {
            StartDay = startDay;
            EndDay = endDay;
        }

        /// <summary>Reads one company's days in chronological order. Returns null if none are active.</summary>
        public static OperatingStreak? FindLongest(IEnumerable<CompanyDaySeries.Day> days)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            OperatingStreak? best = null;
            int length = 0;
            int previous = 0;
            foreach (var day in days)
            {
                if (day.EventIds.Count == 0)
                {
                    length = 0;
                    continue;
                }

                int current = day.SimulationDay;
                length = length > 0 && current == previous + 1 ? length + 1 : 1;
                previous = current;

                // In chronological order an equal length always has a later end.
                if (!best.HasValue || length >= best.Value.Length)
                    best = new OperatingStreak(current - length + 1, current);
            }
            return best;
        }
    }
}
