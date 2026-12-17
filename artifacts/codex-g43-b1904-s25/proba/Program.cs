using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.CrateNestHeight.Status;

Console.WriteLine("WORKING_VALUE declared base first step height cap | CargoFit | state count clearanceMm");
int passed = 0;
foreach (var (d,b,f,s,h,c,state,count,free) in new (F?,int,int,int,int,int,S,int,int?)[]
{
    (null, 100, 200, 50, 400, 9, S.Unknown, 0, null),
    (F.None, 100, 200, 50, 400, 9, S.Incompatible, 0, null),
    (F.Pallets, 100, 200, 50, 400, 9, S.Fits, 3, 0),
    (F.Pallets, 100, 200, 50, 400, 2, S.Fits, 2, 50),
    (F.Pallets, 100, 200, 50, 100, 9, S.Fits, 0, 0),
    (F.Pallets, 100, 200, 50, 99, 9, S.NoRoomForBase, 0, null),
    (F.Pallets, 100, 200, 50, 299, 9, S.Fits, 0, 199),
    (F.Pallets, 100, 200, 50, 300, 9, S.Fits, 1, 0),
    (F.Pallets, 100, 200, 50, 400, 0, S.Fits, 0, 300),
    (F.Pallets | F.Refrigeration, 100, 200, 50, 399, 9, S.Fits, 2, 49),
    ((F)9, 0, 1, 1, 10, 1, S.Unknown, 0, null),
    (F.None, 0, 0, 0, 0, 0, S.Incompatible, 0, null),
    (F.Pallets, -1, 1, 1, 1, 1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 0, 1, 1, 1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 1, 0, 1, 1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 1, -1, 1, 1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 1, 1, -1, 1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 1, 1, 1, -1, S.InvalidInput, 0, null),
    (F.Pallets, 0, 1, 1, int.MaxValue, int.MaxValue, S.Fits, int.MaxValue, 0),
    (F.Pallets, int.MaxValue, int.MaxValue, 1, int.MaxValue, 1, S.Fits, 0, 0),
    (F.Pallets, 0, 1, int.MaxValue, int.MaxValue, int.MaxValue, S.Fits, 1, int.MaxValue - 1),
})
{
    var status = CargoFit.Check(F.Pallets,d).Status;
    var result = CrateNestHeight.Calculate(d,b,f,s,h,c);
    Console.WriteLine($"{d?.ToString() ?? "null"} {b} {f} {s} {h} {c} | {status} | {result.State} {result.Count} {result.ClearanceMm?.ToString() ?? "-"}");
    if (result != (state,count,free))
        throw new Exception($"Expected {state} {count} {free}");
    passed++;
}
Console.WriteLine($"PASS {passed}");
