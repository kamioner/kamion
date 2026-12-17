using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using L = Game.Gameplay.CratePickupCap.Limit;
using V = Game.Gameplay.CargoFit.Verdict;

// WORKING_VALUE
void Check(F? declared, long stock, long grams, long slots, V status, long? count, long? left, L limits, long tare = 200)
{
    var actual = CratePickupCap.Calculate(declared, tare, 50, 10, stock, grams, slots);
    Console.WriteLine($"{declared?.ToString() ?? "null"} tare={tare}g crate=50g per=10 stock={stock} free={grams}g slots={slots} => {actual}");
    if (actual != (status, count, left, limits)) throw new Exception("Mismatch");
}
Check(null, 23, 1400, 2, V.Unknown, null, null, L.None);
Check(F.None, 23, 1400, 2, V.Incompatible, null, null, L.None);
Check(F.Pallets, 23, 1400, 2, V.Compatible, 2, 3, L.Stock | L.Mass | L.Slots);
Check(F.Pallets, 9, 1400, 2, V.Compatible, 0, 9, L.Stock);
Check(F.Pallets, 23, 199, 2, V.Compatible, 0, 23, L.Mass);
Check(F.Pallets, 33, 2100, 1, V.Compatible, 1, 23, L.Slots);
Check(F.Pallets, 33, 1399, 1, V.Compatible, 1, 23, L.Mass | L.Slots);
Check(F.Pallets, 0, 0, 0, V.Compatible, 0, 0, L.Stock | L.Mass | L.Slots);
Check((F)8, 23, 1400, 2, V.Unknown, null, null, L.None, long.MaxValue);
Check(null, 23, 1400, 2, V.Unknown, null, null, L.None, long.MaxValue);
Check(F.None, 23, 1400, 2, V.Incompatible, null, null, L.None, long.MaxValue);

void Reject<T>(long tare, long unit, long size, long stock = 1, long mass = 1, long slots = 1) where T : Exception
{
    try { CratePickupCap.Calculate(F.Pallets, tare, unit, size, stock, mass, slots); }
    catch (T) { Console.WriteLine($"PASS {typeof(T).Name} {(tare, unit, size, stock, mass, slots)}"); return; }
    throw new Exception("Expected rejection");
}
Reject<ArgumentOutOfRangeException>(-1,1,1);
Reject<ArgumentOutOfRangeException>(0,0,1);
Reject<ArgumentOutOfRangeException>(0,1,0);
Reject<ArgumentOutOfRangeException>(0,1,1,-1);
Reject<ArgumentOutOfRangeException>(0,1,1,1,-1);
Reject<ArgumentOutOfRangeException>(0,1,1,1,1,-1);
Reject<OverflowException>(long.MaxValue,1,1);
Reject<OverflowException>(0,long.MaxValue,2);
Console.WriteLine("PASS");
