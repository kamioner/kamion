using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

Console.WriteLine("WORKING_VALUE (X,Z,yaw,width,length) m/rad");
F dock = new F(0,0,Math.PI - .01,4,10);
F before = new F(.5,0,Math.PI - .02,2,8);
F after = new F(0,0,-Math.PI + .29,2,8);
double tolerance = .125;
string Show(F f) => FormattableString.Invariant($"({f.X},{f.Z},{f.Yaw},{f.Width},{f.Length})");
Console.WriteLine(FormattableString.Invariant($"dock={Show(dock)} before={Show(before)} after={Show(after)} tolerance={tolerance}"));
bool first = DockEnvelope.Fits(dock,before,tolerance);
bool last = DockEnvelope.Fits(dock,after,tolerance);
Console.WriteLine($"DockEnvelope.Fits {first} -> {last}");
if (!first || last) throw new Exception("baseline");
