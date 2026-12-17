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
