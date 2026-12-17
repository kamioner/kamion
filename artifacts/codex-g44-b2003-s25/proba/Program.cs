using System;
using System.Linq;
using Game.Gameplay;
using static Game.Gameplay.CargoFit;
using I = Game.Gameplay.ReceiptCartonRange.Interval;

var plan = new I(10,20);
var input = new[] { new I(15,19), new I(8,12), new I(12,14), new I(22,23) };
var copy = input.ToArray();
Console.WriteLine("WORKING_VALUE plan [10,20], odbior [15,19] [8,12] [12,14] [22,23]");
Verify(null, Verdict.Unknown, null, default, "", "");
Verify(Feature.None, Verdict.Incompatible, null, default, "", "");
Verify(Feature.Pallets, Verdict.Compatible, input, plan, "[20,20]", "[8,9] [22,23]");
if (!input.SequenceEqual(copy)) throw new Exception("Mutation");
Verify(null, Verdict.Unknown, input, plan, "", "");
Verify(Feature.None, Verdict.Incompatible, input, plan, "", "");
Verify(Feature.Pallets, Verdict.Compatible, Array.Empty<I>(), plan, "[10,20]", "");
Verify(Feature.Pallets, Verdict.Compatible, new[] {new I(13,15),new I(17,17)}, plan, "[10,12] [16,16] [18,20]", "");
const long max = long.MaxValue;
Verify(Feature.Pallets, Verdict.Compatible, new[] {new I(0,max),new I(max,max)}, plan, "", $"[0,9] [21,{max}]");
Verify(Feature.Pallets, Verdict.Compatible, new[] {new I(0,max-1)}, new I(0,max), $"[{max},{max}]", "");
Reject<ArgumentNullException>(plan, null);
Reject<ArgumentOutOfRangeException>(new I(1,0), input);
Reject<ArgumentOutOfRangeException>(plan, new[] {new I(-1,1)});
Console.WriteLine("PASS");

static void Reject<T>(I plan, I[] input) where T : Exception
{
    try { ReceiptCartonRange.Check(Feature.Pallets, plan, input); }
    catch (T) { return; }
    throw new Exception(typeof(T).Name);
}

static void Verify(Feature? declared, Verdict expected, I[] input, I plan, string gaps, string extra)
{
    var result = ReceiptCartonRange.Check(declared, plan, input);
    static string Format(System.Collections.Generic.IEnumerable<I> items) =>
        string.Join(" ", items.Select(x => $"[{x.First},{x.Last}]"));
    var missing = Format(result.Missing);
    var outside = Format(result.OutsidePlan);
    Console.WriteLine($"{declared?.ToString() ?? "null"} plan [{plan.First},{plan.Last}] odbior { (input == null ? "null" : Format(input)) } => {result.Status} braki ({missing}) poza ({outside})");
    if (result.Status != expected || missing != gaps || outside != extra) throw new Exception("Mismatch");
}
