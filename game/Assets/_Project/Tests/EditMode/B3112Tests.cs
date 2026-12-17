using Game.Gameplay;
using static Game.Gameplay.IceCreamSealTrail;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

// WORKING_VALUE
public class B3112Tests
{
    const Feature Both = Feature.Pallets | Feature.Refrigeration;
    static readonly Stop first = new Stop("Z", "A", "B");
    static readonly Stop second = new Stop("D", "B", "C");


    [Test]
    public void UnknownDeclaration()
    {
        var result = IceCreamSealTrail.Check(null, null, null);
        Assert.That(result.State, Is.EqualTo(Status.Unknown));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void NoneOnly()
    {
        var result = IceCreamSealTrail.Check(Feature.None, null, null);
        Assert.That(result.State, Is.EqualTo(Status.Incompatible));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void PalletsOnly()
    {
        var result = IceCreamSealTrail.Check(Feature.Pallets, null, null);
        Assert.That(result.State, Is.EqualTo(Status.Incompatible));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void RefrigerationOnly()
    {
        var result = IceCreamSealTrail.Check(Feature.Refrigeration, null, null);
        Assert.That(result.State, Is.EqualTo(Status.Incompatible));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void LooseBulkOnly()
    {
        var result = IceCreamSealTrail.Check(Feature.LooseBulk, null, null);
        Assert.That(result.State, Is.EqualTo(Status.Incompatible));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void FinalSeal()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { first, second });
        Assert.That(result.State, Is.EqualTo(Status.Success));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo("C"));
    }

    [Test]
    public void ReturnToInitial()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { first, second, new Stop("X", "C", "A") });
        Assert.That(result.State, Is.EqualTo(Status.NoSolution));
        Assert.That(result.StopId, Is.EqualTo("X"));
        Assert.That(result.Failure, Is.EqualTo(Reason.SealAlreadyUsed));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void RepeatIntermediate()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { first, second, new Stop("X", "C", "B") });
        Assert.That(result.State, Is.EqualTo(Status.NoSolution));
        Assert.That(result.StopId, Is.EqualTo("X"));
        Assert.That(result.Failure, Is.EqualTo(Reason.SealAlreadyUsed));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void FirstMismatch()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { new Stop("Z", "a", "A"), second });
        Assert.That(result.State, Is.EqualTo(Status.NoSolution));
        Assert.That(result.StopId, Is.EqualTo("Z"));
        Assert.That(result.Failure, Is.EqualTo(Reason.RemovedSealMismatch));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void EmptyRoute()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new Stop[0]);
        Assert.That(result.State, Is.EqualTo(Status.Success));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo("A"));
    }

    [Test]
    public void MissingRoute()
    {
        var result = IceCreamSealTrail.Check(Both, "A", null);
        Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void BlankInitial()
    {
        var result = IceCreamSealTrail.Check(Both, " ", new Stop[0]);
        Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void BlankStop()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { new Stop("", "A", "B") });
        Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void MissingRemoved()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { new Stop("Z", null, "B") });
        Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }

    [Test]
    public void BlankApplied()
    {
        var result = IceCreamSealTrail.Check(Both, "A", new[] { new Stop("Z", "A", " ") });
        Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
        Assert.That(result.StopId, Is.EqualTo(null));
        Assert.That(result.Failure, Is.EqualTo(Reason.None));
        Assert.That(result.FinalSeal, Is.EqualTo(null));
    }
}
