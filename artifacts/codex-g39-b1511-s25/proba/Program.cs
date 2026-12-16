using System;
using Game.Gameplay;

// WORKING_VALUE: synthetic keys, coordinates and case count.
static GateWaypoint Point(string key, int east = 0)
{
    if (key == "-") return null;
    var ids = key.Split('/');
    var gate = new CompanyDirectory.Gate(ids[0], ids[1], ids[2].Trim(), null, east, 0, 0);
    var directory = new CompanyDirectory(CompanyDirectory.Schema, new[] { gate });
    if (GateWaypoint.TryCreate(directory, ids[0], ids[1], ids[2], out var point) != (ids[2] == gate.GateId))
        throw new Exception(key);
    return point;
}

var cases = new[] {
    ("R/C/G", "R/C/G", 0, "Match"),
    ("R/C/G", "R/C/G", 9, "Match"),
    ("R/C/G", "r/c/g", 0, "WrongRegion"),
    ("R/C/G", "R/c/G", 0, "WrongCompany"),
    ("R/C/G", "R/c/g", 0, "WrongCompany"),
    ("R/C/G", "R/C/g", 0, "WrongGate"),
    ("R/C/G", "-", 0, "Unknown"),
    ("-", "R/C/G", 0, "Unknown"),
    ("-", "-", 0, "Unknown"),
    ("R/C/G", "R/C/ G", 0, "Unknown")
};
int passed = 0;
foreach (var (plan, report, east, expected) in cases)
{
    var a = Point(plan);
    var b = Point(report, east);
    var baseline = a == null || b == null ? "Unknown" : a.GateId == b.GateId ? "Match" : "WrongGate";
    var result = args.Length == 1 && args[0] == "--baseline" ? baseline : GateArrivalCheck.Compare(a, b).ToString();
    Console.WriteLine($"{plan} -> {report} east={east} expected={expected} actual={result}");
    if (result == expected) passed++;
}
Console.WriteLine($"WORKING_VALUE {passed}/{cases.Length}");
if (args.Length == 0 && passed != cases.Length) throw new Exception("Arrival mismatch");
