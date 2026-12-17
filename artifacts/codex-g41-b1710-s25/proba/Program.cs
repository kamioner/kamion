using System;
using System.Linq;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ChillDoorBudget;
long[] expected = {20,25,30};
int index = 0;

// WORKING_VALUE: postój [10,40), limit 25 s. Baza sumuje osobno po przycięciu.
var cases = new (long From, long To)[][] {
    new[] {(20L,25L),(5L,30L)},
    new[] {(20L,35L),(10L,20L)},
    new[] {(0L,50L),(15L,20L)}
};
foreach (var periods in cases)
{
    long sum = 0;
    foreach (var p in periods)
        sum += Math.Max(0, Math.Min(40,p.To) - Math.Max(10,p.From));
    Console.WriteLine($"{string.Join(", ", periods)} baza={sum} saldo={25-sum}");
    var copy = periods.ToArray();
    var result = Calculate(Feature.Refrigeration,10,40,25,periods);
    var b = result.Time.Value;
    long seconds = expected[index++];
    if (result.Status != Verdict.Compatible || !copy.SequenceEqual(periods) ||
        b.OpenSeconds != seconds || b.RemainingSeconds != Math.Max(0,25-seconds) ||
        b.ExcessSeconds != Math.Max(0,seconds-25)) throw new Exception();
    Console.WriteLine($"open={b.OpenSeconds} remaining={b.RemainingSeconds} excess={b.ExcessSeconds}");
}
const Feature cold = Feature.Refrigeration;
foreach (var (declared, verdict) in new (Feature?, Verdict)[] {
    (null,Verdict.Unknown), (Feature.None,Verdict.Incompatible), ((Feature)8,Verdict.Unknown)})
{
    var r = Calculate(declared,-1,0,-1,null);
    if (r.Status != verdict || r.Time.HasValue) throw new Exception();
    Console.WriteLine($"{declared?.ToString() ?? "null"} => {r.Status}, no time");
}
const long max = long.MaxValue;
var full = Calculate(cold,0,max,0,new[]{(0L,max),(1L,max)}).Time.Value;
if (full.ExcessSeconds != max || full.OpenSeconds != max) throw new Exception();
void Reject(Action action)
{
    try { action(); } catch (ArgumentException) { return; }
    throw new Exception("Invalid input accepted");
}
Reject(()=>Calculate(cold,0,1,0,null));
Reject(()=>Calculate(cold,-1,1,0,cases[0]));
Reject(()=>Calculate(cold,2,1,0,cases[0]));
Reject(()=>Calculate(cold,0,1,-1,cases[0]));
Reject(()=>Calculate(cold,0,1,0,new[]{(3L,2L)}));
Reject(()=>Calculate(cold,0,1,0,new[]{(long.MinValue,max)}));
int count = 0;
var ranges = from start in Enumerable.Range(0,9)
             from end in Enumerable.Range(start,9-start)
             select ((long)start,(long)end);
foreach (var a in ranges)
foreach (var b in ranges)
{
    var pair = new[]{a,b};
    var actual = Calculate(cold | Feature.Pallets,2,6,2,pair).Time.Value;
    int seconds = Enumerable.Range(2,4).Count(s=>pair.Any(p=>p.Item1<=s && s<p.Item2));
    if (actual.OpenSeconds != seconds) throw new Exception();
    count++;
}
Console.WriteLine($"PASS long.MaxValue, validation, {count} ordered pairs (WORKING_VALUE)");
