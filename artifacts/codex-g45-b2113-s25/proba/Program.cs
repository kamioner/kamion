using System;
using Game.Gameplay;
using Game.Tests.EditMode;

static class Probe
{
    static int count;
    public static void Equal<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
        count++;
    }

    static void Main()
    {
        foreach (var f in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
            Console.WriteLine($"{f?.ToString() ?? "null"} {CargoFit.Check(CargoFit.Feature.Pallets, f).Status} -> {DockTransferShift.Evaluate(f, 0, Array.Empty<DockTransferShift.Operation>()).State}");
        var tests = new B2113Tests();
        tests.MidnightAndOrdinalOrder();
        tests.CargoGateAndIdleCrew();
        tests.RejectsInvalidAndOverflowWithoutPartialTotals();
        Console.WriteLine($"PASS {count} assertions");
    }
}
