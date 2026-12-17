using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using I = Game.Gameplay.PalletPayloadMargin.Item;
using S = Game.Gameplay.PalletPayloadMargin.Status;

var batch = new[] { new I("Z", 800), new I("B", 10), new I("A", 20) };
int count = 0;
void Check(F? declared, long limit, long used, I[] items, S state,
    long? total = null, long? margin = null, string first = null)
{
    var result = PalletPayloadMargin.Calculate(declared, limit, used, items);
    if (result != (state, total, margin, first))
        throw new Exception($"Case {count + 1}: {result}");
    Console.WriteLine($"PASS {++count} {declared?.ToString() ?? "null"} {result}");
}

Check(null, 1000, 200, batch, S.Unknown);
Check(F.None, 1000, 200, batch, S.Incompatible);
Check(F.Pallets, 1000, 200, batch, S.Calculated, 1030, -30, "B");
Check(F.Pallets, 1030, 200, batch, S.Calculated, 1030, 0);
Check(F.Pallets, 100, 200, batch, S.Calculated, 1030, -930);
Check(F.Pallets | F.Refrigeration, 1100, 200, batch, S.Calculated, 1030, 70);
Check(F.Pallets, 100, 0, Array.Empty<I>(), S.Calculated, 0, 100);
Check(null, -1, -1, null, S.Unknown);
Check(F.None, -1, -1, null, S.Incompatible);
Check((F)9, 100, 0, batch, S.Unknown);
Check(F.Pallets, -1, 0, batch, S.InvalidInput);
Check(F.Pallets, 100, -1, batch, S.InvalidInput);
Check(F.Pallets, 100, 0, null, S.InvalidInput);
foreach (I bad in new[] { new I("X", null), new I("X", 0), new I("X", -1), new I(" ", 1), new I("Z", 1) })
    Check(F.Pallets, 100, 0, new[] { batch[0], bad }, S.InvalidInput);
Check(F.Pallets, 0, long.MaxValue, batch, S.Overflow);
Check(F.Pallets, 0, 0, new[] { new I("X", long.MaxValue) }, S.Calculated, long.MaxValue, -long.MaxValue, "X");
if (batch[0].Id != "Z" || batch[1].Id != "B" || batch[2].Id != "A") throw new Exception();
