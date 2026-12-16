using System;
using System.Collections.Generic;
using Day = Game.Gameplay.CompanyDaySeries.Day;

namespace Game.Gameplay
{
    public static class RollingEarningsPeak
    {
        /// <summary>Returns the earliest best complete window in series order, or null if none exists.</summary>
        public static (int FirstDay, int LastDay, decimal TotalPln)? Find(
            IReadOnlyList<Day> days, int length)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));

            (int FirstDay, int LastDay, decimal TotalPln)? best = null;
            int start = 0;
            decimal total = 0m;
            for (int i = 0; i < days.Count; i++)
            {
                Day day = days[i];
                if (i > 0 && day.SimulationDay != days[i - 1].SimulationDay + 1)
                {
                    start = i;
                    total = 0m;
                }

                total += Change(day);
                if (i - start + 1 < length) continue;

                int first = days[start].SimulationDay;
                if (!best.HasValue || total > best.Value.TotalPln ||
                    (total == best.Value.TotalPln && first < best.Value.FirstDay))
                    best = (first, day.SimulationDay, total);

                total -= Change(days[start]);
                start++;
            }
            return best;
        }

        static decimal Change(Day day) => day.CalculatedClosingPln - day.OpeningPln;
    }
}
