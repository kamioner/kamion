using System;
using System.Collections.Generic;

static class Assert
{
    static int count;
    public static void IsTrue(bool ok)
    {
        if (!ok) throw new Exception("Failed assertion " + (count + 1));
        count++;
    }
    public static void IsNull(object value) => IsTrue(value == null);
    public static void AreEqual<T>(T a, T b) => IsTrue(EqualityComparer<T>.Default.Equals(a,b));
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (Exception ex) { IsTrue(ex.GetType() == typeof(T)); return; }
        throw new Exception("Expected " + typeof(T));
    }
    static void Main()
    {
        var cases = new Game.Tests.B6711Tests();
        foreach (var m in cases.GetType().GetMethods())
        {
            if (m.DeclaringType != cases.GetType()) continue;
            int before = count;
            m.Invoke(cases, null);
            Console.WriteLine($"PASS {m.Name} {count-before}");
        }
        Console.WriteLine($"PASS assertions={count}");
    }
}
