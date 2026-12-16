using System;
using Game.Gameplay;
using F = Game.Gameplay.DockEnvelope.Footprint;
using R = Game.Gameplay.DockCenterCorrection.Result;

Console.WriteLine("WORKING_VALUE (X,Z,yaw,width,length) m/rad");
F dock = new F(0,0,0,4,10);
Check(dock, new F(3,-4,0,2,6), 0, R.Move, -2, 2);
Check(dock, new F(0,0,0,5,6), 0, R.NoSpace);
Check(dock, new F(0,0,Math.PI/2,2,6), 0, R.WrongDirection);
Check(dock, new F(1.25,2.25,0,2,6), .25, R.AlreadyFits);
Check(dock, new F(-2,0,0,4.5,6), .25, R.Move, 2);
Check(dock, new F(1,0,.2,2,6), 0, R.Move, 1-Math.Cos(.2)-3*Math.Sin(.2));
Check(new F(100,200,.7,4,10), new F(104,205,.7,2,6), 0, R.Move,
    0, 2-4*Math.Sin(.7)-5*Math.Cos(.7));
Check(dock, new F(0,0,.6,2,6), 0, R.NoSpace);
Check(dock, null, 0, R.MissingInput);
Check(dock, dock, null, R.MissingInput);
Check(dock, dock, -1, R.InvalidInput);
Check(dock, new F(double.NaN,0,0,2,6), 0, R.InvalidInput);
Check(dock, default(F), 0, R.InvalidInput);
Console.WriteLine("PASS");

static string Show(F? value) => value is F f
    ? FormattableString.Invariant($"({f.X},{f.Z},{f.Yaw},{f.Width},{f.Length})") : "null";

static void Check(F? dock, F? trailer, double? tolerance, R expected, double x = 0, double z = 0)
{
    var result = DockCenterCorrection.Evaluate(dock, trailer, tolerance, out var shift);
    var d = dock.GetValueOrDefault();
    var t = trailer.GetValueOrDefault();
    var tol = tolerance.GetValueOrDefault();
    string before = dock.HasValue && trailer.HasValue && tolerance.HasValue
        ? DockEnvelope.Fits(d,t,tol).ToString() : "n/a";
    Console.Write(FormattableString.Invariant($"{Show(dock)} {Show(trailer)} tol={tolerance} Fits={before} => {result}"));
    if (result != expected || shift.HasValue != (expected == R.Move || expected == R.AlreadyFits))
        throw new Exception($"Expected {expected}");
    if (shift.HasValue)
    {
        var (mx,mz) = shift.Value;
        double c = Math.Cos(d.Yaw), s = Math.Sin(d.Yaw);
        var moved = new F(t.X+(c*mx+s*mz), t.Z+(c*mz-s*mx), t.Yaw,t.Width,t.Length);
        bool fits = DockEnvelope.Fits(d,moved,tol);
        Console.Write(FormattableString.Invariant($" ({mx},{mz}) Fits={fits}"));
        if (!fits || !(Math.Abs(mx-x) <= 1e-12 && Math.Abs(mz-z) <= 1e-12))
            throw new Exception("Invalid correction");
    }
    Console.WriteLine();
}
