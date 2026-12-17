using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE | szkody b:udar A:udar C:inne | udar wymaga foto,akt | b:foto x2 A:akt");
foreach (var declared in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
{
    var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
    Console.WriteLine($"{declared?.ToString() ?? "null"} -> {fit.Status} | brak cech [{string.Join(",", fit.Missing)}]");
}

var damages = new[] { ("b", "udar"), ("A", "udar"), ("C", "inne") };
var kinds = new[] { "foto", "akt" };
var rules = new[] { ("udar", kinds) };
var files = new[] { ("b", "foto"), ("b", "foto"), ("A", "akt") };
Check(null, CargoFit.Verdict.Unknown);
Check(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
Check(CargoFit.Feature.Pallets, CargoFit.Verdict.Compatible);

void Check(CargoFit.Feature? declaration, CargoFit.Verdict expected)
{
    var (status, rows) = ReceiptEvidenceGap.Check(declaration, damages, rules, files);
    Require(status == expected && rows.Count == (status == CargoFit.Verdict.Compatible ? 3 : 0));
    Console.WriteLine($"Po | {status} | szkody {rows.Count}");
    foreach (var row in rows)
        Console.WriteLine($"{row.DamageId} {row.Cause} reguła={row.HasRule} braki=[{string.Join(",", row.Missing)}]");
    if (rows.Count == 0) return;
    Require(rows[0].DamageId == "A" && rows[0].HasRule && rows[0].Missing is ["foto"]);
    Require(rows[1].DamageId == "C" && rows[1].Cause == "inne" && !rows[1].HasRule && rows[1].Missing.Count == 0);
    Require(rows[2].DamageId == "b" && rows[2].HasRule && rows[2].Missing is ["akt"]);
    Require(kinds[0] == "foto" && damages[0].Item1 == "b" && files[0].Item1 == "b");
}

static void Require(bool ok)
{
    if (!ok) throw new Exception("FAIL");
}

const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
var sorted = ReceiptEvidenceGap.Check(pallets, new[] { ("a","udar"), ("A","udar") },
    new[] { ("udar", new[] { "foto","akt","akt" }) }, new[] { ("a","foto"), ("a","akt"), ("A","Foto") });
Require(sorted.Findings[0].Missing is ["akt","foto"] && sorted.Findings[1].Missing.Count == 0);
Require(ReceiptEvidenceGap.Check(null, null, null, null).Status == CargoFit.Verdict.Unknown);
Require(ReceiptEvidenceGap.Check(CargoFit.Feature.None, null, null, null).Status == CargoFit.Verdict.Incompatible);
Invalid(() => ReceiptEvidenceGap.Check(pallets, damages, rules, new[] { ("X","foto") }));
Invalid(() => ReceiptEvidenceGap.Check(pallets, damages, rules, new[] { ("A"," ") }));
Invalid(() => ReceiptEvidenceGap.Check(pallets, damages, new[] { rules[0], rules[0] }, files));
Invalid(() => ReceiptEvidenceGap.Check(pallets, new[] { damages[0], damages[0] }, rules, files));
Invalid(() => ReceiptEvidenceGap.Check(pallets, null, rules, files));
Console.WriteLine("PASS | deklaracje, przypisanie, duplikaty, brak reguły, kolejność, walidacja");

static void Invalid(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Nie odrzucono danych");
}
