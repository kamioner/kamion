using static Game.Gameplay.ReceiptDecisionTrail;
using Kind = Game.Gameplay.ReceiptDecisionTrail.Action;
using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var inputs = new[] { "2,A,Accept,10", "3,A,Reopen,70;1,A,Open,10;2,A,Dismiss,30" };
foreach (var input in inputs)
foreach (F? declared in new F?[] { null, F.None, F.Pallets })
{
    var fit = CargoFit.Check(F.Pallets, declared).Status;

    var entries = Array.ConvertAll(input.Split(';'), row =>
    {
        var f = row.Split(',');
        return new Entry(long.Parse(f[0]), f[1], Enum.Parse<Kind>(f[2]), long.Parse(f[3]));
    });
    var result = Evaluate(declared, entries, 100, false, true);
    var expected = declared == null ? Status.Unknown : declared == F.None ? Status.Incompatible :
        input == inputs[0] ? Status.InvalidTransition : Status.Complete;
    Check(result.Outcome == expected && result.Pending.Count == (expected == Status.Complete ? 1 : 0));
    if (expected == Status.InvalidTransition)
        Check(result.Error?.Number == 2 && result.Previous == State.Unseen);
    if (expected == Status.Complete)
        Check(result.Pending[0] == ("A", 30L) && entries[0].Number == 3 &&
            Evaluate(declared, entries, 100, false, false).Outcome == Status.InvalidTransition);
    Console.WriteLine($"WORKING_VALUE now=100 {input} {declared?.ToString() ?? "null"} => {fit} => {result.Outcome} error={result.Error?.Number} pending={string.Join(",", result.Pending)}");
}

var open = new Entry(1, "a", Kind.Open, 0);
Result Run(params Entry[] rows) => Evaluate(F.Pallets, rows, long.MaxValue, false, true);
var sorted = Run(open, new Entry(long.MaxValue, "A", Kind.Open, long.MaxValue));
Check(sorted.Pending[0] == ("A", 0L) && sorted.Pending[1] == ("a", long.MaxValue));
Check(Run(open, open).Outcome == Status.InvalidInput);
Check(Run(open, new Entry(2,"A",(Kind)(-1),0)).Outcome == Status.InvalidInput);
Check(Run(new Entry(5,"A",Kind.Accept,5), new Entry(2,"a",Kind.Dismiss,2)).Error?.Number == 2);
Check(Run(open, new Entry(2,"a",Kind.Accept,0)).Pending.Count == 0);
Console.WriteLine("PASS");

static void Check(bool ok)
{
    if (!ok) throw new Exception("B2014 assertion failed");
}
