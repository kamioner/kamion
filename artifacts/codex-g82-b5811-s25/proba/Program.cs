using System;
using Game.Tests.EditMode;


var tests = new B5811Tests();
Action[] cases = {
    tests.AcrossMidnightIncludesLeadingInternalAndTrailingGaps,
    tests.Boundaries, tests.OrdinalTiesAndRepeatedCallsPreserveInput,
    tests.CargoGatePrecedesValidation, tests.RejectsInvalidParameters,
    tests.RejectsInvalidSamples
};
foreach (var run in cases)
{
    run();
    Console.WriteLine($"PASS {run.Method.Name}");
}
Console.WriteLine($"{tests.GetType().FullName}: {cases.Length} cases");
