using System;
using System.Collections.Generic;
using Day = Game.Gameplay.CompanyDaySeries.Day;

namespace Game.Gameplay
{
    /// <summary>Consecutive losses ending on a requested completed simulation day.</summary>
    public static class CompanyLossRun
    {
        public enum StopReason { MissingDay, Zero, Profit, Gap, StartOfHistory }

        public readonly struct Result
        {
            public int DayCount { get; }
            public decimal LossPln { get; }
            public StopReason Reason { get; }

            internal Result(int count, decimal loss, StopReason reason)
            {
                DayCount = count;
                LossPln = loss;
                Reason = reason;
            }
        }

        // First entry wins for duplicate days. A gap requires an older entry beyond it.
        public static Result Calculate(IEnumerable<Day> days, int simulationDay)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            var changes = new Dictionary<int, decimal>();
            int earliest = simulationDay;
            foreach (var day in days)
            {
                if (day.SimulationDay > simulationDay || changes.ContainsKey(day.SimulationDay))
                    continue;

                changes.Add(day.SimulationDay, day.CalculatedClosingPln - day.OpeningPln);
                earliest = Math.Min(earliest, day.SimulationDay);
            }

            int count = 0;
            decimal loss = 0m;
            for (int current = simulationDay; ; current--)
            {
                if (!changes.TryGetValue(current, out decimal change))
                    return new Result(count, loss, count == 0 ? StopReason.MissingDay : StopReason.Gap);
                if (change >= 0m)
                    return new Result(count, loss, change == 0m ? StopReason.Zero : StopReason.Profit);

                loss -= change;
                count++;
                if (current == earliest)
                    return new Result(count, loss, StopReason.StartOfHistory);
            }
        }
    }
}
