using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShiftReserveFloor
    {
        /// <summary>Largest closing shortfall in input order. No shortfall returns (0, null).</summary>
        public static (decimal MaxShortfallPln, int? FirstSimulationDay) Calculate(
            IReadOnlyList<CompanyDaySeries.Day> days, decimal reservePln)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            decimal lowestClosing = reservePln;
            int? firstDay = null;
            for (int i = 0; i < days.Count; i++)
            {
                var day = days[i];
                if (day.CalculatedClosingPln >= lowestClosing) continue;
                lowestClosing = day.CalculatedClosingPln;
                firstDay = day.SimulationDay;
            }
            return (reservePln - lowestClosing, firstDay);
        }
    }
}
