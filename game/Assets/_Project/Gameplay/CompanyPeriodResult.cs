using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public sealed class CompanyPeriodResult
    {
        public decimal OpeningPln { get; }
        public decimal CalculatedClosingPln { get; }
        public decimal CalculatedResultPln => CalculatedClosingPln - OpeningPln;
        public decimal? ObservedClosingPln { get; }

        private CompanyPeriodResult(CompanyDaySeries.Day first, CompanyDaySeries.Day last)
        {
            OpeningPln = first.OpeningPln;
            CalculatedClosingPln = last.CalculatedClosingPln;
            ObservedClosingPln = last.ObservedClosingPln;
        }

        /// <summary>Both simulation days are inclusive and must be complete in the projected series.</summary>
        public static bool TryCalculate(IReadOnlyList<CompanyDaySeries.Day> days,
            int firstDay, int lastDay, out CompanyPeriodResult result)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));
            result = null;
            if (days.Count == 0 || firstDay > lastDay) return false;

            // Project includes empty days, so simulation days map directly to list offsets.
            int origin = days[0].SimulationDay;
            if (firstDay < origin || lastDay - origin >= days.Count) return false;

            result = new CompanyPeriodResult(days[firstDay - origin], days[lastDay - origin]);
            return true;
        }
    }
}
