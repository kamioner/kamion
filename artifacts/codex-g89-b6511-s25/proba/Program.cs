using Game.Tests.EditMode;
using System.Reflection;

var suite = new B6511Tests();
int cases = 0;
foreach (var method in typeof(B6511Tests).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
{
    int before = Assert.Count;
    method.Invoke(suite, null);
    Console.WriteLine($"PASS {method.Name} ({Assert.Count - before})");
    cases++;
}
Console.WriteLine($"PASS {cases} cases, {Assert.Count} assertions");
if (cases != 7) throw new Exception("Missing cases");

static class Assert
{
    public static int Count;
    public static void AreEqual<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"Expected {expected}, got {actual}");
        Count++;
    }
    public static void IsFalse(bool actual) => AreEqual(false, actual);
}
