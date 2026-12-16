using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Lowest calculated closing balance across completed days of one company.</summary>
    public sealed class DayBalanceExtremes
    {
        public decimal? MinimumClosingPln { get; }
        public IReadOnlyList<int> SimulationDays { get; }

        private DayBalanceExtremes(decimal? minimum, List<int> days)
        {
            MinimumClosingPln = minimum;
            SimulationDays = days.AsReadOnly();
        }

        public static DayBalanceExtremes FindMinimum(IEnumerable<CompanyDaySeries.Day> days)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            decimal? minimum = null;
            var matches = new List<int>();
            foreach (var day in days)
            {
                decimal closing = day.CalculatedClosingPln;
                if (!minimum.HasValue || closing < minimum.Value)
                {
                    minimum = closing;
                    matches.Clear();
                }
                if (closing == minimum)
                    matches.Add(day.SimulationDay);
            }

            matches.Sort();
            return new DayBalanceExtremes(minimum, matches);
        }
    }
}
