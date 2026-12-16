using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;

System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
Console.WriteLine("WORKING_VALUE (X,Z,yaw,width,length) m,rad");
var dock = new F(2, 3, 0, 4, 8);
double q = Math.PI / 2;
Check(dock, new F(0.5,4,0,2,4), false,true,-0.25,2.75,1.25,3.25);
Check(new F(3,-2,q,4,8), new F(4,-0.5,q,2,4), false,true,-0.25,2.75,1.25,3.25);
Check(dock, new F(0.75,4,0,2,4), true,true,0,2.5,1.25,3.25);
Check(dock, new F(2,3,q,2,4), false,false,0.25,0.25,3.25,3.25);
Check(dock, new F(1,3,Math.Atan2(3,4),2,4), false,true,-0.75,1.25,2.05,2.05);

if (DockEdgeClearance.TryMeasure(null,dock,0,out _) ||
    DockEdgeClearance.TryMeasure(dock,null,0,out _) ||
    DockEdgeClearance.TryMeasure(dock,dock,null,out _) ||
    DockEdgeClearance.TryMeasure(dock,default(F),0,out _) ||
    DockEdgeClearance.TryMeasure(dock,dock,-1,out _) ||
    DockEdgeClearance.TryMeasure(dock,dock,double.NaN,out _) ||
    DockEdgeClearance.TryMeasure(dock,new F(double.PositiveInfinity,0,0,1,1),0,out _) ||
    DockEdgeClearance.TryMeasure(new F(double.MaxValue,0,0,1,1),new F(-double.MaxValue,0,0,1,1),0,out _))
    throw new Exception("Invalid input accepted");
Console.WriteLine("PASS 5 poses, 8 invalid inputs");

static void Check(F d, F t, bool expected, bool direction, double l, double r, double front, double rear)
{
    const double tol = 0.25;
    static string Show(F f) => $"({f.X},{f.Z},{f.Yaw},{f.Width},{f.Length})";
    bool fits = DockEnvelope.Fits(d,t,tol);
    if (!DockEdgeClearance.TryMeasure(d,t,tol,out var m)) throw new Exception();
    Console.WriteLine($"dock={Show(d)} trailer={Show(t)} tol={tol} Fits={fits} newFits={m.Fits} direction={m.DirectionMatches} L/R/F/B={m.Left}/{m.Right}/{m.Front}/{m.Rear}");
    if (fits != expected || m.Fits != fits || m.DirectionMatches != direction ||
        !(Math.Abs(m.Left-l)<1e-12 && Math.Abs(m.Right-r)<1e-12 &&
          Math.Abs(m.Front-front)<1e-12 && Math.Abs(m.Rear-rear)<1e-12)) throw new Exception();
}
