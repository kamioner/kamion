using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using S = Game.Gameplay.ChillPreloadHold.Sample;
using static Game.Gameplay.ChillPreloadHold;

Console.WriteLine("WORKING_VALUE band=[20,40] tenths C, required=10s, check=10s");
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
{
    Verify(f, 5, 0, new S(0,20), new S(5,40));
    Verify(f, 5, 10, new S(0,20), new S(5,40), new S(10,30));
    Verify(f, 6, 4, new S(0,20), new S(5,41), new S(6,40));
    Verify(f, 10, 0, new S(0,20));
}
Verify(F.Refrigeration, 5, 4, new S(6,20), new S(0,40), new S(11,41));
Verify(F.Refrigeration, 11, 0, new S(0,20), new S(10,19));
Verify(F.Refrigeration, 1, 0);
var edge = Check(F.Refrigeration, new[]{new S(0,-2),new S(long.MaxValue,-2)},
    -2,-2,long.MaxValue,long.MaxValue,0);
if (!edge.CanLoad || edge.ContinuousSeconds != long.MaxValue || edge.RemainingSeconds != 0)
    throw new Exception("overflow");
if (Check(F.Refrigeration, Array.Empty<S>(),0,0,0,1,0).CanLoad) throw new Exception();
Reject(null);
Reject(new[]{new S(0,20),new S(0,40)});
Reject(new[]{new S(-1,20)});
Reject(Array.Empty<S>(),41);
Reject(Array.Empty<S>(),time:-1);
Reject(Array.Empty<S>(),ttl:0);
Reject(Array.Empty<S>(),hold:-1);
Console.WriteLine("PASS including invalid inputs, zero hold and long.MaxValue");

static void Reject(S[] samples, int min=20, long time=10, long ttl=5, long hold=10)
{
    try { Check(F.Refrigeration,samples,min,40,time,ttl,hold); }
    catch (ArgumentException) { return; }
    throw new Exception("accepted invalid input");
}

static void Verify(F? f, long ttl, long seconds, params S[] samples)
{
    var copy = (S[])samples.Clone();
    var r = Check(f,samples,20,40,10,ttl,10);
    Console.WriteLine($"{f?.ToString() ?? "null"} {string.Join(" ",Array.ConvertAll(samples,s=>$"{s.Second}:{s.TenthsC}"))} ttl={ttl} => {r}");
    var status = f == null ? V.Unknown : f == F.None ? V.Incompatible : V.Compatible;
    bool ok = status == V.Compatible;
    if (r.Status != status || r.CanLoad != (ok && seconds >= 10) ||
        r.ContinuousSeconds != (ok ? seconds : (long?)null) ||
        r.RemainingSeconds != (ok ? 10-seconds : (long?)null)) throw new Exception();
    for (int i=0;i<samples.Length;i++)
        if (!samples[i].Equals(copy[i])) throw new Exception("mutation");
}
