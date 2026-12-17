using System;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE
var directory = new CompanyDirectory(CompanyDirectory.Schema,
    new[] { ("R","C","A"), ("R","C","B"), ("r","C","A"), ("R","c","A"), ("R","C","a") }
    .Select(k => new CompanyDirectory.Gate(k.Item1, k.Item2, k.Item3, "", 0, 0, 0)));
GateWaypoint Resolve(char code)
{
    var key = code switch {
        'r' => ("r","C","A"), 'c' => ("R","c","A"),
        '!' => ("R","C"," "), _ => ("R","C",code.ToString())
    };
    bool found = GateWaypoint.TryCreate(directory, key.Item1, key.Item2, key.Item3, out var point);
    if (found != (code != '?' && code != '!')) throw new Exception("Lookup");
    return point;
}
foreach (var (input, expected) in new[] {
    ("AABA","0:A/2 2:B/1 3:A/1"), ("A?A","0:A/1 1:?/1 2:A/1"),
    ("?!","0:?/1 1:?/1"), ("",""), ("AAA","0:A/3"),
    ("ArAcAa","0:A/1 1:r/1 2:A/1 3:c/1 4:A/1 5:a/1")
})
{
    var plan = input.Select(Resolve).ToArray();
    Console.WriteLine(($"[{input}] => " + string.Join(" ", plan.Select(w =>
        w == null ? "?" : $"{w.RegionId}/{w.CompanyId}/{w.GateId}"))).TrimEnd());
    var original = plan.ToArray();
    var runs = GateStopRuns.Build(plan);
    var actual = string.Join(" ", runs.Select(run => {
        var w = run.Waypoint;
        if (!ReferenceEquals(w, original[run.StartIndex]) || run.IsResolved != (w != null))
            throw new Exception("Waypoint");
        string code = w == null ? "?" : w.RegionId == "r" ? "r" : w.CompanyId == "c" ? "c" : w.GateId;
        return $"{run.StartIndex}:{code}/{run.Count}";
    }));
    Console.WriteLine($"  [{actual}]");
    if (actual != expected || !original.SequenceEqual(plan)) throw new Exception(input);
}
try { GateStopRuns.Build(null); throw new Exception("Null plan accepted"); }
catch (ArgumentNullException e) when (e.ParamName == "plan") { }
Console.WriteLine("PASS (WORKING_VALUE)");
