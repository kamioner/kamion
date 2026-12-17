using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE ml: capacity=1000 start=600 reserve=200 (use,fill)");
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
    foreach (string route in new[] {"(400,0)", "(400,0)(1,801)", "(400,801)"})
        Console.WriteLine($"{f?.ToString() ?? "null"} {route} {CargoFit.Check(F.Refrigeration, f).Status}");
