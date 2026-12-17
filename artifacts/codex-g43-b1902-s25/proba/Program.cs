using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using E = Game.Gameplay.CrateScanAudit.Error;

// WORKING_VALUE
string[] manifest = { "C", "A", "B" };
string[] scans = { "Z", "B", "a", "Z", "B", "Z" };
Check(null, manifest, scans, V.Unknown);
Check(F.None, manifest, scans, V.Incompatible);
Check(F.Pallets, manifest, scans, V.Compatible, E.None, 1, "A,C", "Z,a", "B,Z");
Check(F.Pallets, manifest, Array.Empty<string>(), V.Compatible, E.None, 0, "A,B,C");
Check(F.Pallets, new[]{"B","B"}, scans, V.Compatible, E.InvalidManifest);
Check(null, null, null, V.Unknown);
Check(F.None, null, null, V.Incompatible);
Check(F.Pallets, null, scans, V.Compatible, E.InvalidManifest);
Check(F.Pallets, Array.Empty<string>(), scans, V.Compatible, E.InvalidManifest);
Check(F.Pallets, new[]{" "}, scans, V.Compatible, E.InvalidManifest);
Check(F.Pallets, manifest, null, V.Compatible, E.InvalidScans);
Check(F.Pallets, manifest, new[]{"A",null}, V.Compatible, E.InvalidScans);
Check(F.Pallets, manifest, new[]{"A"," "}, V.Compatible, E.InvalidScans);
Check(F.Pallets | F.Refrigeration, manifest, manifest, V.Compatible, E.None, 3);
Console.WriteLine("PASS");

static void Check(F? declared, string[] ids, string[] reads, V expected, E error = E.None,
    int? matched = null, string missing = "", string foreign = "", string repeated = "")
{
    var beforeIds = ids?.ToArray();
    var beforeReads = reads?.ToArray();
    var result = CrateScanAudit.Compare(declared, ids, reads);
    Console.WriteLine($"{declared?.ToString() ?? "null"} [{Join(ids)}] [{Join(reads)}] {result.Fit} {result.Problem} matched={result.Matched} missing={Join(result.Missing)} foreign={Join(result.Foreign)} repeated={Join(result.Repeated)}");
    if (result.Fit != expected || result.Problem != error || result.Matched != matched ||
        Join(result.Missing) != missing || Join(result.Foreign) != foreign ||
        Join(result.Repeated) != repeated || (ids != null && !ids.SequenceEqual(beforeIds)) ||
        (reads != null && !reads.SequenceEqual(beforeReads)))
        throw new Exception("Unexpected result or input mutation");
}

static string Join(System.Collections.Generic.IEnumerable<string> values)
    => values == null ? "null" : string.Join(",", values.Select(v => v ?? "null"));
