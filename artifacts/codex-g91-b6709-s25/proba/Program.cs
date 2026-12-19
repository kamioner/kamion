using System;
using System.Reflection;
using Game.Tests.EditMode;

static class Offline
{
    static int count;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }
    public static void IsTrue(bool value) => AreEqual(true, value);
    public static void IsNull(object value) => AreEqual(null, value);
    static void Main()
    {
        var suite = new B6709Tests();
        var cases = suite.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        foreach (var method in cases)
        {
            method.Invoke(suite, null);
            Console.WriteLine($"PASS {method.Name}");
        }
        Console.WriteLine($"{suite.GetType().FullName} cases={cases.Length} assertions={count}");
    }
}
