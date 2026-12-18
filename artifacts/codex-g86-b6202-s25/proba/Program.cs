using System;
using Game.Tests.EditMode;

static class Check
{
    static int count;

    public static void AreEqual(object expected, object actual)
    {
        if (!Equals(expected, actual))
            throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }

    static void Main()
    {
        var suite = new Offline();
        foreach (var method in typeof(Offline).GetMethods(System.Reflection.BindingFlags.DeclaredOnly |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            int before = count;
            method.Invoke(suite, null);
            Console.WriteLine($"PASS {method.Name} {count - before}");
        }
        Console.WriteLine($"PASS assertions={count}");
    }
}
