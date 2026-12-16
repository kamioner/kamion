using System;
using System.Collections.Generic;
using System.Globalization;
using Total = Game.Gameplay.ClientDrivingEarnings.Total;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE");
Check("remis", new() { ["b"] = new(-5m, 3600), ["a"] = new(100m, 0),
    ["Z"] = new(-10m, 7200), ["c"] = new(-6m, 3600) }, -5m, "Z,b", "a");
Check("braki", new() { ["a"] = new(10m, 0), ["Z"] = new(-1m, 0) }, null, "", "Z,a");
Check("precyzja", new() { ["a"] = new(1.001m, 3600), ["b"] = new(1.002m, 3600) }, 1.002m, "b", "");
Check("pusta", new(), null, "", "");

static void Check(string name, Dictionary<string, Total> clients, decimal? best, string leaders, string missing)
{
    Console.WriteLine(name);
    foreach (var (id, row) in clients)
        Console.WriteLine($"{id} PLN={row.NetPln} s={row.DrivingSeconds} PLN/h={row.PlnPerHour?.ToString() ?? "null"}");
    var result = new Game.Gameplay.ClientRateLeaders(clients);
    string ids = string.Join(",", result.LeaderIds);
    string absent = string.Join(",", result.WithoutDrivingTimeIds);
    Console.WriteLine($"max={result.HighestPlnPerHour?.ToString() ?? "null"} leaders=[{ids}] missing=[{absent}]");
    if (result.HighestPlnPerHour != best || ids != leaders || absent != missing)
        throw new Exception(name);
    Console.WriteLine("PASS");
}
