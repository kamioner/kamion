using System;
using System.Linq;
using Game.Gameplay;

// WORKING_VALUE
static (string Region, string Company, GateWaypoint Point) Stop(string r, string c, string id, int x)
{
    var directory = new CompanyDirectory(CompanyDirectory.Schema,
        new[] { new CompanyDirectory.Gate(r, c, id, c, x, 0, 0) });
    if (!GateWaypoint.TryCreate(directory, r, c, id, out var point)) throw new Exception(id);
    return (r, c, point);
}

var a = Stop("r", "c", "A", 0);
var loop = new[] { a, Stop("r", "c", "B", 0), Stop("r", "c", "A", 1) };
var mixed = new[] { a, Stop("r", "d", "A", 0), Stop("s", "c", "A", 0), loop[2] };
foreach (var route in new[] { loop, mixed })
{
    Console.WriteLine("WORKING_VALUE " + string.Join(", ", route.Select(s =>
        $"{s.Region}/{s.Company}/{s.Point.GateId}")));
    for (int i = -1; i <= route.Length; i++)
    {
        bool valid = i >= 0 && i < route.Length;
        bool Match((string Region, string Company, GateWaypoint Point) s) =>
            s.Point.GateId == route[i].Point.GateId;
        string baseline = valid ? $"{route.Take(i+1).Count(Match)}/{route.Count(Match)}" : "-";
        var result = GateVisitOrder.At(route, i);
        string actual = result is { } v ? $"{v.Number}/{v.Total}" : "-";
        string expected = !valid ? "-" : i == 0 ? "1/2" : i == route.Length-1 ? "2/2" : "1/1";
        Console.WriteLine($"{i} baseline={baseline} actual={actual} expected={expected}");
        if (actual != expected) throw new Exception("Wrong visit order");
    }
}
if (GateVisitOrder.At(null, 0) != null ||
    GateVisitOrder.At(new[] { a, default }, 0) != null ||
    GateVisitOrder.At(new[] { ("r", "", a.Point) }, 0) != null)
    throw new Exception("Missing context");
Console.WriteLine("PASS");
