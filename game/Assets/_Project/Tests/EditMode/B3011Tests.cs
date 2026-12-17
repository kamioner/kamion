using static Game.Gameplay.BikeReturnBay;
using static Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

// WORKING_VALUE
public class B3011Tests
{
    static readonly BikeReturn[] bikes =
    {
        new BikeReturn("a", true, false),
        new BikeReturn("K", false, false),
        new BikeReturn("Z", true, true),
        new BikeReturn("G", false, true)
    };

    static void Check(Outcome expected, Game.Gameplay.CargoFit.Feature? declared,
        BikeReturn[] input, int service, int inspection, int ready,
        int missingService = 0, int missingInspection = 0, int missingReady = 0)
    {
        var result = Sort(declared, input, service, inspection, ready);
        Assert.AreEqual(expected, result.Status);
        if (expected == Outcome.Success || expected == Outcome.NoSolution)
        {
            Verify(result.Service, missingService, "Z", "a");
            Verify(result.Inspection, missingInspection, "K");
            Verify(result.Ready, missingReady, "G");
        }
        else
        {
            Assert.IsNull(result.Service);
            Assert.IsNull(result.Inspection);
            Assert.IsNull(result.Ready);
        }
    }

    static void Verify(Group group, int missing, params string[] ids)
    {
        CollectionAssert.AreEqual(ids, group.Ids);
        Assert.AreEqual(missing, group.MissingPlaces);
    }

    [Test]
    public void FaultOverridesIncompleteInspection() =>
        Check(Outcome.Success, Pallets, bikes, 2, 1, int.MaxValue, 0, 0, 0);

    [Test]
    public void ReportsEachShortage() =>
        Check(Outcome.NoSolution, Pallets, bikes, 1, 0, 0, 1, 1, 1);

    [Test]
    public void SparePlacesCannotReplaceService() =>
        Check(Outcome.NoSolution, Pallets, bikes, 0, 5, 5, 2, 0, 0);

    [Test]
    public void UnknownSkipsValidation() =>
        Check(Outcome.Unknown, null, null, -1, 0, 0);

    [Test]
    public void NoneSkipsValidation() =>
        Check(Outcome.Incompatible, None, null, -1, 0, 0);

    [Test]
    public void NullReturns() =>
        Check(Outcome.InvalidInput, Pallets, null, 0, 0, 0);

    [Test]
    public void NegativeService() =>
        Check(Outcome.InvalidInput, Pallets, bikes, -1, 1, 1);

    [Test]
    public void NegativeInspection() =>
        Check(Outcome.InvalidInput, Pallets, bikes, 2, -1, 1);

    [Test]
    public void NegativeReady() =>
        Check(Outcome.InvalidInput, Pallets, bikes, 2, 1, -1);

    [Test]
    public void DuplicateId() =>
        Check(Outcome.InvalidInput, Pallets, new[] { bikes[0], bikes[0] }, 2, 1, 1);

    [Test]
    public void BlankId() =>
        Check(Outcome.InvalidInput, Pallets, new[] { new BikeReturn(" ", false, true) }, 2, 1, 1);

    [Test]
    public void NullId() =>
        Check(Outcome.InvalidInput, Pallets, new BikeReturn[1], 2, 1, 1);
}
