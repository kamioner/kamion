using System;
using System.Collections;
using System.Linq;
using Game.Tests.EditMode;

var probe = new Offline();
var cases = typeof(Offline).GetMethods().Where(m => m.DeclaringType == typeof(Offline)).ToArray();
foreach (var test in cases)
{
    int before = Verify.Count;
    test.Invoke(probe, null);
    Console.WriteLine($"PASS {test.Name} {Verify.Count-before}");
}
Console.WriteLine($"PASS cases={cases.Length} assertions={Verify.Count}");

static class Verify
{
    public static int Count;
    static void Require(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
        Count++;
    }
    public static void AreEqual(object x, object y) =>
        Require(x is IEnumerable a && y is IEnumerable b
            ? a.Cast<object>().SequenceEqual(b.Cast<object>()) : Equals(x, y));
    public static void IsEmpty(IEnumerable x) => Require(!x.Cast<object>().Any());
    public static void IsNull(object x) => Require(x == null);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T ex) when (ex.GetType() == typeof(T)) { Count++; return; }
        throw new Exception("Expected " + typeof(T));
    }
}
