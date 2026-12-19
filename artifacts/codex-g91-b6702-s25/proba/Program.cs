using System;
using System.Collections.Generic;
using NUnit.Framework.Api;
using NUnit.Framework.Internal;

var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
runner.Load(typeof(Game.Tests.EditMode.B6702Tests).Assembly,
    new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
var result = runner.Run(TestListener.NULL, TestFilter.Empty);
Console.WriteLine(result.ToXml(true).OuterXml);
Console.WriteLine($"Passed {result.PassCount}, failed {result.FailCount}, assertions {result.AssertCount}");
return result.PassCount == 6 && result.FailCount == 0 && result.AssertCount == 46 ? 0 : 1;
