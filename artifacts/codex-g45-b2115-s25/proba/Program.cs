using System;
using System.Linq;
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

    public static void Sequence(string[] expected, System.Collections.Generic.IReadOnlyList<string> actual)
        => Equal(true, expected.SequenceEqual(actual));

    static void Main()
    {
        foreach (var f in new CargoFit.Feature?[] { null, CargoFit.Feature.None, CargoFit.Feature.Pallets })
            Console.WriteLine($"WORKING_VALUE {f?.ToString() ?? "null"}: {CargoFit.Check(CargoFit.Feature.Pallets, f).Status}");
        var c = new Cases();
        c.DeclarationPrecedesValidation();
        c.UndoForeignAndReload();
        c.DuplicateDoesNotAddAnotherUnit();
        c.InvalidUndoSurvivesMatchingFinalLoad();
        c.DifferencesAreOrdinalAndDetached();
        c.MissingAloneBlocks();
        c.RejectMalformedWithoutPartialResults();
        Console.WriteLine($"PASS {count} assertions");
    }
}
