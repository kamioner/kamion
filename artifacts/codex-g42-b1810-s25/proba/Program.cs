using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

const F bulk = F.LooseBulk;
const int max = int.MaxValue;
Console.WriteLine("WORKING_VALUE | declared | kg +/- kg | kg +/- kg | CargoFit");
Check(null, -1, 0, 0, 0, V.Unknown);
Check(F.None, 0, -1, 0, 0, V.Incompatible);
Check((F)8, 1, 0, 1, 0, V.Unknown);
Check(bulk, 100, 2, 105, 3, V.Compatible);
Check(bulk, 100, 8, 101, 2, V.Compatible);
Check(bulk, 100, 2, 106, 3, V.Compatible);
Check(bulk | F.Pallets, 1, 3, 2, 4, V.Compatible);
Check(bulk, 0, 0, 0, 0, V.Compatible);
Check(bulk, max, max, max, 1, V.Compatible);
Check(bulk, -1, 0, 1, 0, V.Compatible);
Check(bulk, 1, -1, 1, 0, V.Compatible);
Console.WriteLine("PASS");

static void Check(F? declared, int a, int da, int b, int db, V expected)
{
    var status = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.Write($"{declared?.ToString() ?? "null"} | {a} +/- {da} | {b} +/- {db} | {status}");
    if (status != expected) throw new Exception("CargoFit");
    Console.WriteLine();
}
