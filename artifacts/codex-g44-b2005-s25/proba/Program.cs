using System;
using V = Game.Gameplay.ReceiptExpiryMargin.Verdict;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var expected = new (V, long?)[]
{
    (V.Unknown, null), (V.Incompatible, null), (V.Expired, 0),
    (V.MeetsMinimum, 2), (V.TooShort, 1), (V.MissingData, null), (V.MissingData, null)
};
int index = 0;
Console.WriteLine("WORKING_VALUE declared product rule receiptSec expirySec minimumDays baseline actual days");
foreach (var (declared, id, receipt, expiry, minimum) in new (F?, string, long?, long?, long?)[]
{
    (null, "A", 123, 172923, 2),
    (F.None, "A", 123, 172923, 2),
    (F.Pallets, "A", 123, 123, 2),
    (F.Pallets, "A", 123, 172923, 2),
    (F.Pallets, "A", 123, 172922, 2),
    (F.Pallets, "A", 123, null, 2),
    (F.Pallets, "a", 123, 172923, 2)
})
{
    var before = CargoFit.Check(F.Pallets, declared).Status;
    var result = ReceiptExpiryMargin.Check(declared, id, "A", receipt, expiry, minimum);
    if (result != expected[index++]) throw new Exception($"Row {index}: {result}");
    Console.WriteLine($"{declared?.ToString() ?? "null"} {id} A {receipt} {expiry?.ToString() ?? "null"} {minimum} {before} {result.Status} {result.FullDays?.ToString() ?? "-"}");
}
if (index != expected.Length) throw new Exception("Incomplete table");
void Verify(long? receipt, long? expiry, long? minimum, V status, long? days,
    F declared = F.Pallets, string product = "A")
{
    var actual = ReceiptExpiryMargin.Check(declared, product, "A", receipt, expiry, minimum);
    if (actual != (status, days)) throw new Exception($"{actual} expected {status} {days}");
    index++;
}
Verify(124, 123, 0, V.Expired, 0);
Verify(123, 124, 0, V.MeetsMinimum, 0);
Verify(123, 124, 1, V.TooShort, 0);
Verify(null, 123, 1, V.MissingData, null);
Verify(123, 124, null, V.MissingData, null);
Verify(123, 124, 0, V.MissingData, null, product: " ");
Verify(-1, long.MaxValue, 1, V.InvalidData, null);
Verify(0, -1, 0, V.InvalidData, null);
Verify(0, 1, -1, V.InvalidData, null);
Verify(0, long.MaxValue, long.MaxValue, V.TooShort, 106751991167300L);
Verify(0, 86400, 1, V.MeetsMinimum, 1, F.Pallets | F.Refrigeration);
Verify(-1, null, null, V.Unknown, null, (F)9);
Verify(-1, null, null, V.Incompatible, null, F.None);
Console.WriteLine($"PASS {index} WORKING_VALUE");
