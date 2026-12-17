using System;
using Game.Gameplay;
using static Game.Gameplay.GrainScale;

static class Program
{
        // WORKING_VALUE
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly Scale Short = new Scale("A", true, 16499, 40000, 200);
        static readonly Scale Exact = new Scale("B", true, 16500, 40000, 800);
        static readonly Scale Far = new Scale("C", true, 17000, 42000, 900);
        static readonly Scale Closed = new Scale("D", false, 16500, 40000, 100);
        static readonly Scale Weak = new Scale("E", true, 16500, 39999, 300);
        static readonly Scale Lower = new Scale("a", true, 16500, 40000, 800);
        static readonly Scale Max = new Scale("M", true, long.MaxValue, long.MaxValue, long.MaxValue);
        static readonly Scale Here = new Scale("H", true, 1, 1, 0);

    static void Check(string name, CargoFit.Feature? declared, long length, long gross, Scale[] scales,
        Outcome expected, string id = null, long? distance = null)
    {
        var before = CargoFit.Check(Bulk, declared).Status;
        var result = Choose(declared, length, gross, scales);
        var fit = expected == Outcome.Unknown ? CargoFit.Verdict.Unknown :
            expected == Outcome.Incompatible ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Compatible;
        if (before != fit || result.Status != expected || result.Selected.HasValue != (id != null) ||
            result.Selected?.Id != id || result.Selected?.RoadDistanceM != distance)
            throw new Exception(name + " failed");
        Console.WriteLine($"PASS {name} {before} -> {result.Status} {id} {distance}".TrimEnd());
    }

    static void Main()
    {
        Check("ExactLimits", Bulk, 16500, 40000, new[] { Short, Exact, Far }, Outcome.Found, "B", 800);
        Check("ClosedAndOverloaded", Bulk, 16500, 40000, new[] { Closed, Weak, Far, Exact }, Outcome.Found, "B", 800);
        Check("OrdinalTie", Bulk, 16500, 40000, new[] { Lower, Exact }, Outcome.Found, "B", 800);
        Check("ReverseTie", Bulk, 16500, 40000, new[] { Exact, Lower }, Outcome.Found, "B", 800);
        Check("NoEligible", Bulk, 16500, 40000, new[] { Short, Closed, Weak }, Outcome.NoMatch);
        Check("Empty", Bulk, 1, 1, new Scale[0], Outcome.NoMatch);
        Check("MissingDeclaration", null, 0, 0, null, Outcome.Unknown);
        Check("ExplicitNone", CargoFit.Feature.None, 0, 0, null, Outcome.Incompatible);
        Check("UnknownFlag", (CargoFit.Feature)8, 1, 1, new[] { Exact }, Outcome.Unknown);
        Check("MissingList", Bulk, 1, 1, null, Outcome.InvalidInput);
        Check("BadLength", Bulk, 0, 1, new[] { Exact }, Outcome.InvalidInput);
        Check("BadMass", Bulk, 1, -1, new[] { Exact }, Outcome.InvalidInput);
        Check("BadDistance", Bulk, 1, 1, new[] { Exact, new Scale("X", true, 1, 1, -1) }, Outcome.InvalidInput);
        Check("BlankId", Bulk, 1, 1, new[] { new Scale(" ", true, 1, 1, 0) }, Outcome.InvalidInput);
        Check("BadDeck", Bulk, 1, 1, new[] { new Scale("X", true, 0, 1, 0) }, Outcome.InvalidInput);
        Check("BadCapacity", Bulk, 1, 1, new[] { new Scale("X", true, 1, 0, 0) }, Outcome.InvalidInput);
        Check("Maximum", Bulk, long.MaxValue, long.MaxValue, new[] { Max }, Outcome.Found, "M", long.MaxValue);
        Check("ZeroDistance", Bulk | CargoFit.Feature.Pallets, 1, 1, new[] { Max, Here }, Outcome.Found, "H", 0);
    }
}
