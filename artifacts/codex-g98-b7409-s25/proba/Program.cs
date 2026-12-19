using System;
using Game.Tests.EditMode;

static class Check
{
    static int count;
    public static void IsTrue(bool ok)
    {
        if (!ok) throw new Exception("Failed assertion " + (count + 1));
        count++;
    }
    public static void IsFalse(bool value) => IsTrue(!value);
    public static void IsNull(object value) => IsTrue(value == null);
    public static void AreEqual(object expected, object actual) => IsTrue(Equals(expected, actual));
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) { IsTrue(e.GetType() == typeof(T)); return; }
        throw new Exception("Expected " + typeof(T));
    }

    static void Main()
    {
        var cases = new OfflineCases();
        foreach (var method in typeof(OfflineCases).GetMethods())
        {
            if (method.DeclaringType != typeof(OfflineCases)) continue;
            int start = count;
            method.Invoke(cases, null);
            Console.WriteLine($"{method.Name} PASS {count - start}");
        }
        Console.WriteLine($"Assertions: {count}");
    }
}
