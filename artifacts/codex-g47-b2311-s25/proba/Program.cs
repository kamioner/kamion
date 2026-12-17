using System;
using Game.Gameplay;
using static Game.Gameplay.PickupLatest;

class Program
{
    // WORKING_VALUE — synthetic minutes and IDs for acceptance tests.
    private const CargoFit.Feature P = CargoFit.Feature.Pallets;
    private static Stop[] Instant => new[] { new Stop("X", 0, 0, 1, 0) };
    private static Stop[] Route(long close, long open = 0) => new[]
    {
        new Stop("Z", 10, 0, 200, 15),
        new Stop("A", 25, open, close, 10)
    };

    static void Check(string name, bool pass)
    {
        if (!pass) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    static void Main()
    {
        Check("CargoFit null", CargoFit.Check(P, null).Status == CargoFit.Verdict.Unknown);
        Check("CargoFit CargoFit.Feature.None", CargoFit.Check(P, CargoFit.Feature.None).Status == CargoFit.Verdict.Incompatible);
        Check("CargoFit P", CargoFit.Check(P, P).Status == CargoFit.Verdict.Compatible);
        var Normal = Calculate(P, Route(200), 20, 200, 5);
        Check("Normal Feasible 115", Normal.Outcome == Status.Feasible && Normal.Departure == 115);
        var EarlierClose = Calculate(P, Route(150), 20, 200, 5);
        Check("EarlierClose Feasible 90", EarlierClose.Outcome == Status.Feasible && EarlierClose.Departure == 90);
        var TooShort = Calculate(P, Route(149, 140), 20, 200, 5);
        Check("TooShort Infeasible null", TooShort.Outcome == Status.Infeasible && TooShort.Departure == null);
        var ExactWindow = Calculate(P, Route(150, 140), 20, 200, 5);
        Check("ExactWindow Feasible 90", ExactWindow.Outcome == Status.Feasible && ExactWindow.Departure == 90);
        var MissingDeclaration = Calculate(null, null, null, null, null);
        Check("MissingDeclaration Unknown null", MissingDeclaration.Outcome == Status.Unknown && MissingDeclaration.Departure == null);
        var NoEquipment = Calculate(CargoFit.Feature.None, Route(200), 20, 200, 5);
        Check("NoEquipment Incompatible null", NoEquipment.Outcome == Status.Incompatible && NoEquipment.Departure == null);
        var MissingDrive = Calculate(P, Route(200), null, 200, 5);
        Check("MissingDrive Unknown null", MissingDrive.Outcome == Status.Unknown && MissingDrive.Departure == null);
        var Negative = Calculate(P, Route(200), -1, 200, 5);
        Check("Negative Invalid null", Negative.Outcome == Status.Invalid && Negative.Departure == null);
        var BadWindow = Calculate(P, Route(130, 140), 20, 200, 5);
        Check("BadWindow Invalid null", BadWindow.Outcome == Status.Invalid && BadWindow.Departure == null);
        var Zero = Calculate(P, Instant, 0, 0, 0);
        Check("Zero Feasible 0", Zero.Outcome == Status.Feasible && Zero.Departure == 0);
        var ExcludedClose = Calculate(P, Instant, 0, 1, 0);
        Check("ExcludedClose Feasible 0", ExcludedClose.Outcome == Status.Feasible && ExcludedClose.Departure == 0);
        var OverflowGuard = Calculate(P, Instant, long.MaxValue, 0, long.MaxValue);
        Check("OverflowGuard Infeasible null", OverflowGuard.Outcome == Status.Infeasible && OverflowGuard.Departure == null);
        var MaxMinute = Calculate(P, new[] { new Stop("X", 0, 0, long.MaxValue, 1) }, 0, long.MaxValue, 0);
        Check("MaxMinute Feasible long.MaxValue - 1", MaxMinute.Outcome == Status.Feasible && MaxMinute.Departure == long.MaxValue - 1);
    }
}
