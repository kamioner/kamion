using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

Console.WriteLine("WORKING_VALUE (X,Z,yaw,width,length) m/rad");
F dock = new F(0,0,0,4,10);
Check(dock, new F(3,-4,0,2,6), 0);
Check(dock, new F(0,0,0,5,6), 0);
Check(dock, new F(0,0,Math.PI/2,2,6), 0);
Check(dock, new F(1.25,2.25,0,2,6), .25);
Check(dock, new F(-2,0,0,4.5,6), .25);
Check(dock, new F(1,0,.2,2,6), 0);
Check(new F(100,200,.7,4,10), new F(104,205,.7,2,6), 0);

static string Show(F f) => FormattableString.Invariant($"({f.X},{f.Z},{f.Yaw},{f.Width},{f.Length})");
static void Check(F d, F t, double tol)
{
    Console.WriteLine(FormattableString.Invariant($"{Show(d)} {Show(t)} tol={tol} Fits={DockEnvelope.Fits(d,t,tol)}"));
}
