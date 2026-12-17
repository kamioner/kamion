using NUnit.Framework;
using static Game.Gameplay.QuarryScale;
using Feature = Game.Gameplay.CargoFit.Feature;

public sealed class B2506Tests
{
    [Test]
    public void WeighingRequiresMatchingReadingsAndLooseBulk()
    {
        // WORKING_VALUE: all sample identifiers, minutes, declarations and masses.
        var tare = new Reading("R", "K", 10, 12000);
        var gross = new Reading("R", "K", 20, 32250);
        const Feature bulk = Feature.LooseBulk;
        Check(tare, gross, null, Status.Unknown);
        Check(tare, gross, Feature.None, Status.Incompatible);
        Check(tare, gross, bulk, Status.Success, 20250, 250);
        Check(tare, gross, (Feature)8, Status.Unknown);
        Check(new Reading("r", "K", 10, 12000), gross, bulk, Status.NoSolution);
        Check(new Reading("R", "k", 10, 12000), gross, bulk, Status.NoSolution);
        Check(tare, new Reading("R", "K", 20, 11999), bulk, Status.InvalidInput);
        Check(default, gross, bulk, Status.InvalidInput);
        Check(tare, gross, bulk, Status.InvalidInput, order: 0);
        Check(tare, gross, bulk, Status.InvalidInput, end: 10);
        Check(tare, gross, bulk, Status.NoSolution, end: 20);
        Check(tare, new Reading("R", "K", 10, 32250), bulk, Status.NoSolution);
        Check(tare, new Reading("R", "K", 20, 12000), bulk, Status.Success, 0, -long.MaxValue, long.MaxValue);
        Check(tare, new Reading("R", "K", 20, long.MaxValue), bulk, Status.Success,
            long.MaxValue - 12000, long.MaxValue - 32000);
    }

    static void Check(Reading tare, Reading gross, Feature? declared, Status expected,
        long? net = null, long? deviation = null, long order = 20000, long end = 21)
    {
        var result = Calculate(tare, gross, order, declared, 10, end);
        Assert.AreEqual(expected, result.Outcome);
        Assert.AreEqual(net, result.NetKg);
        Assert.AreEqual(deviation, result.DeviationKg);
    }
}
