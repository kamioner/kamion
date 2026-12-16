using System;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CargoFit.Feature;

var fleet = new (string Id, Feature? Features, bool Available)[] {
    ("awaria", Pallets, true), ("zajeta", Pallets, false),
    ("chlodnia", Pallets | Refrigeration, true), ("zwykla", Pallets, true),
    ("brak", null, true), ("bit", (Feature)8, true), ("pusta", None, true)
};
Console.WriteLine("WORKING_VALUE | required=Pallets | failed=awaria");
foreach (var entry in fleet)
    Console.WriteLine($"{entry.Id} {entry.Features?.ToString() ?? "null"} available={entry.Available} => {Check(Pallets, entry.Features).Status}");
