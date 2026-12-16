using System;
using System.Linq;
using Game.Gameplay;

foreach (decimal[] changes in new[] {
    new decimal[] {10, -12, 22}, new decimal[] {1, 2},
    new decimal[] {-12.25m, 12.25m, -12.25m}, new decimal[] {0}, Array.Empty<decimal>() })
{
    var events = changes.Select((x, i) => new CashReconciliation.CashEvent(
        Guid.NewGuid(), TimeSpan.FromDays(4 + i), x));
    var days = CompanyDaySeries.Project(4, 10m, events, TimeSpan.FromDays(4 + changes.Length));
    Console.WriteLine($"WORKING_VALUE day=4 opening=10 PLN changes=[{string.Join(",", changes)}] closes=[{string.Join(",", days.Select(d => d.CalculatedClosingPln))}]");
}
