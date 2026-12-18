using System;
using System.Reflection;
using Game.Tests.EditMode;

var suite = new B5604Tests();
int cases = 0;
foreach (var method in typeof(B5604Tests).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
{
    method.Invoke(suite, null);
    Console.WriteLine($"PASS {method.Name}");
    cases++;
}
Console.WriteLine($"PASS cases={cases} assertions={Assert.Count}");
if (cases != 10) throw new Exception();

static class Assert
{
    public static int Count;
    public static void IsNull(object value) => AreEqual(null, value);
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        Count++;
    }
}
