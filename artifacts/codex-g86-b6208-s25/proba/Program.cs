using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.GelatoDoors;

// WORKING_VALUE
const CargoFit.Feature both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
int count = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failure at {count + 1}");
    count++;
}
Report R(string id, long from, long to, Door door = Door.Rear) => new Report(id, door, from, to);
var data = new[]{R("z",1450,1470),R("a",1420,1440,Door.Side),R("b",1435,1442)};
var before = data.ToArray();
var result = Measure(both,1430,1460,data);
Console.WriteLine($"Midnight {result}");
Check(result == (Status.Measured,22,12));
Check(Measure(both,1430,1460,data) == result);
Check(before.SequenceEqual(data));
Check(Measure(both,1430,1460,data.Reverse().ToArray()) == result);
var nested = Measure(both,0,14,new[]{R("a",1,4),R("A",1,8),R("b",2,3,Door.Side),R("c",8,11,Door.Side),R("d",12,13)});
Console.WriteLine($"Nested + touching {nested}");
Check(nested == (Status.Measured,11,10));
var empty = Array.Empty<Report>();
Check(Measure(both,3,5,empty) == (Status.Measured,0,0));
Check(Measure(both,3,5,new[]{R("a",0,3,Door.Side),R("b",5,7)}) == (Status.Measured,0,0));
const long max = long.MaxValue;
Check(Measure(both,0,max,new[]{R("x",0,max-1),R("y",1,max,Door.Side)}) == (Status.Measured,max,max));
Check(Measure(null,0,1,null) == (Status.Unknown,0,0));
Check(Measure((CargoFit.Feature)128,0,1,null) == (Status.Unknown,0,0));
Check(Measure(CargoFit.Feature.Pallets,0,1,null) == (Status.Incompatible,0,0));
Check(Measure(CargoFit.Feature.Refrigeration,0,1,null) == (Status.Incompatible,0,0));
var invalid = (Status.InvalidData,0,0);
Check(Measure(both,0,1,null) == invalid);
Check(Measure(both,-1,1,empty) == invalid);
Check(Measure(both,1,1,empty) == invalid);
Check(Measure(both,2,1,empty) == invalid);
foreach(var bad in new[]{R(null,1,2),R(" ",1,2),R("x",1,2),R("y",1,2,(Door)2),
    R("y",-1,2),R("y",2,2),R("y",2,1)})
    Check(Measure(both,3,5,new[]{R("x",3,4),bad}) == invalid);
int basic = count;
Console.WriteLine($"Cases PASS {basic} assertions");
var intervals = (from i in Enumerable.Range(0,8) from j in Enumerable.Range(i+1,8-i) select (i,j)).ToArray();
foreach(var (s,t) in intervals)
foreach(var (a,b) in intervals)
foreach(var (c,d) in intervals)
{
    int total=0, run=0, longest=0;
    for(int minute=s; minute<t; minute++)
    {
        if ((a<=minute && minute<b) || (c<=minute && minute<d))
        {
            total++;
            longest=Math.Max(longest,++run);
        }
        else run=0;
    }
    Check(Measure(both,s,t,new[]{R("z",a,b),R("a",c,d,Door.Side)}) == (Status.Measured,total,longest));
}
Console.WriteLine($"Minute oracle PASS {count-basic}, total PASS {count}");
