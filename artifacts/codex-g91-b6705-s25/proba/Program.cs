using System;
using Game.Tests.EditMode;

static class Offline
{
    static int count;
    public static void AreEqual(object expected, object actual)
    {
        if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (Exception ex) when (ex.GetType() == typeof(T)) { count++; return; }
        throw new Exception(typeof(T).Name);
    }
    static void Main()
    {
        var cases = new OfflineCases();
        foreach (var method in typeof(OfflineCases).GetMethods())
        {
            if (method.DeclaringType != typeof(OfflineCases)) continue;
            int before = count;
            method.Invoke(cases, null);
            Console.WriteLine($"PASS {method.Name} {count-before}");
        }
        Console.WriteLine($"Assertions: {count}");
    }
}
