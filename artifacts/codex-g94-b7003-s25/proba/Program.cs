using System;
using Game.Tests.EditMode;
using NUnit.Framework;

var checks = new OfflineChecks();
foreach (var method in typeof(OfflineChecks).GetMethods(System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
{
    method.Invoke(checks, null);
    Console.WriteLine($"PASS {method.Name} cumulative assertions={TestContext.CurrentContext.AssertCount}");
}
