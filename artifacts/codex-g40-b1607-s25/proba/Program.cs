using P = Game.Gameplay.PalletBalancePoint;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE floor 1000x800 mm; (x,y,w,l,kg) (0,0,200,100,1) (200,100,400,300,3); mirror x=800,400");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"CargoFit {f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}; no coordinates");

var load = new P.Item[] { new(0,0,200,100,1), new(200,100,400,300,3) };
var copy = (P.Item[])load.Clone();
void Check(string name, F? f, P.Item[] items, P.Status expected,
    (decimal x, decimal y, decimal offset)? point = null, int w = 1000, int l = 800)
{
    var (status, center) = P.Calculate(f, w, l, items);
    if (status != expected || center.HasValue != point.HasValue ||
        (center is P.Point c && (c.Xmm,c.Ymm,c.OffsetMm) != point.Value))
        throw new Exception(name);
    Console.WriteLine($"PASS {name} {status} {point}");
}
const F ok = F.Pallets;
Check("null", null, load, P.Status.Unknown);
Check("None", F.None, load, P.Status.Incompatible);
Check("unknown bits", (F)9, load, P.Status.Unknown);
Check("Pallets", ok, load, P.Status.Calculated, (325,200,-175));
if (!System.Linq.Enumerable.SequenceEqual(load, copy)) throw new Exception("mutation");
Check("mirror", ok, new P.Item[]{new(800,0,200,100,1),new(400,100,400,300,3)}, P.Status.Calculated,(675,200,175));
Check("empty", ok, Array.Empty<P.Item>(), P.Status.Empty);
Check("null list", ok, null, P.Status.Invalid);
Check("floor", ok, load, P.Status.Invalid, w:0);
Check("overlap", ok, new[]{load[0],load[0]}, P.Status.Invalid);
foreach (var bad in new P.Item[]{new(-1,0,1,1,1),new(0,0,1,0,1),new(0,0,1,1,0),new(int.MaxValue,0,1,1,1)})
    Check("bad item", ok, new[]{bad}, P.Status.Invalid);
const int m = int.MaxValue;
Check("edge and large moments", ok | F.Refrigeration, new P.Item[]{new(m-2,m-1,1,1,m),new(m-1,m-1,1,1,m)},
    P.Status.Calculated,(m-1,m-0.5m,m/2m-1),m,m);
