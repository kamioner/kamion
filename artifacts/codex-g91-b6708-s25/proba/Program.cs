var checks = new Offline.Checks();
int cases = 0;
foreach (var method in typeof(Offline.Checks).GetMethods(System.Reflection.BindingFlags.DeclaredOnly |
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
{
    method.Invoke(checks, null);
    Console.WriteLine("PASS " + method.Name);
    cases++;
}
Console.WriteLine($"PASS cases={cases} assertions={Check.Count}");
if (cases != 9 || Check.Count == 0) throw new Exception();

static class Check
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual))
            throw new Exception($"expected {expected}, got {actual}");
        Count++;
    }
}
