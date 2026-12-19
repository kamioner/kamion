using System;
using System.Reflection;
using Game.Tests.EditMode;
using NUnit.Framework;

int count = 0;
foreach (var method in typeof(B6707Tests).GetMethods())
{
    if (method.GetCustomAttribute<TestAttribute>() == null) continue;
    method.Invoke(new B6707Tests(), null);
    Console.WriteLine("PASS " + method.Name);
    count++;
}
Console.WriteLine($"Cases: {count}");
if (count != 8) throw new Exception();
