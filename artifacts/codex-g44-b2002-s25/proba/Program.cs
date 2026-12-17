using System;
using System.Linq;
using Game.Gameplay;

var spec = new[] { ("P","A",3), ("P","A",5), ("P","B",2) };
var receipt = new[] { ("P","B",4), ("P","A",2), ("P","B",4) };
Console.WriteLine($"WORKING_VALUE spec {string.Join(", ",spec)} receipt {string.Join(", ",receipt)}");
var fit = CargoFit.Check(CargoFit.Feature.Pallets, CargoFit.Feature.Pallets);
int before = spec.Sum(x => x.Item3), after = receipt.Sum(x => x.Item3);
Check(fit.Status == CargoFit.Verdict.Compatible && before == 10 && after == 10);
Console.WriteLine($"Baseline {fit.Status} {before}/{after} delta {after-before}");

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
