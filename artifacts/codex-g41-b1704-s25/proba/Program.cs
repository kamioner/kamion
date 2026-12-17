using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE band=[20,40] tenths C, required=10s, check=10s");
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
foreach (var input in new[] { "0:20 5:40 ttl=5", "0:20 5:41 6:40 ttl=6", "0:20 ttl=10" })
    Console.WriteLine($"{f?.ToString() ?? "null"} {input} => {CargoFit.Check(F.Refrigeration, f).Status}");
