using System;
using Game.Tests.EditMode;

static class Check
{
    static int count;
    public static void Equal<T>(T expected, T actual)
    {
        if (!object.Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
        count++;
    }

    static void Main()
    {
        var p = new Probe();
        var cases = new Action[] { p.ReplayAndOrdinalOrder, p.SeparateKeysAndTouchingWindows,
            p.ConflictsRejectWholeTrip, p.InvalidInputs, p.CapacityAndOverflow, p.CargoGatePrecedesValidation };
        foreach (var run in cases)
        {
            int before = count;
            run();
            Console.WriteLine($"PASS {run.Method.Name} {count - before}");
        }
        Console.WriteLine($"PASS {cases.Length} cases, {count} assertions");
    }
}
