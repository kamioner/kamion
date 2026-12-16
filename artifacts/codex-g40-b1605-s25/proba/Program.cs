using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE mm: floor 3000x2000, item 1200x1000");
foreach (bool blocked in new[] { true, false })
{
    Console.WriteLine("Occupied (x,y,w,h): (0,0,3000,500) (0,500,500,1500)" +
        (blocked ? " (1500,500,500,1500)" : ""));
    long free = 3000L * 2000 - 3000 * 500 - 500 * 1500 * (blocked ? 2 : 1);
    foreach (F? declared in new F?[] { null, F.None, F.Pallets })
    {
        var gate = CargoFit.Check(F.Pallets, declared).Status;
        Console.WriteLine($"{declared?.ToString() ?? "null"}: {gate}, free={free}, areaEnough={free >= 1200 * 1000}");
    }
}
