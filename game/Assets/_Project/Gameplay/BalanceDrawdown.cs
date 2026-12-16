using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Largest fall in one chronological CompanyDaySeries projection.</summary>
    public readonly struct BalanceDrawdown
    {
        public decimal AmountPln { get; }
        // Both days are absent if no balance fell below a previous peak.
        public int? PeakDay { get; }
        public bool PeakIsOpening { get; }
        public int? TroughDay { get; }

        private BalanceDrawdown(decimal amount, int peakDay, bool opening, int troughDay)
        {
            AmountPln = amount;
            PeakDay = peakDay;
            PeakIsOpening = opening;
            TroughDay = troughDay;
        }

        public static BalanceDrawdown Calculate(IReadOnlyList<CompanyDaySeries.Day> days)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));
            if (days.Count == 0) return default;

            decimal peak = days[0].OpeningPln;
            int peakDay = days[0].SimulationDay;
            bool opening = true;
            BalanceDrawdown best = default;
            foreach (var day in days)
            {
                // Strict comparisons keep the earliest peak and first matching trough.
                decimal closing = day.CalculatedClosingPln;
                if (closing > peak)
                {
                    peak = closing;
                    peakDay = day.SimulationDay;
                    opening = false;
                }
                else if (peak - closing > best.AmountPln)
                {
                    best = new BalanceDrawdown(peak - closing, peakDay, opening, day.SimulationDay);
                }
            }
            return best;
        }
    }
}
