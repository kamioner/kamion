using System;
using System.Linq;
using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

Console.WriteLine("WORKING_VALUE PLN");
Check(1, 60m, new[] { 0m, -30m, 0m }, 50m, 20m, 2);
Check(1, 0m, new[] { 50m }, 50m, 0m, null);
Check(1, 0m, Array.Empty<decimal>(), 50m, 0m, null);
Check(7, 0m, new[] { -0.01m, 0m }, 50.02m, 50.03m, 8, true);
Check(0, 40m, new[] { 0m }, 50m, 10m, 0);

static void Check(int start, decimal opening, decimal[] changes, decimal reserve,
    decimal expected, int? day, bool reverse = false)
{
    var events = changes.Select((amount, i) => new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(start+i), amount));
    var days = CompanyDaySeries.Project(start, opening, events, TimeSpan.FromDays(start+changes.Length)).ToArray();
    if (reverse) Array.Reverse(days);
    var closes = string.Join(", ", days.Select(d => $"{d.SimulationDay}={d.CalculatedClosingPln}"));
    Console.WriteLine($"start={start} otwarcie={opening} zmiany=[{string.Join(", ", changes)}] rezerwa={reserve} zamknięcia [dzień=PLN] [{closes}]");
}
