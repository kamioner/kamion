using System;
using O = Game.Gameplay.BulkScaleTolerance.Outcome;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

const F bulk = F.LooseBulk;
const int max = int.MaxValue;
Console.WriteLine("WORKING_VALUE | declared | kg +/- kg | kg +/- kg | CargoFit | (Outcome, MinKg, MaxKg, GapKg)");
Check(null, -1, 0, 0, 0, V.Unknown, O.Unknown);
Check(F.None, 0, -1, 0, 0, V.Incompatible, O.Incompatible);
Check((F)8, 1, 0, 1, 0, V.Unknown, O.Unknown);
Check(bulk, 100, 2, 105, 3, V.Compatible, O.Overlap, 102, 102);
Check(bulk, 100, 8, 101, 2, V.Compatible, O.Overlap, 99, 103);
Check(bulk, 100, 2, 106, 3, V.Compatible, O.Reweigh, gap: 1);
Check(bulk | F.Pallets, 1, 3, 2, 4, V.Compatible, O.Overlap, 0, 4);
Check(bulk, 0, 0, 0, 0, V.Compatible, O.Overlap, 0, 0);
Check(bulk, max, max, max, 1, V.Compatible, O.Overlap, 2147483646, 2147483648);
Check(bulk, -1, 0, 1, 0, V.Compatible, O.InvalidInput);
Check(bulk, 1, -1, 1, 0, V.Compatible, O.InvalidInput);
Console.WriteLine("PASS");

static void Check(F? declared, int a, int da, int b, int db, V expected,
    O outcome, long? min = null, long? max = null, long? gap = null)
{
    var status = CargoFit.Check(F.LooseBulk, declared).Status;
    Console.Write($"{declared?.ToString() ?? "null"} | {a} +/- {da} | {b} +/- {db} | {status}");
    if (status != expected) throw new Exception("CargoFit");
    var result = BulkScaleTolerance.Compare(declared, a, da, b, db);
    Console.WriteLine($" | {result}");
    if (result != (outcome, min, max, gap) ||
        result != BulkScaleTolerance.Compare(declared, b, db, a, da))
        throw new Exception("BulkScaleTolerance");
}
