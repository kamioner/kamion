using System;
using System.Linq;
using Game.Gameplay;

static GateWaypoint Point(string key)
{
    var parts = key.Split('/');
    var gate = new CompanyDirectory.Gate(parts[0], parts[1], parts[2], parts[1], 0, 0, 0);
    var directory = new CompanyDirectory(CompanyDirectory.Schema, new[] { gate });
    if (!GateWaypoint.TryCreate(directory, parts[0], parts[1], parts[2], out var point))
        throw new Exception(key);
    return point;
}

Console.WriteLine("WORKING_VALUE | region/company/gate | baseline | expected | actual");
Check("R/X/a R/X/b R/Y/c R/X/a", 1);
Check("R/X/a S/X/b");
Check("R/X/a R/X/a R/X/b R/X/a", 2, 3);
Check("R/X/a R/Y/a R/X/b");
Check("R/X/a R/X/A R/x/b S/x/c S/x/d", 1, 4);
Check("R/X/a");
Check("");
if (YardGateChange.Indices(new[] { Point("R/X/a"), null, Point("R/X/b") }).Count != 0)
    throw new Exception("Missing point");
Console.WriteLine("Missing point breaks adjacency: PASS");

static void Check(string input, params int[] expected)
{
    var route = input.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Point).ToArray();
    var baseline = Enumerable.Range(1, Math.Max(0, route.Length - 1))
        .Where(i => route[i - 1].GateId != route[i].GateId);
    var actual = YardGateChange.Indices(route);
    Console.WriteLine($"'{input}' | [{string.Join(",", baseline)}] | [{string.Join(",", expected)}] | [{string.Join(",", actual)}]");
    if (!actual.SequenceEqual(expected)) throw new Exception(input);
}
