using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var input = new[] { ("C", 0,0,10,10), ("A", 2,3,4,5), ("B", 5,6,5,4),
                    ("D", 10,10,2,2), ("E", 10,0,2,10) };
Console.WriteLine("WORKING_VALUE (ID,x,y,width,depth) mm: " + string.Join(" ", input));
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");
