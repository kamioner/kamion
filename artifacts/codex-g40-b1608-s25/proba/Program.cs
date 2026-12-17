using System;
using static Game.Gameplay.PalletZoneLoad;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE mm floor 2000x2000, zones [0,1000) 100kg [1000,2000) 250kg; x,y,w,l,kg = 0,750,800,1000,400");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");
static void Verify(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Expected ArgumentException");
}
{
    var unknown = Check(null, 0, 0, null, null);
    var none = Check(F.None, 0, 0, null, null);
    Verify(unknown.Status == V.Unknown && unknown.Loads.Count == 0 && unknown.HeaviestIndex == -1);
    Verify(none.Status == V.Incompatible && none.Loads.Count == 0 && none.HeaviestIndex == -1);
    Verify(Check((F)8, 0, 0, null, null).Status == V.Unknown);
    Console.WriteLine("PASS DeclarationFirst");
}
{
    var zones = new[] { new Zone(0, 1000, 100), new Zone(1000, 2000, 250) };
    var pallets = new[] { new Pallet(0, 750, 800, 1000, 400) };
    var result = Check(F.Pallets, 2000, 2000, zones, pallets);
    Verify(result.Status == V.Compatible && result.HeaviestIndex == 1);
    var a = result.Loads[0];
    var b = result.Loads[1];
    Verify(a.MassKg == 100 && !a.OverLimit && b.MassKg == 300 && b.OverLimit);
    Verify(a.MassKg + b.MassKg == 400 && pallets[0].YMm == 750 && zones[0].LimitKg == 100);
    Console.WriteLine($"{result.Status} kg={a.MassKg},{b.MassKg} over={a.OverLimit},{b.OverLimit} sum={a.MassKg+b.MassKg} heaviestIndex={result.HeaviestIndex}");
    Console.WriteLine("PASS Crossing");
}
{
    var zones = new[] { new Zone(0, 1, 1), new Zone(1, 2, 1), new Zone(2, 3, 1) };
    var result = Check(F.Pallets, 2, 3, zones, new[] {
        new Pallet(0, 0, 1, 3, 1), new Pallet(1, 0, 1, 3, 2) });
    Verify(result.HeaviestIndex == 0);
    foreach (var load in result.Loads)
        Verify(load.Numerator == load.Denominator && !load.OverLimit);
    var thirds = Check(F.Pallets, 1, 3, zones, new[] { new Pallet(0, 0, 1, 3, 1) });
    foreach (var load in thirds.Loads)
        Verify(load.Numerator * 3 == load.Denominator);
    Console.WriteLine("PASS ThirdsAndContact");
}
{
    const int max = int.MaxValue;
    var zones = new[] { new Zone(0, max, max) };
    var result = Check(F.Pallets, max, max, zones, new[] {
        new Pallet(0, 0, max - 1, max, max), new Pallet(max - 1, 0, 1, max, max) });
    Verify(result.Loads[0].MassKg == 2L * max && result.Loads[0].OverLimit);
    Reject(() => Check(F.Pallets, max, max, zones, new[] { new Pallet(max, 0, 1, 1, 1) }));
    Reject(() => Check(F.Pallets, max, max, zones, new[] { new Pallet(0, max, 1, 1, 1) }));
    Console.WriteLine("PASS LimitsAndBounds");
}
{
    var empty = Array.Empty<Pallet>();
    var zones = new[] { new Zone(0, 3, 0) };
    Verify(Check(F.Pallets, 1, 3, zones, empty).HeaviestIndex == -1);
    Reject(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 1, 1), new Zone(2, 3, 1) }, empty));
    Reject(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 2, 1), new Zone(1, 3, 1) }, empty));
    Reject(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 2, 1) }, empty));
    Reject(() => Check(F.Pallets, 1, 3, new[] { new Zone(0, 3, -1) }, empty));
    Reject(() => Check(F.Pallets, 1, 3, zones, new[] { new Pallet(0, 0, 1, 1, 0) }));
    var p = new Pallet(0, 0, 1, 2, 1);
    Reject(() => Check(F.Pallets, 1, 3, zones, new[] { p, p }));
    Console.WriteLine("PASS InvalidData");
}
