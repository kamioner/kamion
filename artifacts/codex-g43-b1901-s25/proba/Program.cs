using Game.Gameplay;
using System;
using System.Linq;

// WORKING_VALUE
var opening = new (string Owner, string Type, long Balance)[] { ("B","X",1), ("A","X",4) };
var moves = new (string Owner, string Type, long Second, bool IsReturn, long Count)[] {
    ("A","X",11,true,5), ("B","X",10,true,3), ("A","X",9,false,1)
};
const long now = 10;
long baseline = opening.Sum(x => x.Balance)
    + moves.Where(x => x.Second <= now).Sum(x => x.IsReturn ? -x.Count : x.Count);
Console.WriteLine($"WORKING_VALUE opening={string.Join(", ",opening)} moves={string.Join(", ",moves)} now={now} pooled={baseline}");
if (baseline != 3) throw new Exception();

foreach (CargoFit.Feature? feature in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
{
    var result = CrateOwnerBalance.Calculate(feature, now, opening, moves);
    Console.WriteLine($"{feature?.ToString() ?? "null"} {result.Status} {string.Join(", ",result.Rows)}".TrimEnd());
    var expected = feature == null ? CargoFit.Verdict.Unknown :
        feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Compatible;
    if (result.Status != expected) throw new Exception("gate");
    if (expected == CargoFit.Verdict.Compatible)
    {
        if (!result.Rows.SequenceEqual(new[] { ("A","X",5L,0L), ("B","X",0L,2L) })) throw new Exception("groups");
    }
    else if (result.Rows.Count != 0) throw new Exception("blocked");
}
const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
var sorted = CrateOwnerBalance.Calculate(pallets, 0, new[] { ("a","X",-2L), ("A","x",1L) },
    new[] { ("A","X",0L,true,1L), ("a","X",0L,false,2L) });
if (!sorted.Rows.SequenceEqual(new[] { ("A","X",0L,1L), ("A","x",1L,0L), ("a","X",0L,0L) })
    || opening[0].Owner != "B" || moves[0].Second != 11) throw new Exception("order");
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}
var max = new[] { ("A","X",long.MaxValue) };
var issue = ("A","X",0L,false,1L);
var back = ("A","X",0L,true,1L);
Reject<OverflowException>(() => CrateOwnerBalance.Calculate(pallets,0,max,new[] { issue }));
Reject<OverflowException>(() => CrateOwnerBalance.Calculate(pallets,0,new[] { ("A","X",-long.MaxValue) },new[] { back }));
if (CrateOwnerBalance.Calculate(pallets,0,max,new[] { issue,back }).Rows[0].Debt != long.MaxValue)
    throw new Exception("magnitude");
Reject<ArgumentException>(() => CrateOwnerBalance.Calculate(pallets,0,new[] { max[0],max[0] },moves));
Reject<ArgumentException>(() => CrateOwnerBalance.Calculate(pallets,0,new[] { (" ","X",1L) },moves));
Reject<ArgumentOutOfRangeException>(() => CrateOwnerBalance.Calculate(pallets,-1,max,moves));
Reject<ArgumentOutOfRangeException>(() => CrateOwnerBalance.Calculate(pallets,0,max,new[] { ("A","X",0L,false,0L) }));
Reject<ArgumentOutOfRangeException>(() => CrateOwnerBalance.Calculate(pallets,0,max,new[] { ("A","X",-1L,true,1L) }));
Console.WriteLine("PASS order, unchanged inputs, invalid data, overflow");
