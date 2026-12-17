using System;
using Trail = Game.Gameplay.ReceiptSealTrail;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
var cases = new (F? declared, string oldId, string read, string before, string expected)[] {
    (F.Pallets, "A", "B", "Mismatch", "Match"),
    (F.Pallets, "A", "X", "Mismatch", "Mismatch"),
    (F.Pallets, "A", null, "MissingReading", "MissingReading"),
    (F.Pallets, "X", "A", "Match", "BrokenTrail"),
    (null, "A", "B", "Unknown", "Unknown"),
    (F.None, "A", "B", "Incompatible", "Incompatible")
};
foreach (var c in cases)
{
    var gate = CargoFit.Check(F.Pallets, c.declared).Status;
    string baseline = gate != CargoFit.Verdict.Compatible ? gate.ToString()
        : c.read == null ? "MissingReading" : StringComparer.Ordinal.Equals("A", c.read) ? "Match" : "Mismatch";
    Check(c.before, baseline);
    Console.WriteLine($"{c.declared?.ToString() ?? "null"} start=A {c.oldId}->B authorized@10s read={c.read ?? "null"} before={baseline} expected={c.expected}");
    var result = Trail.Check(c.declared, "A", new[] { new Trail.Change(10, c.oldId, "B", true) }, c.read, 1);
    Check(c.expected, result.Outcome.ToString());
    Check(gate != CargoFit.Verdict.Compatible ? null : c.oldId == "A" ? "B" : "A", result.ExpectedId);
    Check<int?>(c.oldId == "X" ? 0 : null, result.EventIndex);
    Console.WriteLine($"after={result.Outcome} seal={result.ExpectedId} index={result.EventIndex}");
}

static void Check<T>(T expected, T actual)
{
    if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
}

var changes = new[] { new Trail.Change(long.MaxValue, "C", "D", true),
    new Trail.Change(0, "A", "B", true), new Trail.Change(0, "B", "C", true) };
var copy = (Trail.Change[])changes.Clone();
Check(Trail.Status.Match, Trail.Check(F.Pallets, "A", changes, "D", 3).Outcome);
for (int i = 0; i < changes.Length; i++) Check(copy[i], changes[i]);
foreach (var bad in new[] { new Trail.Change(0, "b", "C", true), new Trail.Change(0, "B", "C", false) })
{
    changes[2] = bad;
    var broken = Trail.Check(F.Pallets, "A", changes, "B", 3);
    Check(Trail.Status.BrokenTrail, broken.Outcome);
    Check<int?>(2, broken.EventIndex);
    Check("B", broken.ExpectedId);
}
Check(Trail.Status.Unknown, Trail.Check(null, null, null, null, -1).Outcome);
Check(Trail.Status.Unknown, Trail.Check((F)128, null, null, null, -1).Outcome);
Check(Trail.Status.Incompatible, Trail.Check(F.None, null, null, null, -1).Outcome);
Check(Trail.Status.InvalidInput, Trail.Check(F.Pallets, "A", changes, "B", 2).Outcome);
Check(Trail.Status.InvalidInput, Trail.Check(F.Pallets, "A", changes, "B", -1).Outcome);
Check(Trail.Status.InvalidInput, Trail.Check(F.Pallets, " ", changes, "B", 3).Outcome);
Check(Trail.Status.InvalidInput, Trail.Check(F.Pallets, "A", null, "B", 1).Outcome);
foreach (var bad in new[] { new Trail.Change(-1, "A", "B", true), new Trail.Change(0, "A", null, true),
                            new Trail.Change(0, "A", "A", true), default(Trail.Change) })
    Check(Trail.Status.InvalidInput, Trail.Check(F.Pallets, "A", new[] { bad }, "B", 1).Outcome);
Check(Trail.Status.Match, Trail.Check(F.Pallets, "A", Array.Empty<Trail.Change>(), "A", 0).Outcome);
Check(Trail.Status.Mismatch, Trail.Check(F.Pallets, "A", Array.Empty<Trail.Change>(), "a", 0).Outcome);
Check(Trail.Status.MissingReading, Trail.Check(F.Pallets, "A", Array.Empty<Trail.Change>(), " ", 0).Outcome);
Console.WriteLine("PASS WORKING_VALUE: baseline, trail, order, time extremes, immutable input, gate, invalid data, ordinal");
