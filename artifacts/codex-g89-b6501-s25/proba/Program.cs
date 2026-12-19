using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Internal;

var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
var result = runner.Run(TestListener.NULL, TestFilter.Empty);
Console.WriteLine(result.ToXml(true).OuterXml);
Console.WriteLine($"passed={result.PassCount} failed={result.FailCount} assertions={result.AssertCount}");
return result.PassCount == 8 && result.FailCount == 0 && result.AssertCount == 58 ? 0 : 1;
