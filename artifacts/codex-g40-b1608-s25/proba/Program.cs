using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE mm floor 2000x2000, zones [0,1000) 100kg [1000,2000) 250kg; x,y,w,l,kg = 0,750,800,1000,400");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");
