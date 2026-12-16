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
        Console.WriteLine($"{i} baseline={baseline}");
    }
}
