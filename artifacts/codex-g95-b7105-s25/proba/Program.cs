using System;
using System.Collections;
using NUnit.Framework;
using Game.Tests.EditMode;

var checks = new OfflineChecks();
Action[] cases = { checks.UsesRequiredHeightAndSmallestFreeChamber, checks.TiesAreOrdinalAndRepeatable,
    checks.FailureDiscardsEarlierMatches, checks.ChecksDeclarationBeforeInputs,
    checks.RejectsMalformedDefinitionsBeforeCapacityCheck, checks.AcceptsMaximumExactFit };
foreach (var check in cases)
{
    int before = Counted.Total;
    check();
    Console.WriteLine($"PASS {check.Method.Name} {Counted.Total - before}");
}
Console.WriteLine($"PASS cases={cases.Length} assertions={Counted.Total}");

static class Counted
{
    public static int Total;
    public static void AreEqual(object a, object b) { Assert.AreEqual(a,b); Total++; }
    public static void IsEmpty(IEnumerable a) { Assert.IsEmpty(a); Total++; }
    public static void IsNull(object a) { Assert.IsNull(a); Total++; }
    public static void IsTrue(bool a) { Assert.IsTrue(a); Total++; }
}
