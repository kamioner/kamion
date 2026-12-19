using System;
using System.Collections.Generic;
using Game.Gameplay;
using Trip = Game.Gameplay.TableTennisSpareTrip;
using W = Game.Gameplay.TableTennisSpareTrip.Warehouse;
using L = Game.Gameplay.TableTennisSpareTrip.Leg;

// Offline probe mirroring Game.Tests.EditMode.B9711Tests (fictional scenario data, WORKING_VALUE).
internal static class Program
{
    private static int _assertions;

    private static void Eq<T>(T expected, T actual, string what)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception("FAIL " + what + ": expected " + expected + ", got " + actual);
    }

    private static void VariantEq(
        string id, long outMm, long retMm, long totalMm,
        double outMin, double retMin, double arrive, double service, double depart, double back,
        Trip.Variant v, string what)
    {
        Eq(id, v.WarehouseId, what + ".id");
        Eq(outMm, v.OutboundMm, what + ".outMm");
        Eq(retMm, v.ReturnMm, what + ".retMm");
        Eq(totalMm, v.TotalMm, what + ".totalMm");
        Eq(outMin, v.OutboundMinutes, what + ".outMin");
        Eq(retMin, v.ReturnMinutes, what + ".retMin");
        Eq(arrive, v.ArriveMinute, what + ".arrive");
        Eq(service, v.ServiceStartMinute, what + ".service");
        Eq(depart, v.DepartMinute, what + ".depart");
        Eq(back, v.ReturnMinute, what + ".back");
    }

    private static W Wh(string id, long open, long close, long issue, params string[] classes) =>
        new W { Id = id, OpenMinute = open, CloseMinute = close, IssueMinutes = issue, BallClasses = classes };

    private static int Main()
    {
        const CargoFit.Feature pallets = CargoFit.Feature.Pallets;
        const long speed = 1_000_000;

        var typicalWh = new[]
        {
            Wh("M1", 0, 1440, 10, "TRENING"),
            Wh("M2", 600, 700, 15, "PRO"),
            Wh("M3", 0, 1440, 5, "PRO", "TRENING")
        };
        var typicalLegs = new[]
        {
            new L("Baza", "M1", 10_000_000), new L("M1", "Hala", 10_000_000),
            new L("Baza", "M2", 20_000_000), new L("M2", "Hala", 20_000_000),
            new L("Baza", "M3", 40_000_000), new L("M3", "Hala", 10_000_000),
            new L("Baza", "Hala", 25_000_000)
        };

        // 1. CargoFit gate precedes validation; all three verdicts without status/selection.
        var unknownNull = Trip.Plan(null, null, null, -1, -2, 0, null, null, null);
        Eq(CargoFit.Verdict.Unknown, unknownNull.Fit, "gate null fit");
        Eq(false, unknownNull.Status.HasValue, "gate null status");
        Eq(false, unknownNull.Selection.HasValue, "gate null selection");
        var unknownBits = Trip.Plan((CargoFit.Feature)8, "Baza", "Hala", 600, 720, speed, "PRO", typicalWh, typicalLegs);
        Eq(CargoFit.Verdict.Unknown, unknownBits.Fit, "gate bit8 fit");
        Eq(false, unknownBits.Status.HasValue, "gate bit8 status");
        var incompatible = Trip.Plan(CargoFit.Feature.None, null, null, -1, -2, 0, null, null, null);
        Eq(CargoFit.Verdict.Incompatible, incompatible.Fit, "gate none fit");
        Eq(false, incompatible.Status.HasValue, "gate none status");
        Eq(false, incompatible.Selection.HasValue, "gate none selection");
        var gateCompatible = Trip.Plan(pallets, "Baza", "Hala", 600, 720, speed, "PRO", typicalWh, typicalLegs);
        Eq(CargoFit.Verdict.Compatible, gateCompatible.Fit, "gate pallets fit");
        Eq(Trip.Outcome.Selected, gateCompatible.Status.Value, "gate pallets status");

        // 2. Typical scenario, exact result: M2 wins on distance (40 km vs 50 km), both return at 655.
        VariantEq("M2", 20_000_000, 20_000_000, 40_000_000, 20.0, 20.0, 620.0, 620.0, 635.0, 655.0,
            gateCompatible.Selection.Value, "typical");

        // 3. Boundary: nearest warehouse has no stock, farther makes the deadline exactly.
        var boundaryWh = new[] { Wh("N", 0, 1440, 5, "B"), Wh("F", 0, 1440, 20, "A") };
        var boundaryLegs = new[]
        {
            new L("O", "N", 5_000_000), new L("N", "T", 5_000_000),
            new L("O", "F", 40_000_000), new L("F", "T", 40_000_000)
        };
        var boundary = Trip.Plan(pallets, "O", "T", 100, 200, speed, "A", boundaryWh, boundaryLegs);
        Eq(Trip.Outcome.Selected, boundary.Status.Value, "boundary status");
        VariantEq("F", 40_000_000, 40_000_000, 80_000_000, 40.0, 40.0, 140.0, 140.0, 160.0, 200.0,
            boundary.Selection.Value, "boundary");

        // 4a. Distance beats earlier return: K 20 km returning 120 vs A2 60 km returning 60 -> K.
        var distFirst = Trip.Plan(pallets, "O", "T", 0, 1000, speed, "A",
            new[] { Wh("K", 0, 1440, 100, "A"), Wh("A2", 0, 1440, 0, "A") },
            new[] { new L("O", "K", 10_000_000), new L("K", "T", 10_000_000), new L("O", "A2", 50_000_000), new L("A2", "T", 10_000_000) });
        Eq(Trip.Outcome.Selected, distFirst.Status.Value, "distFirst status");
        Eq("K", distFirst.Selection.Value.WarehouseId, "distFirst id");
        Eq(120.0, distFirst.Selection.Value.ReturnMinute, "distFirst return");

        // 4b. Equal distance -> earliest return (Y/A2 at 60 beat Z at 140) -> ordinal ID: A2 < Y.
        var tie = Trip.Plan(pallets, "O", "T", 0, 1000, speed, "A",
            new[] { Wh("Z", 100, 1440, 10, "A"), Wh("Y", 0, 1440, 0, "A"), Wh("A2", 0, 1440, 0, "A") },
            new[]
            {
                new L("O", "Z", 30_000_000), new L("Z", "T", 30_000_000),
                new L("O", "Y", 40_000_000), new L("Y", "T", 20_000_000),
                new L("O", "A2", 50_000_000), new L("A2", "T", 10_000_000)
            });
        Eq(Trip.Outcome.Selected, tie.Status.Value, "tie status");
        Eq(60_000_000L, tie.Selection.Value.TotalMm, "tie total");
        Eq(60.0, tie.Selection.Value.ReturnMinute, "tie return");
        Eq("A2", tie.Selection.Value.WarehouseId, "tie ordinal");

        // 5. NoStock vs Late.
        var noStock = Trip.Plan(pallets, "Baza", "Hala", 600, 720, speed, "X", typicalWh, typicalLegs);
        Eq(Trip.Outcome.NoStock, noStock.Status.Value, "noStock status");
        Eq(false, noStock.Selection.HasValue, "noStock selection");
        var late = Trip.Plan(pallets, "O", "T", 0, 50, speed, "A",
            new[] { Wh("W", 0, 1440, 5, "A") },
            new[] { new L("O", "W", 40_000_000), new L("W", "T", 40_000_000) });
        Eq(Trip.Outcome.Late, late.Status.Value, "late status");
        Eq(false, late.Selection.HasValue, "late selection");
        var closed = Trip.Plan(pallets, "O", "T", 0, 1000, speed, "A",
            new[] { Wh("W", 0, 30, 5, "A") },
            new[] { new L("O", "W", 40_000_000), new L("W", "T", 10_000_000) });
        Eq(Trip.Outcome.Late, closed.Status.Value, "closed status");
        var tight = Trip.Plan(pallets, "O", "T", 0, 84, speed, "A",
            new[] { Wh("W", 0, 1440, 5, "A") },
            new[] { new L("O", "W", 40_000_000), new L("W", "T", 40_000_000) });
        Eq(Trip.Outcome.Late, tight.Status.Value, "tight late");
        var atDeadline = Trip.Plan(pallets, "O", "T", 0, 85, speed, "A",
            new[] { Wh("W", 0, 1440, 5, "A") },
            new[] { new L("O", "W", 40_000_000), new L("W", "T", 40_000_000) });
        Eq(Trip.Outcome.Selected, atDeadline.Status.Value, "atDeadline status");
        Eq(85.0, atDeadline.Selection.Value.ReturnMinute, "atDeadline return");

        // 6. Invalid data variants.
        var okWh = new[] { Wh("W", 0, 1440, 5, "A") };
        var okLegs = new[] { new L("O", "W", 1_000_000), new L("W", "T", 1_000_000) };
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, null, "T", 0, 10, speed, "A", okWh, okLegs).Status.Value, "inv origin null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, " ", "T", 0, 10, speed, "A", okWh, okLegs).Status.Value, "inv origin blank");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, " O", "T", 0, 10, speed, "A", okWh, okLegs).Status.Value, "inv origin untrimmed");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "O", 0, 10, speed, "A", okWh, okLegs).Status.Value, "inv origin==terminal");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, null, okWh, okLegs).Status.Value, "inv class null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", -1, 10, speed, "A", okWh, okLegs).Status.Value, "inv depart");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 10, 5, speed, "A", okWh, okLegs).Status.Value, "inv deadline<depart");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, 0, "A", okWh, okLegs).Status.Value, "inv speed 0");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, -5, "A", okWh, okLegs).Status.Value, "inv speed neg");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", null, okLegs).Status.Value, "inv wh null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh, null).Status.Value, "inv legs null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new W[] { null }, okLegs).Status.Value, "inv wh elem null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh(null, 0, 10, 1, "A") }, okLegs).Status.Value, "inv wh id null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", 0, 10, 1, "A"), Wh("W", 0, 10, 1, "A") }, okLegs).Status.Value, "inv wh dup");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("O", 0, 10, 1, "A") }, okLegs).Status.Value, "inv wh id==origin");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", -1, 10, 1, "A") }, okLegs).Status.Value, "inv open neg");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", 10, 10, 1, "A") }, okLegs).Status.Value, "inv close<=open");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", 0, 10, -1, "A") }, okLegs).Status.Value, "inv issue neg");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", 0, 10, 1, (string)null) }, okLegs).Status.Value, "inv class null elem");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A",
            new W[] { new W { Id = "W", OpenMinute = 0, CloseMinute = 10, IssueMinutes = 1, BallClasses = null } }, okLegs).Status.Value, "inv classes null");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", new[] { Wh("W", 0, 10, 1, "A", "A") }, okLegs).Status.Value, "inv class dup");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh,
            new[] { new L("O", "X", 1_000_000), new L("X", "T", 1_000_000) }).Status.Value, "inv leg unknown point");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh,
            new[] { new L("O", "W", -1), new L("W", "T", 1_000_000) }).Status.Value, "inv leg neg mm");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh,
            new[] { new L("O", "O", 5), new L("O", "W", 1_000_000), new L("W", "T", 1_000_000) }).Status.Value, "inv self loop nonzero");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh,
            new[] { new L("O", "W", 1_000_000), new L("O", "W", 2_000_000), new L("W", "T", 1_000_000) }).Status.Value, "inv leg dup");
        Eq(Trip.Outcome.InvalidData, Trip.Plan(pallets, "O", "T", 0, 10, speed, "A", okWh,
            new[] { new L("O", "W", 1_000_000) }).Status.Value, "inv missing return leg");

        // 7. Repeatability and no input mutation.
        var repWh = new[] { Wh("M1", 0, 1440, 10, "TRENING"), Wh("M2", 600, 700, 15, "PRO") };
        var repLegs = new[]
        {
            new L("Baza", "M1", 10_000_000), new L("M1", "Hala", 10_000_000),
            new L("Baza", "M2", 20_000_000), new L("M2", "Hala", 20_000_000)
        };
        var r1 = Trip.Plan(pallets, "Baza", "Hala", 600, 720, speed, "PRO", repWh, repLegs);
        var r2 = Trip.Plan(pallets, "Baza", "Hala", 600, 720, speed, "PRO", repWh, repLegs);
        Eq(r1.Status.Value, r2.Status.Value, "repeat status");
        Eq(r1.Selection.Value.WarehouseId, r2.Selection.Value.WarehouseId, "repeat id");
        Eq(r1.Selection.Value.ReturnMinute, r2.Selection.Value.ReturnMinute, "repeat return");
        Eq(r1.Selection.Value.TotalMm, r2.Selection.Value.TotalMm, "repeat total");
        Eq(2, repWh.Length, "repeat wh count");
        Eq("M1", repWh[0].Id, "repeat wh0 id");
        Eq(10L, repWh[0].IssueMinutes, "repeat wh0 issue");
        Eq(1, repWh[0].BallClasses.Count, "repeat wh0 classes");
        Eq("TRENING", repWh[0].BallClasses[0], "repeat wh0 class0");
        Eq(4, repLegs.Length, "repeat legs count");
        Eq(20_000_000L, repLegs[2].Millimeters, "repeat leg2 mm");
        Eq("M2", repLegs[2].To, "repeat leg2 to");

        Console.WriteLine("PASS total assertions: " + _assertions);
        return 0;
    }
}
