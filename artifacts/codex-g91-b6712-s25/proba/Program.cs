using System;
using Game.Tests.EditMode;

static class Assert
{
    static int checks;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        checks++;
    }
    public static void IsNull(object value) => AreEqual(null, value);
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (Exception e) when (e.GetType() == typeof(T)) { checks++; return; }
        throw new Exception($"Expected {typeof(T)}");
    }
    static void Main()
    {
        var tests = new B6712Tests();
        int count = 0;
        foreach (var method in typeof(B6712Tests).GetMethods())
        {
            if (method.DeclaringType != typeof(B6712Tests)) continue;
            method.Invoke(tests, null);
            Console.WriteLine($"PASS {method.Name}");
            count++;
        }
        Console.WriteLine($"{count} cases, {checks} assertions");
    }
}
