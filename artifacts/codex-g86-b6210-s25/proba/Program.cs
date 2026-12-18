using System;
using System.Collections;
using Game.Gameplay;
using Game.Tests.EditMode;
using static Game.Gameplay.GelatoReserve;

static class Probe
{
    static int checks;
    public static void IsNull(object value) => AreEqual(null, value);
    public static void AreEqual(object expected, object actual)
    {
        checks++;
        if (!StructuralComparisons.StructuralEqualityComparer.Equals(expected, actual))
            throw new Exception($"Expected {expected}, got {actual}");
    }

    static void Main()
    {
        var suite = new OfflineCases();
        int cases = 0;
        foreach (var m in typeof(OfflineCases).GetMethods())
        {
            if (m.DeclaringType != typeof(OfflineCases)) continue;
            m.Invoke(suite, null);
            Console.WriteLine($"PASS {m.Name}");
            cases++;
        }
        Console.WriteLine($"Offline cases={cases}, checks={checks}");
        int before = checks;
        // WORKING_VALUE: bounded minute-by-minute reference.
        for (int initial = 0; initial <= 10; initial++)
        for (int reserve = 0; reserve <= initial; reserve++)
        for (int rate = -12; rate <= 12; rate++)
        for (int length = 1; length <= 12; length++)
        {
            int energy = initial;
            int? failure = null;
            for (int i = 1; i <= length; i++)
            {
                energy = Math.Min(energy + rate, 10);
                if (energy < reserve) { failure = i; break; }
            }
            var result = Evaluate(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                10, initial, reserve, new[] {new Segment("ref", 0, length, rate)});
            AreEqual(failure, result.FirstBelowMinute);
            AreEqual(Math.Max(0, energy), result.RemainingWh);
        }
        Console.WriteLine($"Reference checks={checks-before}, total={checks}");
    }
}
