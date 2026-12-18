using System;
using static Game.Gameplay.BilliardPocketStock;
using static Game.Gameplay.CargoFit;

// WORKING_VALUE
int assertions = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failure at {assertions+1}");
    assertions++;
}
foreach (var (s,c,n,k,x,y,a,b) in new[]{
    (10,21,3,3,4,9,0,0), (5,11,4,2,1,3,3,5), (2,16,4,1,0,12,6,0),
    (8,3,4,0,8,3,0,13), (8,16,4,4,0,0,0,0), (8,16,0,0,8,16,0,0)})
{
    Result Run() => Pack("A",new(s,c),new(2,4),n,Feature.Pallets | Feature.Refrigeration);
    var r = Run();
    Check(r.Verdict == Verdict.Compatible);
    Check(r.Packages == k);
    Check(r.Remaining.Equals(new Pockets(x,y)));
    Check(r.MissingSide == a);
    Check(r.MissingCorner == b);
    Check(r.Equals(Run()));
    Console.WriteLine($"{s}/{c} recipe 2/4 limit {n} => {r.Packages} left {r.Remaining.Side}/{r.Remaining.Corner} missing {r.MissingSide}/{r.MissingCorner}");
}
const int max = int.MaxValue;
var large = Pack("B",default,new(max,1),max,Feature.Pallets);
Check(large.MissingSide == 4611686014132420609L);
Check(large.MissingCorner == max);
foreach (Feature? f in new Feature?[]{null,(Feature)8,Feature.None})
{
    var r = Pack("C",new(5,11),new(2,4),4,f);
    Check(r.Verdict == (f == Feature.None ? Verdict.Incompatible : Verdict.Unknown));
    Check(r.Packages == 0);
    Check(r.Remaining.Equals(new Pockets(5,11)));
    Check(r.MissingSide == 0);
    Check(r.MissingCorner == 0);
}
foreach (var (s,c,a,b,n) in new[]{(-1,0,1,1,1),(0,-1,1,1,1),(0,0,0,1,1),(0,0,1,-1,1),(0,0,1,1,-1)})
{
    try { Pack("D",new(s,c),new(a,b),n,Feature.Pallets); Check(false); }
    catch (ArgumentOutOfRangeException) { Check(true); }
}
try { Pack(" ",default,new(1,1),1,Feature.Pallets); Check(false); }
catch (ArgumentException e) { Check(e.GetType()==typeof(ArgumentException)); }
Console.WriteLine($"PASS {assertions} assertions");
