using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.CashReconciliation;

Console.WriteLine("WORKING_VALUE: start day 4, opening 10 PLN, day 5 -12.25, day 7 +5, cutoff 8 or 4");
var journal = new[] {
    new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(5), -12.25m),
    new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(7), 5m)
};
var days = CompanyDaySeries.Project(4, 10m, journal, TimeSpan.FromDays(8));
var empty = CompanyDaySeries.Project(4, 10m, journal, TimeSpan.FromDays(4));
Console.WriteLine("Base: " + string.Join(" | ", days.Select(d => $"{d.SimulationDay}={d.CalculatedClosingPln} PLN")));
Console.WriteLine($"Empty: {empty.Count} days");
if (!days.Select(d => d.CalculatedClosingPln).SequenceEqual(new[]{10m,-2.25m,-2.25m,2.75m})
    || days[2].EventIds.Count != 0 || empty.Count != 0) throw new Exception("Projection");
foreach (var input in new[] { days.AsEnumerable(), days.Reverse() })
{
    var result = DayBalanceExtremes.FindMinimum(input);
    if (result.MinimumClosingPln != -2.25m || !result.SimulationDays.SequenceEqual(new[]{5,6}))
        throw new Exception("Minimum");
    Console.WriteLine($"PASS {result.MinimumClosingPln} PLN days [{string.Join(",", result.SimulationDays)}]");
}
var none = DayBalanceExtremes.FindMinimum(empty);
if (none.MinimumClosingPln != null || none.SimulationDays.Count != 0) throw new Exception("Empty");
Console.WriteLine("PASS empty: null []");
