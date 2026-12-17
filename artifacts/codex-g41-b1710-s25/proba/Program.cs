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
