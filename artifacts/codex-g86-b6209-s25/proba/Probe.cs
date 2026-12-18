using System;
using Game.Tests.EditMode;

internal static class Probe
{
    static int count;
    internal static void Equal<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual))
            throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }

    static void Main()
    {
        var cases = new Cases();
        int passed = 0;
        foreach (var method in typeof(Cases).GetMethods())
        {
            if (method.DeclaringType != typeof(Cases)) continue;
            int before = count;
            method.Invoke(cases, null);
            Console.WriteLine($"PASS {method.Name} ({count - before})");
            passed++;
        }
        Console.WriteLine($"Cases {passed}, assertions {count}");
        if (passed != 6 || count == 0) throw new Exception();
    }
}
