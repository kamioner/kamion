using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

var offers = new (string Id, F? Required)[] {
    ("mleko", F.Refrigeration), ("palety-chlodzone", F.Pallets | F.Refrigeration),
    ("gotowe", F.None), ("brak", null), ("bit", (F)8), ("jogurt", F.Refrigeration)
};
var expected = new[] { V.Incompatible, V.Incompatible, V.Compatible, V.Unknown, V.Unknown, V.Incompatible };
Console.WriteLine("WORKING_VALUE | declared=None");
for (int i = 0; i < offers.Length; i++)
{
    var o = offers[i];
    var status = CargoFit.Check(o.Required, F.None).Status;
    Console.WriteLine($"{o.Id} | {o.Required?.ToString() ?? "null"} | {status}");
    if (status != expected[i]) throw new Exception(o.Id);
}

var snapshot = offers.ToArray();
var result = CargoUpgradeReach.Evaluate(F.None, offers);
foreach (var u in result.Upgrades)
    Console.WriteLine($"+{u.Added} => [{string.Join(", ", u.OfferIds)}]");
Require(result.DeclarationKnown && result.Baseline.Select(b => b.Status).SequenceEqual(expected));
Require(result.Upgrades.Count == 3 && result.Upgrades.Sum(u => u.OfferIds.Count) == 2);
Require(result.Upgrades.Single(u => u.Added == F.Refrigeration).OfferIds.SequenceEqual(new[]{"mleko","jogurt"}));
Require(offers.SequenceEqual(snapshot));
foreach (F? unknown in new F?[] { null, (F)9 })
{
    var r = CargoUpgradeReach.Evaluate(unknown, offers);
    Require(!r.DeclarationKnown && r.Upgrades.Count == 0 && r.Baseline.All(b => b.Status == V.Unknown));
}
var repeated = offers.Append(offers[0]).ToArray();
var pallets = CargoUpgradeReach.Evaluate(F.Pallets, repeated);
Require(pallets.Upgrades.Count == 2 && pallets.Upgrades.All(u => u.Added != F.Pallets));
Require(pallets.Upgrades.Single(u => u.Added == F.Refrigeration).OfferIds
    .SequenceEqual(new[]{"mleko","palety-chlodzone","jogurt"}));
var full = CargoUpgradeReach.Evaluate(F.Pallets | F.Refrigeration | F.LooseBulk, offers);
Require(full.DeclarationKnown && full.Upgrades.Count == 0);
Console.WriteLine("PASS | baseline, independent additions, order, unchanged input, unknown, duplicates, full");

static void Require(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{
    if (!ok) throw new Exception($"Failed at line {line}");
}
