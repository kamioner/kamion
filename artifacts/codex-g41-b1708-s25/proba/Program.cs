using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

var input = new (long From, long To, int Temp)[] {
    (8,12,51), (2,4,18), (0,2,19), (4,8,52), (13,21,55),
    (21,22,50), (22,23,51), (23,24,20), (24,25,19)
};
Console.WriteLine("WORKING_VALUE [20,50] (s,s,0.1 C): " + string.Join(", ", input));
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
    Console.WriteLine($"{f?.ToString() ?? "null"} -> {CargoFit.Check(F.Refrigeration, f).Status}");

static void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}
static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("Invalid data accepted");
}

var copy = input.ToArray();
foreach (F? f in new F?[] { null, F.None, F.Refrigeration })
{
    var result = ChillExcursionRuns.Analyze(f, 20, 50, input);
    Check(result.Status == CargoFit.Check(F.Refrigeration, f).Status);
    Console.WriteLine($"{result.Status}: {result.Runs.Count}");
    if (f != F.Refrigeration)
    {
        Check(result.Runs.Count == 0 && result.Longest == null);
        Check(ChillExcursionRuns.Analyze(f, 50, 20, null).Status == result.Status);
        continue;
    }
    var expected = new[] { ("Below",0,4), ("Above",4,12), ("Above",13,21), ("Above",22,23), ("Below",24,25) };
    Check(result.Runs.Count == expected.Length);
    int i = 0;
    foreach (var run in result.Runs)
    {
        Console.WriteLine($"{run.Direction} [{run.From},{run.To}) {run.DurationSeconds}s");
        Check((run.Direction.ToString(),run.From,run.To) == expected[i++]);
    }
    var best = result.Longest.Value;
    Check(best.From == 4 && best.To == 12 && best.DurationSeconds == 8);
    Console.WriteLine($"Longest [{best.From},{best.To}) {best.DurationSeconds}s");
}
Check(input.SequenceEqual(copy));
const F cold = F.Refrigeration;
Check(ChillExcursionRuns.Analyze(cold, 0, 0, new[] {(0L,1L,0)}).Longest == null);
Check(ChillExcursionRuns.Analyze(cold, 0, 0, Array.Empty<(long,long,int)>()).Runs.Count == 0);
Check(ChillExcursionRuns.Analyze(cold, int.MinValue, 0,
    new[] {(0L,1L,1),(1L,long.MaxValue,int.MaxValue)}).Longest.Value.DurationSeconds == long.MaxValue);
Reject(() => ChillExcursionRuns.Analyze(cold, 0, 0, null));
Reject(() => ChillExcursionRuns.Analyze(cold, 1, 0, input));
Reject(() => ChillExcursionRuns.Analyze(cold, 0, 0, new[] {(0L,2L,0),(1L,3L,1)}));
foreach (var pair in new[] {(-1L,1L),(2L,2L),(3L,1L)})
    Reject(() => ChillExcursionRuns.Analyze(cold, 0, 0, new[] {(pair.Item1,pair.Item2,0)}));
Console.WriteLine("PASS");
