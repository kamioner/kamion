using System;
using Game.Gameplay;
using Game.Tests.EditMode;
using F = Game.Gameplay.CargoFit.Feature;

var checks = new Checks();
checks.DeclarationGatesCalculation();
checks.ExchangeAtLimitDoesNotDoubleCount();
checks.MergesAdjacentOverloadsAndFindsLaterPeak();
checks.SupportsWideTotalsAndLastMinute();
checks.RejectsInvalidInput();
Console.WriteLine($"WORKING_VALUE PASS {Verify.Count} assertions");
foreach (var declared in new F?[] { null, F.None, F.Pallets })
{
    var before = CargoFit.Check(F.Pallets, declared);
    var r = DockTransferBuffer.Check(declared, 5, new DockTransferBuffer.Batch[] {
        new("D", 8, 9, 6), new("B", 2, 4, 1), new("C", 4, 6, 2), new("A", 0, 10, 5) });
    Console.WriteLine($"{declared?.ToString() ?? "null"} CargoFit={before.Status} model={r.Status} peak={r.PeakPallets?.ToString() ?? "-"} first={r.FirstOverload?.ToString() ?? "-"}");
}

static class Verify
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        Count++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { Count++; return; }
        throw new Exception($"Expected {typeof(T)}");
    }
}
