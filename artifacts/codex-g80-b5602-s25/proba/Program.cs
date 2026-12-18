using System;
using System.Collections;
using System.Linq;
using Game.Tests.EditMode;

static class Assert
{
    static int count;
    public static void AreEqual(object expected, object actual)
    {
        count++;
        if (expected is Array a && actual is IEnumerable b
            ? a.Cast<object>().SequenceEqual(b.Cast<object>()) : Equals(expected, actual)) return;
        throw new Exception($"Failed assertion {count}: expected {expected}, got {actual}");
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        count++;
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { return; }
        throw new Exception($"Expected {typeof(T)}");
    }
    static void Main()
    {
        var suite = new B5602Tests();
        var cases = typeof(B5602Tests).GetMethods().Where(m => m.DeclaringType == typeof(B5602Tests)).ToArray();
        foreach (var test in cases)
        {
            test.Invoke(suite, null);
            Console.WriteLine($"PASS {test.Name}");
        }
        Console.WriteLine($"{cases.Length} cases, {count} assertions");
    }
}
