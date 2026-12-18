using System;
using Game.Tests.EditMode;

static class Probe
{
    static int checks;
    public static void Equal<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        checks++;
    }

    static void Main()
    {
        var suite = new B6215Tests();
        int count = 0;
        foreach (var method in typeof(B6215Tests).GetMethods())
        {
            if (method.DeclaringType != typeof(B6215Tests)) continue;
            int before = checks;
            method.Invoke(suite, null);
            Console.WriteLine($"PASS {method.Name} {checks-before}");
            count++;
        }
        Console.WriteLine($"PASS {count} cases, {checks} assertions");
        if (count != 6 || checks != 29) throw new Exception("Incomplete run");
    }
}
