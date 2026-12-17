using System.Collections.Generic;
using Game.Gameplay;
using static Game.Gameplay.CrateReceiptReplay;
using System;
using System.Linq;

// WORKING_VALUE, sekundy [0,10), X 20 gr, Y 30 gr, limit 100 szt.
var input = new[] {
    ("A", "7", 0, new[]{("X",1L),("Y",2L),("X",2L)}),
    ("A", "7", 1, new[]{("Y",2L),("X",3L)}),
    ("B", "7", 2, new[]{("X",4L)}),
    ("A", "7", 9, new[]{("X",4L),("Y",1L)})
};
foreach (int n in new[]{3,4})
{
    var rows = input.Take(n).SelectMany(r=>r.Item4);
    long x = rows.Where(r=>r.Item1=="X").Sum(r=>r.Item2);
    long y = rows.Where(r=>r.Item1=="Y").Sum(r=>r.Item2);
    Console.WriteLine($"WORKING_VALUE baza n={n} X={x} Y={y} gr={20*x+30*y}");
}

var prices = new Dictionary<string,long>{{"X",20},{"Y",30}};
var all = input.Select(r=>new Receipt(r.Item1,r.Item2,r.Item3,r.Item4)).ToArray();
Result Run(Receipt[] data, long limit=100) => Evaluate(CargoFit.Feature.Pallets,data,0,10,limit,prices);
void Check(bool ok) { if (!ok) throw new Exception("Assertion failed"); }
void Throws<T>(Action action) where T:Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
foreach (var feature in new CargoFit.Feature?[]{null,CargoFit.Feature.None,CargoFit.Feature.Pallets})
{
    var r = Evaluate(feature,all,0,10,100,prices);
    Check(r.Status == (feature==null ? CargoFit.Verdict.Unknown : feature==0 ?
        CargoFit.Verdict.Incompatible : CargoFit.Verdict.Compatible));
    if (feature!=CargoFit.Feature.Pallets) Check(r.Totals.Count==0 && r.Grosze==0 && r.Conflicts.Count==0);
    Console.WriteLine($"{feature?.ToString() ?? "null"} {r.Status} gr={r.Grosze}");
}
foreach (int n in new[]{3,4})
{
    var data=all.Take(n).ToArray();
    foreach (var order in new[]{data,data.Reverse().ToArray()})
    {
        var r=Run(order,n==3?9:4);
        Check(r.Accepted==(n==3?2:1) && r.Grosze==(n==3?200:80));
        Check(r.Totals.SequenceEqual(n==3?new[]{("X",7L),("Y",2L)}:new[]{("X",4L)}));
        Check(n==3?r.Conflicts.Count==0:r.Conflicts.SequenceEqual(new[]{("A","7")}));
        Console.WriteLine($"WORKING_VALUE po n={n} {string.Join(",",r.Totals)} gr={r.Grosze} konflikty={string.Join(",",r.Conflicts)}");
    }
}
Receipt One(long count,string type="X") => new Receipt("A","7",0,(type,count));
Check(Run(new[]{One(1),new Receipt("a","7",0,("X",1)),new Receipt("A","7",10,("X",3))}).Accepted==2);
Check(input[0].Item4[1]==("Y",2L));
Throws<ArgumentException>(()=>Run(new[]{One(0)}));
Throws<ArgumentException>(()=>Run(new[]{One(1,"x")}));
Throws<ArgumentOutOfRangeException>(()=>Run(all,3));
Throws<OverflowException>(()=>Run(new[]{One(long.MaxValue)},long.MaxValue));
Throws<OverflowException>(()=>Run(new[]{new Receipt("A","7",0,("X",long.MaxValue),("X",1))}));
Console.WriteLine("PASS");
