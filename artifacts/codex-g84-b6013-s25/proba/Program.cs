using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.BilliardSwapLedger;

// WORKING_VALUE
int count = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failed #{count + 1}");
    count++;
}
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T e) { Check(e.GetType() == typeof(T)); return; }
    throw new Exception("Expected " + typeof(T));
}
const CargoFit.Feature pal = CargoFit.Feature.Pallets;
var s = new Spec("M","I",25);
var q = new[] { new Claim("Z",s), new Claim("A",s) };
var one = new[] { new Plate("P",s,true) };
var stock = new[] { new Plate("a",s,true), new Plate("0",s,false),
    new Plate("1",new Spec("m","I",25),true), new Plate("2",new Spec("M","i",25),true),
    new Plate("3",new Spec("M","I",26),true), new Plate("B",s,true) };
var full = Allocate(pal | CargoFit.Feature.Refrigeration,q,stock);
Check(full.Verdict == CargoFit.Verdict.Compatible);
Check(full.Assignments.SequenceEqual(new[]{("Z","B"),("A","a")}));
Check(!full.Waiting.Any());
Console.WriteLine("6 plates: " + string.Join(", ",full.Assignments));
var first = Allocate(pal,q,one);
var again = Allocate(pal,q,one);
Check(first.Assignments.SequenceEqual(new[]{("Z","P")}));
Check(first.Waiting.SequenceEqual(new[]{"A"}));
Check(first.Assignments.SequenceEqual(again.Assignments));
Check(first.Waiting.SequenceEqual(again.Waiting));
Check(q.SequenceEqual(new[]{new Claim("Z",s),new Claim("A",s)}));
Check(one.SequenceEqual(new[]{new Plate("P",s,true)}));
Console.WriteLine($"1 plate: {first.Assignments.Single()}, waiting {first.Waiting.Single()}");
var x = new Spec("X","I",25);
var later = Allocate(pal,new[]{q[0],new Claim("K",x),q[1]},new[]{new Plate("P",x,true)});
Check(later.Waiting.SequenceEqual(new[]{"Z","A"}));
Check(later.Assignments.SequenceEqual(new[]{("K","P")}));
foreach (var flag in new CargoFit.Feature?[]{null,(CargoFit.Feature)9,CargoFit.Feature.None})
{
    var blocked = Allocate(flag,null,null);
    Check(blocked.Verdict == (flag == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
    Check(!blocked.Assignments.Any());
    Check(!blocked.Waiting.Any());
    Console.WriteLine($"{flag?.ToString() ?? "null"}: {blocked.Verdict}");
}
var empty = Array.Empty<Plate>();
Reject<ArgumentNullException>(()=>Allocate(pal,null,empty));
Reject<ArgumentNullException>(()=>Allocate(pal,q,null));
Reject<ArgumentException>(()=>Allocate(pal,new[]{q[0],q[0]},empty));
Reject<ArgumentException>(()=>Allocate(pal,q,new[]{one[0],new Plate("P",s,false)}));
Reject<ArgumentException>(()=>Allocate(pal,new[]{new Claim(" ",s)},empty));
Reject<ArgumentException>(()=>Allocate(pal,q,new Plate[1]));
Reject<ArgumentException>(()=>Allocate(pal,new[]{new Claim("Q",default)},empty));
Reject<ArgumentException>(()=>Allocate(pal,q,new[]{new Plate("P",new Spec("M","",25),false)}));
foreach (int mm in new[]{int.MinValue,0})
    Reject<ArgumentOutOfRangeException>(()=>Allocate(pal,q,new[]{new Plate("P",new Spec("M","I",mm),true)}));
var max = new Spec("M","I",int.MaxValue);
Check(Allocate(pal,new[]{new Claim("Q",max)},new[]{new Plate("P",max,true)}).Assignments.Single()==("Q","P"));
Console.WriteLine($"PASS {count} assertions");
