using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
var cases = new (F? declared, long stock, long grams, long slots)[]
{
    (null, 23, 1400, 2), (F.None, 23, 1400, 2), (F.Pallets, 23, 1400, 2),
    (F.Pallets, 9, 1400, 2), (F.Pallets, 23, 199, 2),
    (F.Pallets, 33, 2100, 1)
};
foreach (var x in cases)
{
    var status = CargoFit.Check(F.Pallets, x.declared).Status;
    Console.WriteLine($"{x.declared?.ToString() ?? "null"} tare=200g crate=50g per=10 stock={x.stock} free={x.grams}g slots={x.slots} => {status}");
}
