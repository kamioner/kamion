using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var plan = new[] { "B", "A", "a", "C", "D" };
var scans = new[] { "A", "X", "X", "A", "X" };
Console.WriteLine($"WORKING_VALUE plan=[{string.Join(",",plan)}] scans=[{string.Join(",",scans)}]");
foreach (var declared in new F?[] { null, F.None, F.Pallets })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    Console.WriteLine($"base {declared?.ToString() ?? "null"}: {status}, count deficit={(status == CargoFit.Verdict.Compatible ? Math.Max(0,plan.Length-scans.Length).ToString() : "-")}");
}
