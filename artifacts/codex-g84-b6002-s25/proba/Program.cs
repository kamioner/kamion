using System;
using Offline;

var checks = new OfflineChecks();
Action[] cases = {
    checks.OrdinalChoiceAndManifestOrderAreRepeatable,
    checks.EqualSideCountsCannotCompensateForDifferentProfilesOrLengths,
    checks.FullLengthRangeNeedsNoArithmetic,
    checks.InvalidManifestIsRejected,
    checks.BlockedCoursesSkipTheManifest
};
foreach (var run in cases)
{
    int start = Assert.Count;
    run();
    Console.WriteLine($"PASS {run.Method.Name} ({Assert.Count-start})");
}
Console.WriteLine($"PASS {cases.Length} cases, {Assert.Count} assertions");

static class Assert
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
        Count++;
    }

    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T e) when (e.GetType() == typeof(T)) { Count++; return; }
        throw new Exception($"Missing {typeof(T)}");
    }
}
