using System;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;

Console.WriteLine("WORKING_VALUE");
foreach (F? f in new F?[] { null, F.None, F.Pallets })
    Console.WriteLine($"{f?.ToString() ?? "null"} => {CargoFit.Check(F.Pallets, f).Status}");

var checks = new Game.Tests.EditMode.Checks();
checks.OrdersAndConserves();
checks.KeepsVerdictsAndRemainders();
checks.BoundsByBatchWithoutOverflow();
checks.RejectsBadInput();
Console.WriteLine($"PASS {Probe.Count} assertions");
static class Probe
{
    public static int Count;
    public static void AreEqual<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
        Count++;
    }
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { Count++; return; }
        throw new Exception($"Expected {typeof(T)}");
    }
}
