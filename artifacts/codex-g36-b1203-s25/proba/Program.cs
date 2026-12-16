using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;

var days = CompanyDaySeries.Project(1, 0m, Array.Empty<CashReconciliation.CashEvent>(), TimeSpan.FromDays(5));
var observed = new Dictionary<int, decimal> { [3] = 0m };
Console.WriteLine("WORKING_VALUE: firstDay=1, opening=0 PLN, events=[], midnight=5, external[3]=0 PLN");
Console.WriteLine("Day.ObservedClosingPln: " + string.Join(", ", days.Select(d => $"{d.SimulationDay}={d.ObservedClosingPln?.ToString() ?? "null"}")));

static void Check(string name, IReadOnlyList<(int, int)> actual, params (int, int)[] expected)
{
    if (!actual.SequenceEqual(expected)) throw new Exception(name);
    Console.WriteLine($"PASS {name}: [{string.Join(", ", actual)}]");
}

Check("external[3]=0", ClosingCoverage.MissingRanges(days, observed), (1, 2), (4, 4));
Check("source alone", ClosingCoverage.MissingRanges(days), (1, 4));
Check("subset 2,4", ClosingCoverage.MissingRanges(new[] { days[1], days[3] }), (2, 2), (4, 4));
Check("empty", ClosingCoverage.MissingRanges(Array.Empty<CompanyDaySeries.Day>()));
Check("all observed", ClosingCoverage.MissingRanges(days,
    new Dictionary<int, decimal> { [1] = -1m, [2] = 0m, [3] = 1m, [4] = 2m }));
try
{
    ClosingCoverage.MissingRanges(new[] { days[1], days[0] });
    throw new Exception("Reversed input accepted");
}
catch (ArgumentException) { Console.WriteLine("PASS reversed input rejected"); }
