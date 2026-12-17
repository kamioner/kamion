using System;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;

Console.WriteLine("WORKING_VALUE mm: interior=2100 clearance=100 spacer=20 A=2000 B=1000+990");
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var status = Check(Feature.Pallets, declaration).Status;
    Console.WriteLine($"CargoFit {declaration?.ToString() ?? "null"}: {status}, no stack measurements");
}

var plan = new[] { ("B", 1000), ("A", 2000), ("B", 990) };
void Require(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
foreach (Feature? declaration in new Feature?[] { null, Feature.None, Feature.Pallets })
{
    var result = PalletStackHeight.Check(declaration, 2100, 100, 20, plan);
    var expected = declaration == null ? Verdict.Unknown :
        declaration == Feature.None ? Verdict.Incompatible : Verdict.Compatible;
    Require(result.Status == expected && result.Stacks.Count == (expected == Verdict.Compatible ? 2 : 0),
        $"{expected} stacks={result.Stacks.Count}");
    foreach (var pair in result.Stacks)
        Console.WriteLine($"{pair.Key} height={pair.Value.HeightMm} free={pair.Value.FreeHeightMm} tooHigh={pair.Value.TooHigh}");
}
var pallets = Feature.Pallets;
var stacks = PalletStackHeight.Check(pallets, 2100, 100, 20, plan).Stacks;
Require(stacks["A"].HeightMm == 2000 && stacks["A"].FreeHeightMm == 0 && !stacks["A"].TooHigh, "single");
Require(stacks["B"].HeightMm == 2010 && stacks["B"].FreeHeightMm == -10 && stacks["B"].TooHigh, "spacer");
Require(PalletStackHeight.Check(pallets, 2100, 100, 0, plan).Stacks["B"].FreeHeightMm == 10, "without spacer");
Require(plan[0] == ("B", 1000) && plan[1] == ("A", 2000) && plan[2] == ("B", 990), "unchanged");
const int max = int.MaxValue;
var large = PalletStackHeight.Check(pallets, max, 0, max, new[] { ("a", max), ("a", max), ("a", max), ("A", 1) }).Stacks;
Require(large.Count == 2 && large["a"].FreeHeightMm == -4L * max, "wide sum and ordinal IDs");
Require(PalletStackHeight.Check(null, 0, -1, -1, null).Status == Verdict.Unknown &&
        PalletStackHeight.Check(Feature.None, 0, -1, -1, null).Status == Verdict.Incompatible, "gate first");
void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Invalid input accepted");
}
Reject(() => PalletStackHeight.Check(pallets, 0, 0, 0, plan));
Reject(() => PalletStackHeight.Check(pallets, 1, -1, 0, plan));
Reject(() => PalletStackHeight.Check(pallets, 1, 0, -1, plan));
Reject(() => PalletStackHeight.Check(pallets, 1, 0, 0, null));
Reject(() => PalletStackHeight.Check(pallets, 1, 0, 0, new[] { (" ", 1) }));
Reject(() => PalletStackHeight.Check(pallets, 1, 0, 0, new[] { ("A", 0) }));
Console.WriteLine("PASS 6 invalid inputs rejected");
