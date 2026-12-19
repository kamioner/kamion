using System;
using Game.Tests.EditMode;
var suite = new Offline();
foreach (var method in typeof(Offline).GetMethods(System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
{
    method.Invoke(suite, null);
    Console.WriteLine("PASS " + method.Name);
}
