using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
string[] manifest = { "C", "A", "B" };
string[] scans = { "Z", "B", "a", "Z", "B", "Z" };
foreach (var (declared, ids, reads) in new (F?, string[], string[])[] {
    (null, manifest, scans), (F.None, manifest, scans), (F.Pallets, manifest, scans),
    (F.Pallets, manifest, Array.Empty<string>()), (F.Pallets, new[]{"B","B"}, scans)
})
{
    var fit = CargoFit.Check(F.Pallets, declared).Status;
    int? hits = fit == CargoFit.Verdict.Compatible
        ? reads.Count(id => ids.Contains(id, StringComparer.Ordinal)) : null;
    Console.WriteLine($"{declared?.ToString() ?? "null"} [{string.Join(",",ids)}] [{string.Join(",",reads)}] {fit} hits={hits}");
}
