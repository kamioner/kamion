using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.BulkLotChoice;
using static Game.Gameplay.CargoFit;

var trap = new Lot[] { new("C",5,6), new("A",6,5), new("B",5,4) };
var tie = new Lot[] { new("a",10,9), new("Z",4,4), new("b",6,6) };
void CheckResult(Result r, Verdict status, string ids, long kg, long liters, bool proven)
{
    Console.WriteLine($"{r.Status} [{string.Join(",",r.Ids)}] {r.Kg} kg {r.Liters} l nodes={r.NodesVisited} proven={r.OptimalityProven}");
    if (r.Status != status || string.Join(",",r.Ids) != ids || r.Kg != kg ||
        r.Liters != liters || r.OptimalityProven != proven) throw new Exception();
}
const Feature bulk = Feature.LooseBulk;
CheckResult(Choose(bulk,trap,10,10,100),Verdict.Compatible,"B,C",10,10,true);
CheckResult(Choose(bulk,tie,10,10,100),Verdict.Compatible,"Z,b",10,10,true);
CheckResult(Choose(bulk,trap,10,10,2),Verdict.Compatible,"A",6,5,false);
CheckResult(Choose(null,trap,10,10,100),Verdict.Unknown,"",0,0,false);
CheckResult(Choose(Feature.None,trap,10,10,100),Verdict.Incompatible,"",0,0,false);
if (trap[0].Id != "C" || Choose(bulk,trap,10,10,2).NodesVisited != 2) throw new Exception();
CheckResult(Choose(bulk,trap,10,10,0),Verdict.Compatible,"",0,0,false);
CheckResult(Choose(bulk,trap,10,4,100),Verdict.Compatible,"B",5,4,true);
const long m = long.MaxValue;
CheckResult(Choose(bulk,new Lot[]{new("A",1,1),new("B",m,m)},m,m,10),Verdict.Compatible,"B",m,m,true);
void Invalid(Action a)
{
    try { a(); } catch (ArgumentException) { return; }
    throw new Exception("Expected rejection");
}
Invalid(()=>Choose(bulk,null,1,1,1));
Invalid(()=>Choose(bulk,trap,-1,1,1));
Invalid(()=>Choose(bulk,trap,1,-1,1));
Invalid(()=>Choose(bulk,trap,1,1,-1));
Invalid(()=>Choose(bulk,new[]{trap[0],trap[0]},10,10,100));
foreach(var lot in new Lot[]{new(" ",1,1),new("A",0,1),new("B",1,-1)})
    Invalid(()=>Choose(bulk,new[]{lot},10,10,100));

var random = new Random(1803);
for(int test=0; test<500; test++)
{
    var lots = Enumerable.Range(0,8).Select(i=>new Lot(((char)('H'-i)).ToString(),random.Next(1,10),random.Next(1,10))).ToArray();
    int k=random.Next(30), l=random.Next(30);
    var expected = Enumerable.Range(0,256)
        .Select(mask=>lots.Where((_,i)=>(mask & (1<<i))!=0).Reverse().ToArray())
        .Select(s=>new {kg=s.Sum(x=>x.Kg), liters=s.Sum(x=>x.Liters), ids=string.Concat(s.Select(x=>x.Id))})
        .Where(s=>s.kg<=k && s.liters<=l)
        .OrderByDescending(s=>s.kg).ThenBy(s=>s.ids,StringComparer.Ordinal).First();
    var r=Choose(bulk,lots,k,l,256);
    if(!r.OptimalityProven || r.Kg!=expected.kg || r.Liters!=expected.liters ||
        string.Concat(r.Ids)!=expected.ids) throw new Exception($"case {test}");
}
Console.WriteLine("PASS validation, 500 exhaustive comparisons (WORKING_VALUE)");
