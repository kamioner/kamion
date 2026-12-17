using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE kg: tara 10000, ladunek 6000, odcinki ID/limit/zmiana");
var route = new[] { ("A",16000,0), ("B",12000,-4000), ("b",14000,3000), ("C",16000,2000) };
foreach (var leg in route) Console.WriteLine(leg);
foreach (F? f in new F?[] { null, F.None, F.LooseBulk })
    Console.WriteLine($"{f?.ToString() ?? "null"}: {CargoFit.Check(F.LooseBulk, f).Status}");
