using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using C = Game.Gameplay.BulkPayloadLimit.Constraint;

Console.WriteLine("WORKING_VALUE | declared L g/L grossKg tareKg | CargoFit | BulkPayloadLimit kg reason");
void Check(F? declared, int liters, int density, int gross, int tare,
            V verdict, int? kg, C reason)
{
    var fit = CargoFit.Check(F.LooseBulk, declared);
    var result = BulkPayloadLimit.Calculate(declared, liters, density, gross, tare);
    Console.Write($"{declared?.ToString() ?? "null"} {liters} {density} {gross} {tare} | {fit.Status}");
    Console.WriteLine($" | {result.Fit} {result.PayloadKg?.ToString() ?? "-"} {result.Reason}");
    if (fit.Status != verdict || result != (verdict, kg, reason))
        throw new Exception($"Expected {verdict} {kg} {reason}");
}
Check(null, 3, 666, 10, 8, V.Unknown, null, C.None);
Check(F.None, 3, 666, 10, 8, V.Incompatible, null, C.None);
Check(F.LooseBulk, 3, 666, 10, 8, V.Compatible, 1, C.Volume);
Check(F.LooseBulk, 3, 666, 10, 9, V.Compatible, 1, C.Both);
Check(F.LooseBulk, 3, 666, 10, 11, V.Compatible, 0, C.TareOverLimit);
Check(F.LooseBulk, 4, 750, 10, 8, V.Compatible, 2, C.GrossMass);
Check(F.LooseBulk, 4, 750, 10, 10, V.Compatible, 0, C.GrossMass);
Check(F.LooseBulk, 1, 999, 10, 8, V.Compatible, 0, C.Volume);
Check(F.LooseBulk, int.MaxValue, int.MaxValue, int.MaxValue, 0, V.Compatible, int.MaxValue, C.GrossMass);
Check(F.LooseBulk, -1, 1, 1, 0, V.Compatible, null, C.InvalidInput);
Check(F.LooseBulk, 1, 0, 1, 0, V.Compatible, null, C.InvalidInput);
Check(F.LooseBulk, 1, 1, -1, 0, V.Compatible, null, C.InvalidInput);
Check(F.LooseBulk, 1, 1, 1, -1, V.Compatible, null, C.InvalidInput);
Check((F)8, -1, 0, 0, 0, V.Unknown, null, C.None);
Check(F.LooseBulk | F.Pallets, 4, 750, 10, 7, V.Compatible, 3, C.Both);
Console.WriteLine("PASS");
