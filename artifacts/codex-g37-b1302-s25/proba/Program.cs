using System;
using System.Linq;
using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}

const decimal target = 10m;
var changes = new[] { 10m, -3m, 10.01m, 9.99m, 10m };
var events = changes.Select((amount, i) => new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(i), amount));
var days = CompanyDaySeries.Project(0, 100m, events, TimeSpan.FromDays(changes.Length)).ToArray();
var empty = CompanyDaySeries.Project(0, 100m, Array.Empty<CashEvent>(), TimeSpan.Zero);
Console.WriteLine($"WORKING_VALUE cel {target} PLN");
foreach (var day in days)
    Console.WriteLine($"D{day.SimulationDay} {day.OpeningPln} -> {day.CalculatedClosingPln}");
Check(days.Select(d => d.CalculatedClosingPln - d.OpeningPln).SequenceEqual(changes), "zmiany");
Check(empty.Count == 0, "pusty zakres bazowy");

var results = DayProfitTarget.Evaluate(days, target);
foreach (var r in results)
    Console.WriteLine($"D{r.SimulationDay} wynik {r.ProfitPln} cel {r.Met} brak {r.ShortfallPln}");
Check(results.Select(r => r.ProfitPln).SequenceEqual(changes), "wyniki PLN");
Check(results.Where(r => r.Met).Select(r => r.SimulationDay).SequenceEqual(new[] { 0, 2, 4 }), "dni z celem");
Check(results.Select(r => r.ShortfallPln).SequenceEqual(new[] { 0m, 13m, 0m, 0.01m, 0m }), "braki PLN");
Check(DayProfitTarget.Evaluate(empty, target).Count == 0, "pusty zakres");
var input = new[] { days[4], days[0], days[1] };
var snapshot = input.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).ToArray();
var tied = DayProfitTarget.Evaluate(input, target);
Check(tied.Select(r => r.SimulationDay).SequenceEqual(new[] { 4, 0, 1 }), "kolejność remisów");
Check(input.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).SequenceEqual(snapshot), "brak mutacji");
