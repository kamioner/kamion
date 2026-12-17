using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE floor 1000x800 mm; (x,y,w,l,kg) (0,0,200,100,1) (200,100,400,300,3); mirror x=800,400");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"CargoFit {f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}; no coordinates");
