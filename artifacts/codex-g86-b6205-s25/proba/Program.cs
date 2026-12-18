using System;
using System.Reflection;

static class Assert
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        Count++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
}

class Program
{
    static void Main()
    {
        var checks = new Probe.OfflineChecks();
        foreach (var m in checks.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            m.Invoke(checks, null);
            Console.WriteLine($"PASS {m.Name}");
        }
        Console.WriteLine($"Assertions: {Assert.Count}");
    }
}
