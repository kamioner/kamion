using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE (X,Z,yaw,width,length) m,rad");
var dock = new F(2, 3, 0, 4, 8);
double q = Math.PI / 2;
Check(dock, new F(0.5, 4, 0, 2, 4), false);
Check(new F(3,-2,q,4,8), new F(4,-0.5,q,2,4), false);
Check(dock, new F(0.75,4,0,2,4), true);
Check(dock, new F(2,3,q,2,4), false);
Check(dock, new F(1,3,Math.Atan2(3,4),2,4), false);

static void Check(F d, F t, bool expected)
{
    const double tol = 0.25;
    static string Show(F f) => $"({f.X},{f.Z},{f.Yaw},{f.Width},{f.Length})";
    bool fits = DockEnvelope.Fits(d,t,tol);
    Console.WriteLine($"dock={Show(d)} trailer={Show(t)} tol={tol} Fits={fits}");
    if (fits != expected) throw new Exception();
}
