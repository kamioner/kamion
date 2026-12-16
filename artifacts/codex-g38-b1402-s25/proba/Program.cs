using System;
using static Game.Gameplay.CargoFit;

const Feature before = Feature.Pallets, after = Feature.LooseBulk;
var offers = new (string Id, Feature? Required)[] {
    ("P", before), ("L", after), ("U", null)
};
Console.WriteLine($"WORKING_VALUE {before} -> {after}");
foreach (var (id, need) in offers)
    Console.WriteLine($"{id} ({need?.ToString() ?? "null"}) {Check(need, before).Status} -> {Check(need, after).Status}");
