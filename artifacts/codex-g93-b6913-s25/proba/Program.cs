using System;
using System.Reflection;
using NUnit.Framework;
using Game.Tests.EditMode;

var suite = new B6913Tests();
int cases = 0;
foreach (var method in suite.GetType().GetMethods())
{
    if (method.GetCustomAttribute<TestAttribute>() == null) continue;
    method.Invoke(suite, null);
    Console.WriteLine("PASS " + method.Name);
    cases++;
}
Console.WriteLine($"{suite.GetType().FullName}: {cases} cases, {Counter.Count} assertions");

static class Counter
{
    public static int Count;
    public static void AreEqual(object expected, object actual)
    {
        Assert.AreEqual(expected, actual);
        Count++;
    }
}
