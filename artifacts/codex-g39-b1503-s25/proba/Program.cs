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
