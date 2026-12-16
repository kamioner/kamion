using System;
using System.Linq;
using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

Console.WriteLine("WORKING_VALUE | SimulationDay:EventIds.Count");
Check(new[] {1,2,4,5}, 6, false, (4,5,2));
Check(new[] {1,2,4,5}, 6, true, (4,5,2));
Check(Array.Empty<int>(), 4, false, null);
Check(Array.Empty<int>(), 1, false, null);
Check(new[] {1,1,2,3,5}, 6, false, (1,3,3));
Check(new[] {2,2,3}, 3, false, (2,2,1));

static void Check(int[] active, int midnight, bool omitThird, (int,int,int)? expected)
{
    var events = active.Select(d => new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(d), 0m));
    var days = CompanyDaySeries.Project(1, 0m, events, TimeSpan.FromDays(midnight))
        .Where(d => !omitThird || d.SimulationDay != 3).ToArray();
    Console.Write($"events=[{string.Join(",", active)}] midnight={midnight} omit3={omitThird} days=[{string.Join(" ", days.Select(d => $"{d.SimulationDay}:{d.EventIds.Count}"))}]");
    var result = OperatingStreak.FindLongest(days);
    (int,int,int)? actual = result is OperatingStreak s ? (s.StartDay, s.EndDay, s.Length) : null;
    Console.WriteLine($" => {actual?.ToString() ?? "brak"}");
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}");
}
