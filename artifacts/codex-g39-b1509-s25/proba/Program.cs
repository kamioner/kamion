using System;
using System.Linq;
using Game.Gameplay;

var rigs = new[] { ("long", 17d, 2.5), ("short", 11d, 2.5), ("wide", 11d, 2.51) };
var bays = new[] { ("L", 17.5, 3d), ("S", 11.5, 3d) };
const double margin = 0.5;
Console.WriteLine("WORKING_VALUE m: long 17x2.5, short 11x2.5, wide 11x2.51; L 17.5x3, S 11.5x3; margin 0.5; close L");
foreach (var (id, length, width) in rigs)
{
    var fits = bays.Where(b => TruckBayFit.Fits(b.Item2, b.Item3, length, width, margin));
    Console.WriteLine($"Fits {id}: {fits.Count()} -> {fits.Count(b => b.Item1 != "L")}");
}

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Expected invalid input");
}

var closed = new[] { "L", "L" };
var result = BayClosureImpact.Evaluate(rigs, bays, closed, margin);
var expected = new[] { ("long", 1, 0, true), ("short", 2, 1, false), ("wide", 0, 0, false) };
Check(result.Count == expected.Length);
for (int i = 0; i < result.Count; i++)
{
    var r = result[i];
    Check((r.RigId, r.Before, r.After, r.LostLastOption) == expected[i]);
    Console.WriteLine($"Impact {r.RigId}: {r.Before} -> {r.After}, lost={r.LostLastOption}");
}
Check(rigs[0] == ("long", 17d, 2.5) && bays[0] == ("L", 17.5, 3d) && closed.SequenceEqual(new[]{"L","L"}));
Check(BayClosureImpact.Evaluate(rigs, bays, new[]{"L","S"}, margin)[1].LostLastOption);
Check(BayClosureImpact.Evaluate(rigs, bays, Array.Empty<string>(), margin)[1].After == 2);
Check(!BayClosureImpact.Evaluate(rigs, Array.Empty<(string,double,double)>(), Array.Empty<string>(), 0)[0].LostLastOption);
Reject(() => BayClosureImpact.Evaluate(null, bays, closed, margin));
Reject(() => BayClosureImpact.Evaluate(rigs, null, closed, margin));
Reject(() => BayClosureImpact.Evaluate(rigs, bays, null, margin));
Reject(() => BayClosureImpact.Evaluate(rigs, bays, new[]{"l"}, margin));
Reject(() => BayClosureImpact.Evaluate(new[]{rigs[0],rigs[0]}, bays, closed, margin));
Reject(() => BayClosureImpact.Evaluate(rigs, new[]{bays[0],bays[0]}, closed, margin));
Reject(() => BayClosureImpact.Evaluate(new[]{(" ",1d,1d)}, bays, closed, margin));
foreach (double bad in new[]{-1d, double.NaN, double.PositiveInfinity})
{
    Reject(() => BayClosureImpact.Evaluate(rigs, bays, closed, bad));
    Reject(() => BayClosureImpact.Evaluate(new[]{("r",bad,1d)}, bays, closed, margin));
    Reject(() => BayClosureImpact.Evaluate(rigs, new[]{("L",1d,bad)}, closed, margin));
}
Reject(() => BayClosureImpact.Evaluate(rigs, new[]{("L",0d,3d)}, closed, margin));
Console.WriteLine("PASS");
