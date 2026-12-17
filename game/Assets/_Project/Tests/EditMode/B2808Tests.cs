using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.NurseryShade.Outcome;

public class B2808Tests
{
    // WORKING_VALUE: synthetic simulation minutes and limits.
    [Test]
    public void ClipsBothEndsAndCountsOverlapsOnlyOnce()
    {
        var shade = new[] { (75L, 130L), (5L, 35L), (30L, 50L), (31L, 40L), (70L, 80L) };
        Check(Feature.Pallets, 20, 100, 20, shade, Outcome.WithinLimit, 20, 0);
        Check(Feature.Pallets, 20, 100, 12, shade, Outcome.NoSolution, 20, 8);
    }

    [Test]
    public void DeclarationPrecedesValidation()
    {
        Check(null, 20, 100, 12, null, Outcome.Unknown, null, null);
        Check(Feature.None, 20, 100, 12, null, Outcome.Incompatible, null, null);
    }

    [Test]
    public void RejectsInvalidData()
    {
        Check(Feature.Pallets, 20, 100, 12, null, Outcome.InvalidInput, null, null);
        Check(Feature.Pallets, 20, 100, 12, new[] { (9L, 8L) }, Outcome.InvalidInput, null, null);
        Check(Feature.Pallets, 20, 20, 12, new (long, long)[0], Outcome.InvalidInput, null, null);
        Check(Feature.Pallets, 20, 100, -1, new (long, long)[0], Outcome.InvalidInput, null, null);
    }

    [Test]
    public void HandlesTouchingAndExtremeIntervals()
    {
        Check(Feature.Pallets, 20, 100, 0, new[] { (20L, 60L), (60L, 100L) }, Outcome.WithinLimit, 0, 0);
        Check(Feature.Pallets, 20, 100, 0, new[] { (0L, 20L), (100L, 101L) }, Outcome.NoSolution, 80, 80);
        Check(Feature.Pallets, 0, long.MaxValue, 0, new (long, long)[0], Outcome.NoSolution, long.MaxValue, long.MaxValue);
    }

    private static void Check(Feature? declared, long start, long end, long limit,
        (long, long)[] shade, Outcome status, long? minutes, long? excess)
    {
        var result = NurseryShade.Evaluate(declared, start, end, limit, shade);
        Assert.That(result, Is.EqualTo((status, minutes, excess)));
    }
}
