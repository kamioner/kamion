using System;
using Game.Gameplay;
using Bay = (double Length, double Width);

Bay[] empty = Array.Empty<Bay>();
Bay[] small = { (11, 2.99) };
Bay[] fit = { (9, 3), (11, 3) };
Bay[][] route = { empty, small, null, small, empty, fit, empty, small, empty };
Console.WriteLine("WORKING_VALUE m: truck 10 x 2, margin 1; E=[], S=[11x2.99], ?=null, F=[9x3,11x3]");
Console.WriteLine("route: E S ? S E F E S E");
foreach (var stop in route)
    Console.Write(stop == null ? "? " : Array.Exists(stop, b =>
        TruckBayFit.Fits(b.Length, b.Width, 10, 2, 1)) ? "yes " : "no ");
Console.WriteLine();

void Check(Bay[][] stops, (int, int, int, bool) expected, double length = 10, double width = 2, double margin = 1)
{
    var actual = BayRouteCoverage.Evaluate(stops, length, width, margin);
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}");
    Console.WriteLine($"PASS {actual}");
}
Check(route, (3, 6, 8, false));
Check(new[] { empty, small, null, small, empty }, (2, 0, 1, false));
Check(new[] { empty, fit, small }, (1, 0, 0, true));
Check(new[] { fit }, (0, -1, -1, true));
Check(Array.Empty<Bay[]>(), (0, -1, -1, true));
Check(null, (0, -1, -1, false));
Check(route, (0, -1, -1, false), margin: -1);
Check(route, (0, -1, -1, false), length: 0);
Check(route, (0, -1, -1, false), width: double.NaN);
Check(route, (0, -1, -1, false), length: double.MaxValue, margin: double.MaxValue);
Check(new[] { empty, new Bay[] { (11, 3), (0, 3) }, empty }, (1, 0, 0, false));
Check(new[] { new Bay[] { (11, double.PositiveInfinity) } }, (0, -1, -1, false));
if (route[2] != null || route[5] != fit || fit[1] != (11, 3) || small[0] != (11, 2.99))
    throw new Exception("Input changed");
Console.WriteLine("PASS input");
