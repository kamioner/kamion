using System.Linq;
using Game.Gameplay;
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

void Verify(Feature? required, string expected, string ids,
    params (string Id, Feature? Features, bool Available)[] input)
{
    var copy = input.ToArray();
    var result = CargoFallbackFleet.Select(required, "awaria", input);
    var unknown = string.Join(",", result.UnknownIds);
    if (result.ReplacementId != expected || unknown != ids || !input.SequenceEqual(copy))
        throw new Exception($"Failed: {expected}, {ids}");
    Console.WriteLine($"PASS required={required?.ToString() ?? "null"} replacement={expected ?? "-"} unknown=[{unknown}] unchanged");
}

Verify(Pallets, "zwykla", "brak,bit", fleet);
Verify(None, "pusta", "brak,bit", fleet);
Verify(null, null, "chlodnia,zwykla,brak,bit,pusta", fleet);
Verify((Feature)8, null, "chlodnia,zwykla,brak,bit,pusta", fleet);
Verify(Pallets, "first", "", ("first", Pallets | LooseBulk, true), ("second", Pallets | Refrigeration, true));
Verify(None, "one", "", ("two", Pallets | Refrigeration, true), ("one", LooseBulk, true));
Verify(Pallets, null, "", ("awaria", null, true), ("busy", null, false), ("empty", None, true));
Verify(None, null, "");
