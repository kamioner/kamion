using System;
using static Game.Gameplay.BilliardFrameNest;
using static Game.Gameplay.CargoFit;

// WORKING_VALUE
int checks = 0;
void Equal(object expected, object actual)
{
    checks++;
    if (!object.Equals(expected, actual))
        throw new Exception($"#{checks}: expected {expected}, got {actual}");
}

foreach (int h in new[] {129,130,149,170,177})
foreach (int n in new[] {1,2,5})
{
    var b = new Batch("A", n, 100, 20);
    var c = new Crate(h, 10, 20);
    var r = Pack(b,c,Feature.Pallets);
    int free = h - 30, k = 0;
    while (k < n && free >= (k == 0 ? 100 : 20))
        free -= k++ == 0 ? 100 : 20;
    Equal(Verdict.Compatible,r.Verdict);
    Equal(k == 0 ? Outcome.NoRoom : k == n ? Outcome.Complete : Outcome.Partial,r.Status);
    Equal(k,r.Loaded);
    Equal(free,r.ClearanceMm);
    Equal(r,Pack(b,c,Feature.Pallets | Feature.Refrigeration));
    Console.WriteLine($"{h} mm, batch {n}: {r.Status}, loaded {r.Loaded}, free {r.ClearanceMm} mm");
}
foreach (Feature? f in new Feature?[] {null,(Feature)8,Feature.None,Feature.LooseBulk})
{
    var r = Pack(default,default,f);
    Equal(f == null || f == (Feature)8 ? Verdict.Unknown : Verdict.Incompatible,r.Verdict);
    Equal(Outcome.Blocked,r.Status);
    Equal(0,r.Loaded);
    Equal(null,r.ClearanceMm);
}
void Invalid(Batch b, Crate c)
{
    var r = Pack(b,c,Feature.Pallets);
    Equal(Outcome.InvalidData,r.Status);
    Equal(0,r.Loaded);
    Equal(null,r.ClearanceMm);
}
const int M = int.MaxValue;
foreach (var b in new Batch[] {new(null,1,1,1),new(" ",1,1,1),new(" A",1,1,1),
    new("A",0,1,1),new("A",1,-1,1),new("A",1,1,0)})
    Invalid(b,new(10,0,0));
foreach (var c in new Crate[] {new(0,0,0),new(10,-1,0),new(10,0,-1),new(M,M,1)})
    Invalid(new("A",1,1,1),c);
foreach (int step in new[] {1,M})
{
    var r = Pack(new("A",M,1,step),new(M,0,0),Feature.Pallets);
    Equal(step == 1 ? M : 1,r.Loaded);
    Equal(step == 1 ? 0 : M-1,r.ClearanceMm);
}
Console.WriteLine($"PASS {checks} assertions");
