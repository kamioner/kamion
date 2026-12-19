using System;
using Game.Gameplay;
using static Game.Gameplay.TableTennisDockChoice;

namespace Game.Tests
{
    // Offline equivalent of Game.Tests.EditMode.B9707Tests (no NUnit).
    public static class Program
    {
        static int count;

        static void Equal<T>(T expected, T actual)
        {
            if (!object.Equals(expected, actual))
                throw new Exception("Expected " + expected + ", got " + actual);
            count++;
        }

        static void True(bool condition, string what)
        {
            if (!condition) throw new Exception("Expected true: " + what);
            count++;
        }

        static void Null(object value)
        {
            if (value != null) throw new Exception("Expected null, got " + value);
            count++;
        }

        static Dock Ramp(string id, long open, long close) =>
            new Dock { Id = id, OpenMinute = open, CloseMinute = close };

        static readonly Dock[] TypicalDocks =
        {
            Ramp("R1", 0, 480), Ramp("R2", 0, 600), Ramp("R3", 60, 420)
        };

        static readonly Reservation[] TypicalReservations =
        {
            new Reservation("R1", 60, 120), new Reservation("R1", 200, 260),
            new Reservation("R2", 0, 90), new Reservation("R3", 100, 140)
        };

        static void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Choose(null, -1, 0, null, null);
            Equal(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Null(unknownNull.Status);
            Null(unknownNull.Selection);

            var unknownBits = Choose((CargoFit.Feature)8, 0, 5, TypicalDocks, TypicalReservations);
            Equal(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Null(unknownBits.Status);

            var incompatible = Choose(CargoFit.Feature.None, -1, 0, null, null);
            Equal(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Null(incompatible.Status);
            Null(incompatible.Selection);

            var compatible = Choose(CargoFit.Feature.Pallets, 30, 60, TypicalDocks, TypicalReservations);
            Equal(CargoFit.Verdict.Compatible, compatible.Fit);
            Equal(Outcome.Selected, compatible.Status);
        }

        static void SettlesTypicalScenarioExactly()
        {
            var (fit, status, choice) = Choose(CargoFit.Feature.Pallets, 30, 60, TypicalDocks, TypicalReservations);
            Equal(CargoFit.Verdict.Compatible, fit);
            Equal(Outcome.Selected, status);
            Equal(new Choice("R2", 90, 150, 60), choice.Value);
        }

        static void BoundaryTouchIsAllowedOnBothSidesAndAtClosing()
        {
            var docks = new[] { Ramp("A", 0, 200) };
            var touchEnd = Choose(CargoFit.Feature.Pallets, 0, 50, docks, new[] { new Reservation("A", 50, 100) });
            Equal(Outcome.Selected, touchEnd.Status);
            Equal(new Choice("A", 0, 50, 0), touchEnd.Selection.Value);

            var after = Choose(CargoFit.Feature.Pallets, 0, 60, new[] { Ramp("A", 0, 200) },
                new[] { new Reservation("A", 0, 40) });
            Equal(new Choice("A", 40, 100, 40), after.Selection.Value);

            var atClose = Choose(CargoFit.Feature.Pallets, 0, 60, new[] { Ramp("A", 0, 100) },
                new[] { new Reservation("A", 0, 40) });
            Equal(Outcome.Selected, atClose.Status);
            Equal(new Choice("A", 40, 100, 40), atClose.Selection.Value);

            var gap = Choose(CargoFit.Feature.Pallets, 0, 10, docks,
                new[] { new Reservation("A", 0, 10), new Reservation("A", 20, 30) });
            Equal(Outcome.Selected, gap.Status);
            Equal(new Choice("A", 10, 20, 10), gap.Selection.Value);
        }

        static void EarliestStartWinsThenOrdinalIdTieBreak()
        {
            var docks = new[] { Ramp("b", 0, 100), Ramp("A", 0, 100), Ramp("c", 20, 100) };
            var result = Choose(CargoFit.Feature.Pallets, 10, 20, docks, new Reservation[0]);
            Equal(new Choice("A", 10, 30, 0), result.Selection.Value);

            var docks2 = new[] { Ramp("z", 0, 100), Ramp("a", 40, 100) };
            var result2 = Choose(CargoFit.Feature.Pallets, 0, 20, docks2, new[] { new Reservation("z", 0, 50) });
            Equal(new Choice("a", 40, 60, 40), result2.Selection.Value);
        }

        static void RejectsInvalidData()
        {
            var one = new[] { Ramp("A", 0, 100) };
            var empty = new Reservation[0];
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, -1, 5, one, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 0, one, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, -5, one, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, null, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, one, null).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new Dock[] { null }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp(null, 0, 100) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp(" ", 0, 100) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp(" A", 0, 100) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5,
                new[] { Ramp("A", 0, 100), Ramp("A", 0, 200) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp("A", -1, 100) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp("A", 100, 100) }, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp("A", 200, 100) }, empty).Status);
            Equal(Outcome.Selected, Choose(CargoFit.Feature.Pallets, 0, 5, one, empty).Status);
            Equal(Outcome.InvalidData, Choose(CargoFit.Feature.Pallets, 0, 5,
                new[] { Ramp("A", 0, 100), Ramp("A", 0, 100) }, new[] { new Reservation("A", 1, 2) }).Status);
        }

        static void RejectsInvalidReservationsEvenOutsideWindow()
        {
            var one = new[] { Ramp("A", 0, 100) };
            Reservation[] bads =
            {
                new Reservation("B", 8, 9), new Reservation("", 1, 2),
                new Reservation(" ", 1, 2), new Reservation("A", -1, 1),
                new Reservation("A", 8, 8), new Reservation("A", 9, 8)
            };
            foreach (var bad in bads)
            {
                var result = Choose(CargoFit.Feature.Pallets, 0, 5, one, new[] { bad });
                Equal(Outcome.InvalidData, result.Status);
                Null(result.Selection);
            }
        }

        static void ReportsInfeasibleWhenNoGapFitsAndNeverOverflows()
        {
            var result = Choose(CargoFit.Feature.Pallets, 0, 60, new[] { Ramp("A", 0, 30) }, new Reservation[0]);
            Equal(Outcome.Infeasible, result.Status);
            Null(result.Selection);

            Equal(Outcome.Infeasible,
                Choose(CargoFit.Feature.Pallets, 0, 5, new Dock[0], new Reservation[0]).Status);

            var blocks = new[] { new Reservation("A", 4, 6), new Reservation("A", 10, 12) };
            Equal(Outcome.Infeasible,
                Choose(CargoFit.Feature.Pallets, 0, 5, new[] { Ramp("A", 0, 16) }, blocks).Status);

            const long end = long.MaxValue;
            Equal(Outcome.Infeasible, Choose(CargoFit.Feature.Pallets, end - 1, 2,
                new[] { Ramp("A", 0, end) }, new Reservation[0]).Status);
            var atEdge = Choose(CargoFit.Feature.Pallets, end - 1, 1,
                new[] { Ramp("A", 0, end) }, new Reservation[0]);
            Equal(Outcome.Selected, atEdge.Status);
            Equal(new Choice("A", end - 1, end, 0), atEdge.Selection.Value);
        }

        static void IsRepeatableAndLeavesInputsUnchanged()
        {
            var docks = new[] { Ramp("R1", 0, 480), Ramp("R2", 0, 600) };
            var blocks = new[]
            {
                new Reservation("R1", 18, 30), new Reservation("R1", 5, 20),
                new Reservation("R2", 0, 90)
            };
            var docksCopy = (Dock[])docks.Clone();
            var blocksCopy = (Reservation[])blocks.Clone();

            var first = Choose(CargoFit.Feature.Pallets, 10, 10, docks, blocks);
            var second = Choose(CargoFit.Feature.Pallets, 10, 10, docks, blocks);

            Equal(first.Fit, second.Fit);
            Equal(first.Status, second.Status);
            Equal(first.Selection, second.Selection);
            Equal(new Choice("R1", 30, 40, 20), first.Selection.Value);
            True(docks.Length == docksCopy.Length, "docks length");
            for (int i = 0; i < docks.Length; i++)
            {
                True(object.ReferenceEquals(docks[i], docksCopy[i]), "dock ref " + i);
                Equal(docksCopy[i].OpenMinute, docks[i].OpenMinute);
                Equal(docksCopy[i].CloseMinute, docks[i].CloseMinute);
                Equal(docksCopy[i].Id, docks[i].Id);
            }
            True(blocks.Length == blocksCopy.Length, "blocks length");
            for (int i = 0; i < blocks.Length; i++)
                Equal(blocksCopy[i], blocks[i]);
        }

        public static void Main()
        {
            CargoGatePrecedesValidationAndCoversAllVerdicts(); Console.WriteLine("PASS CargoGatePrecedesValidationAndCoversAllVerdicts");
            SettlesTypicalScenarioExactly(); Console.WriteLine("PASS SettlesTypicalScenarioExactly");
            BoundaryTouchIsAllowedOnBothSidesAndAtClosing(); Console.WriteLine("PASS BoundaryTouchIsAllowedOnBothSidesAndAtClosing");
            EarliestStartWinsThenOrdinalIdTieBreak(); Console.WriteLine("PASS EarliestStartWinsThenOrdinalIdTieBreak");
            RejectsInvalidData(); Console.WriteLine("PASS RejectsInvalidData");
            RejectsInvalidReservationsEvenOutsideWindow(); Console.WriteLine("PASS RejectsInvalidReservationsEvenOutsideWindow");
            ReportsInfeasibleWhenNoGapFitsAndNeverOverflows(); Console.WriteLine("PASS ReportsInfeasibleWhenNoGapFitsAndNeverOverflows");
            IsRepeatableAndLeavesInputsUnchanged(); Console.WriteLine("PASS IsRepeatableAndLeavesInputsUnchanged");
            Console.WriteLine("PASS " + count + " assertions");
        }
    }
}
