using System;
using System.Collections.Generic;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE: plan 10 km, 20 l/100 km, 5 PLN/l");
var trips = new Dictionary<Guid, ApproachVariance>();
void Add(Guid id, double? km, decimal? expected)
{
    var variance = ApproachVariance.Calculate(10, km, 20, 5m);
    trips.Add(id, variance);
    Console.WriteLine($"{id}: {km?.ToString() ?? "brak"} km, delta {variance.DifferencePln?.ToString() ?? "brak"} PLN");
    if (variance.DifferencePln != expected) throw new Exception(id.ToString());
}
var a = new Guid(1, 0, 0, new byte[8]);
var b = new Guid(2, 0, 0, new byte[8]);
var c = new Guid(3, 0, 0, new byte[8]);
Add(a, 14, 4m);
Add(b, 6, -4m);
Add(c, null, null);

void Check(string name, decimal over, decimal saved, decimal? balance, params Guid[] missing)
{
    var result = new ApproachCostTotals(trips);
    Console.WriteLine($"{name}: +{result.OverrunsPln} PLN, oszcz. {result.SavingsPln} PLN, saldo {result.BalancePln?.ToString() ?? "brak"}, brak ID [{string.Join(", ", result.MissingDeliveryIds)}]");
    if (result.OverrunsPln != over || result.SavingsPln != saved || result.BalancePln != balance
        || result.MissingDeliveryIds.Count != missing.Length
        || !new HashSet<Guid>(missing).SetEquals(result.MissingDeliveryIds))
        throw new Exception(name);
}
Check("ABC", 4, 4, 0, c);
trips.Remove(a);
Check("BC", 0, 4, -4, c);
trips.Remove(b);
Check("C", 0, 0, null, c);
trips.Clear();
Check("Pusta mapa", 0, 0, null);
Add(a, 10, 0);
Check("Remis", 0, 0, 0);
Add(b, 14, 4);
Check("Przekroczenie", 4, 0, 4);
Add(c, 12, 2);
Check("Dwa przekroczenia", 6, 0, 6);
Console.WriteLine("PASS");
