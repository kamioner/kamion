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
}
