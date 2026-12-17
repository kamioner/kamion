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
