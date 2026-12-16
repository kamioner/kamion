using Game.Gameplay;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;
using Day = Game.Gameplay.CompanyDaySeries.Day;

Day D(int day, decimal change) => CompanyDaySeries.Project(day, 100m,
    new[] { new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(day), change) },
    TimeSpan.FromDays(day + 1))[0];

void Check(int start, int count, decimal loss, string reason, params Day[] days)
{
    Console.WriteLine($"WORKING_VALUE start={start} [day:delta PLN]" + (days.Length == 0 ? "" : " ") +
        string.Join(" ", days.Select(d => $"{d.SimulationDay}:{d.CalculatedClosingPln - d.OpeningPln}")));
    var before = days.ToArray();
    var result = CompanyLossRun.Calculate(days, start);
    if (!before.SequenceEqual(days) || result.DayCount != count ||
        result.LossPln != loss || result.Reason.ToString() != reason)
        throw new Exception($"Unexpected result or mutation at {start}: {result.DayCount}, {result.LossPln}, {result.Reason}");
    Console.WriteLine($"PASS days={result.DayCount} PLN={result.LossPln} reason={result.Reason} unchanged=true");
}

Check(3, 2, 6m, "Zero", D(0,-8), D(1,0), D(2,-4), D(3,-2));
Check(2, 1, 0.01m, "Profit", D(3,-8), D(2,-0.01m), D(1,2));
Check(3, 1, 2m, "Gap", D(1,-8), D(3,-2));
Check(2, 0, 0m, "MissingDay", D(1,-8), D(3,-2));
Check(0, 0, 0m, "MissingDay");
Check(1, 2, 0.3m, "StartOfHistory", D(1,-0.1m), D(0,-0.2m), D(1,1));
Check(1, 0, 0m, "Zero", D(0,-8), D(1,0));
Check(1, 0, 0m, "Profit", D(0,-8), D(1,1));
