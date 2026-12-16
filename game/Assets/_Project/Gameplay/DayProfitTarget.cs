using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Daily profit against a caller-supplied target, in journal projection order.</summary>
    public static class DayProfitTarget
    {
        public readonly struct Result
        {
            public int SimulationDay { get; }
            public decimal ProfitPln { get; }
            public decimal ShortfallPln { get; }
            public bool Met => ShortfallPln == 0m;

            internal Result(CompanyDaySeries.Day day, decimal targetPln)
            {
                SimulationDay = day.SimulationDay;
                ProfitPln = day.CalculatedClosingPln - day.OpeningPln;
                ShortfallPln = ProfitPln >= targetPln ? 0m : targetPln - ProfitPln;
            }
        }

        public static IReadOnlyList<Result> Evaluate(IEnumerable<CompanyDaySeries.Day> days, decimal targetPln)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            var results = new List<Result>();
            foreach (var day in days)
                results.Add(new Result(day, targetPln));
            return results.AsReadOnly();
        }
    }
}
