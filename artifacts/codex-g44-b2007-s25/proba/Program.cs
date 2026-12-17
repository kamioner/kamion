using System.Linq;
using static Game.Gameplay.ReceiptHoldScope;
using System;

using static Game.Gameplay.CargoFit;

var manifest = new[] { ("D","P3","L2"), ("C","P2","L1"), ("B","P1","L2"), ("A","P1","L1") };
var declarations = new Feature?[] { null, Feature.None, Feature.Pallets };
Console.WriteLine("WORKING_VALUE " + string.Join(", ", manifest));
Console.WriteLine("Carton A scan, Pallet P1 seal, Lot L1 quality, Pallet p1 foreign");
foreach (var d in declarations)
    Console.WriteLine($"CargoFit {d?.ToString() ?? "null"} -> {Check(Feature.Pallets,d).Status}");

DeclarationGatesManifestValidation();
OverlapPreservesReasonsAndForeignPallet();
DeduplicatesReasonsAndOrdersMissingTargets();
RejectsInvalidRowsAndHolds();
Console.WriteLine("PASS");

static void Equal<T>(T expected, T actual)
{
    if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
}

static void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T ex) when (ex.GetType() == typeof(T)) { return; }
    throw new Exception($"Expected {typeof(T)}");
}

void DeclarationGatesManifestValidation()
{
    Equal(Verdict.Unknown, Resolve(null, null, null).Status);
    Equal(Verdict.Incompatible, Resolve(Feature.None, null, null).Status);
    Equal(Verdict.Unknown, Resolve((Feature)int.MaxValue, null, null).Status);
}

void OverlapPreservesReasonsAndForeignPallet()
{

    var holds = new[]
    {
        new Hold(Target.Carton, "A", "scan"),
        new Hold(Target.Pallet, "P1", "seal"),
        new Hold(Target.Lot, "L1", "quality"),
        new Hold(Target.Pallet, "p1", "foreign")
    };
    var result = Resolve(Feature.Pallets, manifest, holds);
    Equal(Verdict.Compatible, result.Status);
    foreach (var pair in result.Held) Console.WriteLine($"{pair.Key} = {string.Join(",", pair.Value)}");
    foreach (var h in result.Unresolved) Console.WriteLine($"Unresolved {h.Kind} {h.Id} {h.Reason}");
    Equal("A,B,C", string.Join(",", result.Held.Keys));
    Equal("quality,scan,seal", string.Join(",", result.Held["A"]));
    Equal("seal", result.Held["B"].Single());
    Equal("quality", result.Held["C"].Single());
    Equal(holds[3], result.Unresolved.Single());
    Equal("D", manifest[0].Item1);
    Equal("A", holds[0].Id);
}

void DeduplicatesReasonsAndOrdersMissingTargets()
{
    var result = Resolve(Feature.Pallets, new[] { ("A","P","L") }, new[]
    {
        new Hold(Target.Lot, "P", "missing"),
        new Hold(Target.Pallet, "P", "seal"),
        new Hold(Target.Carton, "A", "seal"),
        new Hold(Target.Carton, "a", "missing")
    });
    Equal("seal", result.Held["A"].Single());
    Equal("a,P", string.Join(",", result.Unresolved.Select(h => h.Id)));
}

void RejectsInvalidRowsAndHolds()
{
    var rows = new[] { ("A","P","L") };
    Throws<ArgumentNullException>(() => Resolve(Feature.Pallets, null, Array.Empty<Hold>()));
    Throws<ArgumentNullException>(() => Resolve(Feature.Pallets, rows, null));
    Throws<ArgumentException>(() => Resolve(Feature.Pallets, new[] { rows[0], rows[0] }, Array.Empty<Hold>()));
    Throws<ArgumentException>(() => Resolve(Feature.Pallets, new[] { ("A"," ","L") }, Array.Empty<Hold>()));
    Throws<ArgumentException>(() => Resolve(Feature.Pallets, rows, new[] { new Hold(Target.Lot, "L", " ") }));
    Throws<ArgumentOutOfRangeException>(() => Resolve(Feature.Pallets, rows, new[] { new Hold((Target)int.MaxValue, "L", "x") }));
}

