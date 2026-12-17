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
