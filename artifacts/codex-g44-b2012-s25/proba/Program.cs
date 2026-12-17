using R = Game.Gameplay.ReceiptReturnLoad;
using D = Game.Gameplay.ReceiptReturnLoad.Decision;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

var cases = new[] {
    (kg: 950, slots: 4, marginKg: -50, marginSlots: 2),
    (kg: 900, slots: 6, marginKg: 0, marginSlots: 0),
    (kg: 800, slots: 7, marginKg: 100, marginSlots: -1)
};
foreach (var c in cases)
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
{
    var status = CargoFit.Check(F.Pallets, declared).Status;
    if (status != (declared == null ? V.Unknown : declared == F.None ? V.Incompatible : V.Compatible))
        throw new Exception("CargoFit");
    Console.WriteLine($"WORKING_VALUE kg/miejsca {c.kg}/{c.slots}, limit 1000/8, odmowa A 60/1 + a 40/1, {declared?.ToString() ?? "null"} => {status}");

    var group = new[] { new R.Pallet("A", 60, 1), new R.Pallet("a", 40, 1) };
    var result = R.Check(declared, c.kg, c.slots, 1000, 8, group);
    var expected = declared == null ? D.Unknown : declared == F.None ? D.Incompatible :
        c.marginKg < 0 || c.marginSlots < 0 ? D.ExceedsLimits : D.Fits;
    if (result.Status != expected ||
        result.RemainingKg != (declared == F.Pallets ? (long?)c.marginKg : null) ||
        result.RemainingSlots != (declared == F.Pallets ? (int?)c.marginSlots : null) ||
        group[0].Id != "A" || group[1].Id != "a")
        throw new Exception("Bilans");
    Array.Reverse(group);
    if (result != R.Check(declared, c.kg, c.slots, 1000, 8, group))
        throw new Exception("Kolejność");
    Console.WriteLine($"  => {result.Status}, kg={result.RemainingKg?.ToString() ?? "-"}, miejsca={result.RemainingSlots?.ToString() ?? "-"}");
}
var p = new R.Pallet("P", 1, 2);
void Verify(D status, long kg, int slots, params R.Pallet[] group)
{
    if (R.Check(F.Pallets, kg, slots, 10, 5, group) != (status, (long?)null, (int?)null))
        throw new Exception(status.ToString());
}
Verify(D.InvalidInput, -1, 0, p);
Verify(D.InvalidInput, 0, 0, null);
Verify(D.InvalidInput, 0, 0, p, p);
Verify(D.InvalidInput, long.MaxValue, 0, p, new R.Pallet(" ", 1, 1));
Verify(D.InvalidInput, 0, 0, new R.Pallet("X", 0, 1));
Verify(D.InvalidInput, 0, 0, new R.Pallet("X", 1, -1));
Verify(D.Overflow, long.MaxValue, 0, p);
Verify(D.Overflow, 0, int.MaxValue, p);
if (R.Check(F.Pallets, 0, 0, 10, 5, new[] { p }) != (D.Fits, 9L, 3) ||
    R.Check(F.Pallets, 11, 6, 10, 5, Array.Empty<R.Pallet>()) != (D.ExceedsLimits, -1L, -1) ||
    R.Check((F)8, -1, -1, -1, -1, null).Status != D.Unknown ||
    R.Check(F.None, -1, -1, -1, -1, null).Status != D.Incompatible)
    throw new Exception("Granice");
Console.WriteLine("PASS");
