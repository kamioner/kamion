using System;
using System.Linq;
using Game.Gameplay;

System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
int index = 0;
foreach (decimal[] changes in new[] {
    new decimal[] {10, -12, 22}, new decimal[] {1, 2},
    new decimal[] {-12.25m, 12.25m, -12.25m}, new decimal[] {0}, Array.Empty<decimal>() })
{
    var events = changes.Select((x, i) => new CashReconciliation.CashEvent(
        Guid.NewGuid(), TimeSpan.FromDays(4 + i), x));
    var days = CompanyDaySeries.Project(4, 10m, events, TimeSpan.FromDays(4 + changes.Length));
    Console.WriteLine($"WORKING_VALUE day=4 opening=10 PLN changes=[{string.Join(",", changes)}] closes=[{string.Join(",", days.Select(d => d.CalculatedClosingPln))}]");

    var result = BalanceDrawdown.Calculate(days);
    (decimal, int?, bool, int?) expected = index++ switch
    {
        0 => (12m, 4, false, 5),
        2 => (12.25m, 4, true, 4),
        _ => (0m, null, false, null)
    };
    var actual = (result.AmountPln, result.PeakDay, result.PeakIsOpening, result.TroughDay);
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}");
    Console.WriteLine($"PASS PLN, peak, opening, trough = {actual}");
}
