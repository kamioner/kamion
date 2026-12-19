using System;
using Game.Tests.EditMode;

class Program
{
    static void Main()
    {
        var tests = new B7203Tests();
        int count = 0;
        foreach (var method in typeof(B7203Tests).GetMethods())
        {
            if (method.DeclaringType != typeof(B7203Tests)) continue;
            method.Invoke(tests, null);
            Console.WriteLine("PASS " + method.Name);
            count++;
        }
        Console.WriteLine($"PASS cases={count} assertions={Assert.Count}");
        if (count != 7) throw new Exception();
    }
}

static class Assert
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        Count++;
        if (!object.Equals(expected, actual))
            throw new Exception($"Expected {expected}, got {actual}");
    }
    public static void IsNull(object value) => AreEqual(null, value);
}
