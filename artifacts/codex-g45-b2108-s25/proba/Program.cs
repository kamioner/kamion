using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.DockTransferHandover;

// WORKING_VALUE
Verify("Chain", Feature.Pallets, "A", new[] { new Transfer("A", "B", 1), new Transfer("B", "C", 2) }, Status.Complete, "C", null);
Verify("ForeignSender", Feature.Pallets, "A", new[] { new Transfer("A", "B", 1), new Transfer("X", "C", 2), new Transfer("B", "D", 3) }, Status.Broken, "B", 1);
Verify("TimeRegression", Feature.Pallets, "A", new[] { new Transfer("A", "B", 2), new Transfer("B", "C", 1) }, Status.Broken, "B", 1);
Verify("Empty", Feature.Pallets, "A", new Transfer[0], Status.Complete, "A", null);
Verify("MissingDeclaration", null, "A", null, Status.Unknown, null, null);
Verify("NoFeatures", Feature.None, "A", null, Status.Incompatible, null, null);
Verify("Ordinal", Feature.Pallets, "A", new[] { new Transfer("a", "B", 1) }, Status.Broken, "A", 0);
Verify("SameMinute", Feature.Pallets, "A", new[] { new Transfer("A", "B", 0), new Transfer("B", "A", 0) }, Status.Complete, "A", null);
Verify("Negative", Feature.Pallets, "A", new[] { new Transfer("A", "B", -1) }, Status.Broken, "A", 0);
Verify("Maximum", Feature.Pallets, "A", new[] { new Transfer("A", "B", long.MaxValue), new Transfer("B", "C", long.MaxValue) }, Status.Complete, "C", null);
Verify("Self", Feature.Pallets, "A", new[] { new Transfer("A", "A", 1) }, Status.Broken, "A", 0);
Verify("Blank", Feature.Pallets, "A", new[] { new Transfer("A", " ", 1) }, Status.Broken, "A", 0);
Verify("MissingEvents", Feature.Pallets, "A", null, Status.InvalidInput, null, null);
Verify("MissingCustodian", Feature.Pallets, null, new[] { new Transfer("A", "B", 1) }, Status.InvalidInput, null, null);

static void Verify(string name, Feature? declared, string initial, Transfer[] events,
    Status expected, string holder, int? index)
{
    var before = CargoFit.Check(Feature.Pallets, declared).Status;
    var snapshot = events == null ? null : (Transfer[])events.Clone();
    var result = DockTransferHandover.Check(declared, initial, events);
    if (result.State != expected || result.LastConfirmed != holder || result.FirstBreakIndex != index ||
        !result.Equals(DockTransferHandover.Check(declared, initial, events)) ||
        (events != null && !System.Linq.Enumerable.SequenceEqual(snapshot, events)))
        throw new Exception(name);
    Console.WriteLine($"PASS {name} {before} -> {result.State} {holder ?? "-"} {index?.ToString() ?? "-"}");
}
