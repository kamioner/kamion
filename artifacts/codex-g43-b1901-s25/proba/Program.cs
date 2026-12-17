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
