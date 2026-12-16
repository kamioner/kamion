using static Game.Gameplay.PalletFreeRectangle;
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
        var plan = new[] { new Rect(0,0,3000,500), new Rect(0,500,500,1500), new Rect(1500,500,500,1500) };
        var result = Find(declared, 3000, 2000, blocked ? plan : plan[..2], 1200, 1000);
        var expected = declared == null ? Status.Unknown : declared == F.None ? Status.Incompatible :
            blocked ? Status.NoSpace : Status.Found;
        Rect? position = expected == Status.Found ? new Rect(500,500,1200,1000) : null;
        if (result.Status != expected || !Nullable.Equals(position, result.Placement))
            throw new Exception($"Unexpected {result.Status} or placement");
        Console.WriteLine($"  -> {result.Status} ({result.Placement?.X},{result.Placement?.Y})");
    }
}

