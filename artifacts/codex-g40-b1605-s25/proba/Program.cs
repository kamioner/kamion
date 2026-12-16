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

const int max = int.MaxValue;
var unit = new Rect(0,0,1,1);
if (Find(null,0,0,null,0,0).Status != Status.Unknown ||
    Find((F)9,0,0,null,0,0).Status != Status.Unknown ||
    Find(F.None,0,0,null,0,0).Status != Status.Incompatible ||
    Find(F.Pallets,1,1,null,1,1).Status != Status.InvalidInput ||
    Find(F.Pallets,1,1,new[] { unit, unit },1,1).Status != Status.InvalidInput ||
    Find(F.Pallets,1,1,Array.Empty<Rect>(),0,1).Status != Status.InvalidInput ||
    !Nullable.Equals<Rect>(Find(F.Pallets,max,max,new[] { unit },max-1,max).Placement,new Rect(1,0,max-1,max)))
    throw new Exception("Boundary or declaration");
foreach (var bad in new[] { default(Rect), new Rect(-1,0,1,1), new Rect(max,0,1,1), new Rect(0,max,1,1) })
    if (Find(F.Pallets,max,max,new[] { bad },1,1).Status != Status.InvalidInput)
        throw new Exception("Invalid plan accepted");
Console.WriteLine("PASS declarations, invalid plans, int boundaries");

int count = 0;
for (int mask = 0; mask < 512; mask++)
{
    var cells = new System.Collections.Generic.List<Rect>();
    for (int i = 8; i >= 0; i--)
        if ((mask & (1 << i)) != 0) cells.Add(new Rect(i%3,i/3,1,1));
    var copy = cells.ToArray();
    for (int w = 1; w <= 4; w++)
    for (int h = 1; h <= 4; h++)
    {
        Rect? expected = null;
        for (int y = 0; y+h <= 3 && expected == null; y++)
        for (int x = 0; x+w <= 3 && expected == null; x++)
        {
            int bits = 0;
            for (int row = y; row < y+h; row++)
                bits |= ((1 << w)-1) << (3*row+x);
            if ((bits & mask) == 0) expected = new Rect(x,y,w,h);
        }
        var actual = Find(F.Pallets,3,3,cells,w,h);
        if (!Nullable.Equals(expected,actual.Placement) ||
            actual.Status != (expected.HasValue ? Status.Found : Status.NoSpace) ||
            !System.Linq.Enumerable.SequenceEqual(copy,cells))
            throw new Exception($"mask={mask}, w={w}, h={h}");
        count++;
    }
}
Console.WriteLine($"PASS exhaustive 3x3 WORKING_VALUE: {count} comparisons incl. input integrity");
