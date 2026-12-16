using System;
using System.Linq;
using Game.Gameplay;
using Day = Game.Gameplay.CompanyDaySeries.Day;

Console.WriteLine("WORKING_VALUE | PLN | (first, last, total)");
Check(2, 0,1,2);
Check(2, 0,2);
Check(2);
Check(2, 3,4,6,7);
Check(1, 0,1,2);
Check(3, 0,1);
Check(2, 0,1,3,4);

void Check(int length, params int[] indices)
{
    decimal[] changes = {-5m,-2m,-1m,1.01m,2.02m,100m,3m,0.03m};
    var events = changes.Select((x,i) => new CashReconciliation.CashEvent(
        Guid.NewGuid(), TimeSpan.FromDays(i), x));
    var series = CompanyDaySeries.Project(0, 100m, events, TimeSpan.FromDays(changes.Length));
    Day[] days = indices.Select(i => series[i]).ToArray();
    var snapshot = days.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).ToArray();
    (int, int, decimal)? expected = null;
    for (int i = 0; i + length <= days.Length; i++)
    {
        var window = days.Skip(i).Take(length).ToArray();
        if (window.Where((d,j) => d.SimulationDay != days[i].SimulationDay + j).Any()) continue;
        decimal total = window.Sum(d => d.CalculatedClosingPln - d.OpeningPln);
        if (!expected.HasValue || total > expected.Value.Item3)
            expected = (days[i].SimulationDay, window.Last().SimulationDay, total);
    }
    Console.Write($"k={length} [{string.Join(", ", indices.Select(i => $"{i}={changes[i]}"))}] model={expected?.ToString() ?? "none"}");
    var actual = RollingEarningsPeak.Find(days, length);
    if (actual != expected || !snapshot.SequenceEqual(days.Select(d =>
        (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single()))))
        throw new Exception("Mismatch or mutation");
    Console.WriteLine($" actual={actual?.ToString() ?? "none"} unchanged=OK");
}

foreach (int invalid in new[] {0, -1})
{
    try { RollingEarningsPeak.Find(Array.Empty<Day>(), invalid); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine($"k={invalid} rejected=OK"); continue; }
    throw new Exception("Invalid length accepted");
}
