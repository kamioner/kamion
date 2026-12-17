using System;
using Game.Gameplay;

var batches = new[] { ("a","X",4), ("A","X",6), ("A","Y",3), ("A","X",4) };
const int available = 2;
Console.WriteLine("WORKING_VALUE Pallets, limit 2, X=10 Y=5");
if (CargoFit.Check(CargoFit.Feature.Pallets, CargoFit.Feature.Pallets).Status != CargoFit.Verdict.Compatible)
    throw new Exception();
int slots = 0, free = 0;
foreach (var (owner,type,count) in batches)
{
    Console.WriteLine($"{owner}/{type} {count}");
    int capacity = type == "X" ? 10 : 5;
    int needed = (int)Math.Ceiling((decimal)count / capacity);
    slots += needed;
    free += needed * capacity - count;
}
Console.WriteLine($"Osobno: miejsca {slots}, wolne sztuki {free}, brak {Math.Max(0, slots-available)}");
