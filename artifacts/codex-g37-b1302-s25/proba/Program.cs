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
