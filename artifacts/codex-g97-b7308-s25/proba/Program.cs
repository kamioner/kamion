using System;
using Probe;

var cases = new OfflineCases();
cases.InterleavedAndIndependentRows();
cases.NoMoves();
cases.CargoGate();
cases.InvalidInputsIncludingTail();
cases.RepeatableSnapshot();
Console.WriteLine($"PASS 5 cases, {Assert.Count} assertions");

static class Assert
{
    internal static int Count;
    internal static void AreEqual(object expected, object actual)
    {
        if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        Count++;
    }
    internal static void IsNull(object value) => AreEqual(null, value);
    internal static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { Count++; return; }
        throw new Exception($"Expected {typeof(T)}");
    }
}
