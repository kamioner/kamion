using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE declared product rule receiptSec expirySec minimumDays baseline");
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
    Console.WriteLine($"{declared?.ToString() ?? "null"} {id} A {receipt} {expiry?.ToString() ?? "null"} {minimum} {before}");
}
