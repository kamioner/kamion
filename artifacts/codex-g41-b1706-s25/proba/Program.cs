using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillSensorSpread;

static void Check(bool ok)
{
    if (!ok) throw new Exception("B-1706 failed");
}

Console.WriteLine("WORKING_VALUE | jedna komora, t=10 s | tolerancja=5 | 0.1 C");
foreach (F? declared in new F?[] { null, F.None, F.Refrigeration })
foreach (var input in new[] { "A=-2", "A=-2 A=3", "B=3 A=-2", "z=4 b=-2 A=-2 Z=4" })
{
    var status = CargoFit.Check(F.Refrigeration, declared).Status;
    var rows = input.Split(' ').Select(s => new Reading(s[..1], int.Parse(s[2..]))).ToArray();
    var copy = rows.ToArray();
    var result = Evaluate(declared, 10, 5, rows);
    var expected = declared == null ? Status.Unknown : declared == F.None ? Status.Incompatible :
        rows.Length == 1 ? Status.InsufficientSensors : input == "A=-2 A=3" ? Status.InvalidInput : Status.Measured;
    Check(result.State == expected && result.Value.HasValue == (expected == Status.Measured));
    Check(rows.SequenceEqual(copy));
    Console.Write($"{declared?.ToString() ?? "null"} | {input} | CargoFit={status} | {result.State}");
    if (result.Value is Measurement m)
    {
        bool tie = rows.Length == 4;
        Check(m.Coldest.Id == "A" && m.Warmest.Id == (tie ? "Z" : "B"));
        Check(m.SpreadTenthsC == (tie ? 6 : 5) && m.ExcessTenthsC == (tie ? 1 : 0) && m.ExceedsTolerance == tie);
        Check(result.Equals(Evaluate(declared, 10, 5, rows.Reverse().ToArray())));
        Console.Write($" | {m.Coldest.Id}/{m.Warmest.Id} spread={m.SpreadTenthsC} excess={m.ExcessTenthsC}");
    }
    Console.WriteLine();
}
const F f = F.Refrigeration;
Reading[] pair = [new("a", int.MinValue), new("A", int.MaxValue)];
var wide = Evaluate(f, 0, int.MaxValue, pair).Value.Value;
Check(wide.SpreadTenthsC == 4294967295L && wide.ExcessTenthsC == 2147483648L);
var equal = Evaluate(f, 0, 0, [new("a", 0), new("A", 0)]).Value.Value;
Check(equal.Coldest.Id == "A" && equal.Warmest.Id == "A" && !equal.ExceedsTolerance);
Check(Evaluate(f, 0, 0, []).State == Status.InsufficientSensors);
Check(Evaluate(f, -1, 0, pair).State == Status.InvalidInput);
Check(Evaluate(f, 0, -1, pair).State == Status.InvalidInput);
Check(Evaluate(f, 0, 0, null).State == Status.InvalidInput);
Check(Evaluate(f, 0, 0, [default]).State == Status.InvalidInput);
Check(Evaluate(f, 0, 0, [new(" ", 1)]).State == Status.InvalidInput);
Check(Evaluate((F)128, -1, -1, null).State == Status.Unknown);
Console.WriteLine($"PASS | wide={wide.SpreadTenthsC}/{wide.ExcessTenthsC} | equal | validation | order | immutable input");
