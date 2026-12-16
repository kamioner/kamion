using System.Linq;
using System;
using static Game.Gameplay.CargoFit;

const Feature before = Feature.Pallets, after = Feature.LooseBulk;
var offers = new (string Id, Feature? Required)[] {
    ("P", before), ("L", after), ("U", null)
};
Console.WriteLine($"WORKING_VALUE {before} -> {after}");
foreach (var (id, need) in offers)
    Console.WriteLine($"{id} ({need?.ToString() ?? "null"}) {Check(need, before).Status} -> {Check(need, after).Status}");

Verify(offers, before, after, "L", "P", "U");
const Feature invalid = (Feature)8 | before;
var mixed = new (string Id, Feature? Required)[] {
    ("Z", after), ("Y", before), ("X", null), ("A", after), ("B", before),
    ("C", invalid), ("D", Feature.None), ("E", before | after)
};
Verify(mixed, before, after, "Z,A", "Y,B", "X,C");
Verify(offers, Feature.None, before, "P", "", "U");
Verify(offers, after, Feature.None, "", "L", "U");
Verify(offers, null, after, "", "", "P,L,U");
Verify(offers, before, invalid, "", "", "P,L,U");
Verify(offers, invalid, before, "", "", "P,L,U");
Verify(offers, after, null, "", "", "P,L,U");

static void Verify((string Id, Feature? Required)[] input, Feature? from, Feature? to,
    string gained, string lost, string unknown)
{
    var snapshot = input.ToArray();
    var result = Game.Gameplay.TrailerSwapImpact.Compare(input, from, to);
    var actual = (string.Join(",", result.Gained), string.Join(",", result.Lost),
        string.Join(",", result.Unknown));
    if (actual != (gained, lost, unknown) || !snapshot.SequenceEqual(input))
        throw new Exception($"Unexpected {actual} or modified input");
    Console.WriteLine($"PASS {from?.ToString() ?? "null"} -> {to?.ToString() ?? "null"} (Gained, Lost, Unknown) = {actual}, input unchanged");
}
