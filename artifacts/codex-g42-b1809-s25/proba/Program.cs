using System;
using System.Linq;
using static Game.Gameplay.BulkScalePair;
using S = Game.Gameplay.BulkScalePair.Status;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE gross Z/K@100=20000 kg, limit 10 s");
foreach (var c in new (string Name, F? Feature, string Tares)[] {
    ("selection", F.LooseBulk, "Z/K@95=8000,Z/k@99=9000,z/K@98=9000,Z/K@92=8100,Z/K@100=9000,Z/K@101=9000"),
    ("foreign", F.LooseBulk, "Z/X@99=9000"),
    ("boundary", F.LooseBulk, "Z/K@90=8500"),
    ("expired", F.LooseBulk, "Z/K@89=8500"),
    ("tie", F.LooseBulk, "Z/K@99=8000,Z/K@99=8100"),
    ("negative", F.LooseBulk, "Z/K@98=8000,Z/K@99=20001"),
    ("unknown", null, "Z/K@95=8000"),
    ("none", F.None, "Z/K@95=8000")
})
{
    Console.Write($"{c.Name} {c.Feature?.ToString() ?? "null"} {c.Tares} => ");
    var tares = c.Tares.Split(',').Select(s => {
        var fields = s.Split('/', '@', '=');
        return new Ticket(fields[0], fields[1], long.Parse(fields[2]), long.Parse(fields[3]));
    }).ToArray();
    (S, long?, long?, long?) expected = c.Name switch {
        "selection" => (S.Matched, 95, 8000, 12000),
        "boundary" => (S.Matched, 90, 8500, 11500),
        "foreign" or "expired" => (S.NoTare, null, null, null),
        "tie" => (S.Ambiguous, null, null, null),
        "negative" => (S.NegativeNet, 99, 20001, null),
        "unknown" => (S.Unknown, null, null, null),
        "none" => (S.Incompatible, null, null, null),
        _ => throw new Exception()
    };
    foreach (var input in new[] { tares, tares.Reverse().ToArray() })
    {
        var copy = input.ToArray();
        var r = Match(c.Feature, new Ticket("Z","K",100,20000), input, 10);
        if ((r.State, r.Tare?.Seconds, r.Tare?.Kg, r.NetKg) != expected || !input.SequenceEqual(copy))
            throw new Exception(c.Name);
    }
    Console.WriteLine($"PASS (state, time, tare kg, net kg) {expected} both orders");
}

var gross = new Ticket("Z","K",100,20000);
var old = new Ticket("Z","K",91,8000);
var equal = new Ticket("Z","K",99,20000);
var max = new Ticket("Z","K",long.MaxValue,long.MaxValue);
var first = new Ticket("Z","K",0,1);
if (Match(F.LooseBulk, gross, new[]{old,old,equal},10).NetKg != 0 ||
    Match(F.LooseBulk, max, new[]{first},long.MaxValue).NetKg != long.MaxValue-1 ||
    Match(F.LooseBulk, gross, new[]{old},0).State != S.NoTare ||
    Match(F.LooseBulk, gross, new[]{old},-1).State != S.InvalidInput ||
    Match(F.LooseBulk, gross, null,10).State != S.InvalidInput ||
    Match(F.LooseBulk, default, new[]{old},10).State != S.InvalidInput ||
    Match(null, default, null,-1).State != S.Unknown ||
    Match(F.None, default, null,-1).State != S.Incompatible)
    throw new Exception("limits or validation");
foreach (var bad in new[]{new Ticket(" ","K",91,1),new Ticket("Z",null,91,1),
                          new Ticket("Z","K",-1,1),new Ticket("Z","K",91,0)})
    if (Match(F.LooseBulk, gross, new[]{old,bad},10).State != S.InvalidInput)
        throw new Exception("bad ticket");
Console.WriteLine("PASS limits, older tie, zero net, invalid input and declaration precedence");
