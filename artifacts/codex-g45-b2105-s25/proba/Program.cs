using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");
