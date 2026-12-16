using System.Linq;
using P = Game.Gameplay.PalletOverlapPairs.Pallet;
using V = Game.Gameplay.CargoFit.Verdict;
using Model = Game.Gameplay.PalletOverlapPairs;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var input = new[] { ("C", 0,0,10,10), ("A", 2,3,4,5), ("B", 5,6,5,4),
                    ("D", 10,10,2,2), ("E", 10,0,2,10) };
Console.WriteLine("WORKING_VALUE (ID,x,y,width,depth) mm: " + string.Join(" ", input));
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");

void Assert(bool ok) { if (!ok) throw new Exception("FAIL"); }
var layer = input.Select(p => new P(p.Item1,p.Item2,p.Item3,p.Item4,p.Item5)).ToArray();
var copy = layer.ToArray();
foreach (var (f, expected) in new (F?,V)[] { (null,V.Unknown),(F.None,V.Incompatible),(F.Pallets,V.Compatible) })
{
    var result = Model.Check(f, layer, 12, 12);
    var pairs = result.Pairs.Select(p => (p.FirstId,p.SecondId,p.AreaMm2)).ToArray();
    Console.WriteLine($"Model {result.Status}: {pairs.Length} {string.Join(" ", pairs)}");
    Assert(result.Status == expected && layer.SequenceEqual(copy));
    if (expected != V.Compatible)
    {
        Assert(pairs.Length == 0 && Model.Check(f,null,0,0).Status == expected);
        continue;
    }
    Assert(pairs.SequenceEqual(new[] { ("A","B",2L), ("A","C",20L), ("B","C",20L) }));
    Assert(Model.Check(f,copy.Reverse().ToArray(),12,12).Pairs.SequenceEqual(result.Pairs));
}
const int m = int.MaxValue;
Assert(Model.Check(F.Pallets,new[]{new P("a",0,0,m,m),new P("b",0,0,m,m)},m,m)
    .Pairs.Single().AreaMm2 == (long)m*m);
void Invalid(P[] items, int width = 12)
{
    try { Model.Check(F.Pallets,items,width,12); }
    catch (ArgumentException) { return; }
    throw new Exception("Accepted invalid input");
}
Invalid(null);
Invalid(layer,0);
Invalid(new[]{layer[0],layer[0]});
Invalid(new[]{new P(" ",0,0,1,1)});
Invalid(new[]{new P("A",-1,0,1,1)});
Invalid(new[]{new P("A",0,0,0,1)});
Invalid(new[]{new P("A",m,0,1,1)},m);
Assert(Model.Check(F.Pallets,Array.Empty<P>(),12,12).Pairs.Count == 0);
Console.WriteLine("PASS");
