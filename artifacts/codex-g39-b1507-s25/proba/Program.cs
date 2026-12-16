using System;
using Game.Gameplay;

Console.WriteLine("WORKING_VALUE truck 10 x 2 m, margin 1 m");
var bays = new (string id, double length, double width, bool free)[] {
    ("large", 15, 4, true), ("busy", 10, 3, false), ("narrow", 12, 2.5, true),
    ("first", 11, 3, true), ("second", 11, 3, true)
};
foreach (var b in bays)
    Console.WriteLine($"{b.id} {b.length} x {b.width} free={b.free} Fits={TruckBayFit.Fits(b.length,b.width,10,2,1)}");

var snapshot = bays.Clone();
Check("minimum+tie", bays, BayBestUse.Status.Selected, "first", 33);
if (!System.Linq.Enumerable.SequenceEqual(bays, (ValueTuple<string,double,double,bool>[])snapshot))
    throw new Exception("Mutation");
var busy = ("busy", 11d, 3d, false);
Check("occupied fits", new[] { busy, bays[0] }, BayBestUse.Status.Selected, "large", 60);
Check("occupied", new[] { busy }, BayBestUse.Status.NoFree);
Check("empty", bays[..0], BayBestUse.Status.NoFree);
Check("narrow", new[] { bays[2] }, BayBestUse.Status.NoFit);
Check("missing", null, BayBestUse.Status.InvalidInput);
Check("bad id", new[] { bays[0], (" ", 11d, 3d, true) }, BayBestUse.Status.InvalidInput);
Check("overflow", new[] { ("x", double.MaxValue, 3d, true) }, BayBestUse.Status.InvalidInput);
Check("negative margin", bays, BayBestUse.Status.InvalidInput, margin: -1);
Check("NaN", bays, BayBestUse.Status.InvalidInput, margin: double.NaN);

static void Check(string label, (string,double,double,bool)[] input, BayBestUse.Status status,
    string id = null, double area = 0, double margin = 1)
{
    var result = BayBestUse.Select(input, 10, 2, margin);
    if (result != (status, id, area)) throw new Exception($"{label} {result}");
    Console.WriteLine($"PASS {label} {result}");
}
