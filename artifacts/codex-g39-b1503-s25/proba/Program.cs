using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

var dock = new F(0,0,0,4,10);
var inside = new F(1.25,0,0,2,8);
var outside = new F(1.26,0,0,2,8);
(double time, F? pose)[] samples = {
    (0,inside),(2,inside),(3,outside),(4,inside),(5,inside),
    (6,null),(7,inside),(10,inside),(11,inside)
};
Console.WriteLine("WORKING_VALUE dock=(0,0,0,4,10) trailer=(x,0,0,2,8) tolerance=0.25 m gap=2 s");
foreach (var (time,pose) in samples)
{
    bool? fits = pose.HasValue ? DockEnvelope.Fits(dock,pose.Value,0.25) : null;
    Console.WriteLine($"t={time} x={pose?.X} Fits={fits?.ToString() ?? "missing"}");
}

double?[] starts = {0,0,null,4,4,null,7,10,10};
double[] durations = {0,2,0,0,1,0,0,0,1};
var original = samples.AsSpan().ToArray();
for (int i = 0; i <= samples.Length; i++)
{
    var result = DockHoldWindow.Evaluate(dock,0.25,2,samples.AsSpan(0,i));
    Console.WriteLine($"n={i} start={result.StartSeconds?.ToString() ?? "-"} duration={result.DurationSeconds}");
    if (result.StartSeconds != (i == 0 ? null : starts[i-1]) ||
        result.DurationSeconds != (i == 0 ? 0 : durations[i-1])) throw new Exception($"prefix {i}");
}
if (!samples.AsSpan().SequenceEqual(original)) throw new Exception("mutation");
var rotated = new[] {(0d,(F?)new F(0,0,Math.PI/4,2,8))};
if (DockHoldWindow.Evaluate(dock,0.25,2,rotated).StartSeconds.HasValue) throw new Exception("corner");
void Reject(double time, F? pose, double tolerance=0.25, double gap=2)
{
    try { DockHoldWindow.Evaluate(dock,tolerance,gap,new[] {(2d,(F?)null),(time,pose)}); }
    catch (ArgumentException) { return; }
    throw new Exception("accepted invalid input");
}
Reject(1,inside);
Reject(2,inside);
Reject(double.NaN,inside);
Reject(3,default(F));
Reject(3,new F(0,0,double.PositiveInfinity,2,8));
Reject(3,inside,-1);
Reject(3,inside,0,double.NaN);
Console.WriteLine("PASS");
