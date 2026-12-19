using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Game.Tests.EditMode;

static class Assert
{
    static int count;
    public static void AreEqual(object expected, object actual)
    {
        bool ok = expected is IEnumerable x && actual is IEnumerable y
            ? x.Cast<object>().SequenceEqual(y.Cast<object>()) : Equals(expected, actual);
        if (!ok) throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { count++; return; }
        throw new Exception("Missing " + typeof(T));
    }
    static void Main()
    {
        var methods = typeof(B6715Tests).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        foreach (var method in methods)
        {
            int before = count;
            method.Invoke(new B6715Tests(), null);
            Console.WriteLine($"PASS {method.Name} {count-before}");
        }
        Console.WriteLine($"Cases {methods.Length}, assertions {count}");
    }
}
