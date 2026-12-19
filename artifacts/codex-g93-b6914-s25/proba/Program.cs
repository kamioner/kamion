using System;
using Game.Tests.EditMode;

var checks = new Checks();
foreach (var method in typeof(Checks).GetMethods())
{
    if (method.DeclaringType != typeof(Checks)) continue;
    method.Invoke(checks, null);
    Console.WriteLine($"PASS {method.Name} ({Assert.Count} cumulative)");
}

static class Assert
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        if (!Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
        Count++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { Count++; return; }
        throw new Exception(typeof(T).Name);
    }
}
