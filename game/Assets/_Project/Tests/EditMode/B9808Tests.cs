using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballDockWindow;

namespace Game.Tests.EditMode
{
    // B-9808: fictional Podlasie volleyball tournament hall ramps, all times WORKING_VALUE
    // (continuous whole simulation minutes, half-open intervals [from, to)).
    public sealed class B9808Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Ramp Ramp(string id, long open, long close) =>
            new Ramp { Id = id, OpenMinute = open, CloseMinute = close };

        static readonly Ramp[] TypicalRamps =
        {
            Ramp("R1", 0, 480), Ramp("R2", 0, 600), Ramp("R3", 60, 420)
        };

        static readonly Reservation[] TypicalReservations =
        {
            new Reservation("R1", 60, 120), new Reservation("R1", 200, 260),
            new Reservation("R2", 0, 90), new Reservation("R3", 100, 140)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Choose(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Status);
            Assert.IsNull(unknownNull.Selection);

            var unknownBits = Choose((CargoFit.Feature)8, 0, 5, TypicalRamps, TypicalReservations);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Status);
            Assert.IsNull(unknownBits.Selection);

            var incompatible = Choose(CargoFit.Feature.None, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Status);
            Assert.IsNull(incompatible.Selection);

            var wrongFeature = Choose(CargoFit.Feature.Refrigeration, 0, 5, TypicalRamps, TypicalReservations);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Fit);
            Assert.IsNull(wrongFeature.Status);
            Assert.IsNull(wrongFeature.Selection);

            var compatible = Choose(Pallets, 30, 60, TypicalRamps, TypicalReservations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Selected, compatible.Status);
            Assert.IsTrue(compatible.Selection.HasValue);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, window) = Choose(Pallets, 30, 60, TypicalRamps, TypicalReservations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Selected, status);
            // R1 free from 120 (wait 90), R2 from 90 (wait 60), R3 from 140 (wait 110) -> earliest start wins.
            Assert.AreEqual(new Window("R2", 90, 150, 60), window.Value);
        }

        [Test]
        public void BoundaryTouchIsAllowedOnBothSidesAndAtClosing()
        {
            // Service ends exactly at the reservation start.
            var touchEnd = Choose(Pallets, 0, 50,
                new[] { Ramp("A", 0, 200) }, new[] { new Reservation("A", 50, 100) });
            Assert.AreEqual(Outcome.Selected, touchEnd.Status);
            Assert.AreEqual(new Window("A", 0, 50, 0), touchEnd.Selection.Value);

            // Service starts exactly at the reservation end.
            var after = Choose(Pallets, 0, 60,
                new[] { Ramp("A", 0, 200) }, new[] { new Reservation("A", 0, 40) });
            Assert.AreEqual(new Window("A", 40, 100, 40), after.Selection.Value);

            // Boundary probe: service finishes exactly at the ramp's closing minute.
            var atClose = Choose(Pallets, 0, 60,
                new[] { Ramp("A", 0, 100) }, new[] { new Reservation("A", 0, 40) });
            Assert.AreEqual(Outcome.Selected, atClose.Status);
            Assert.AreEqual(new Window("A", 40, 100, 40), atClose.Selection.Value);

            // One minute more and the same ramp is refused.
            var pastClose = Choose(Pallets, 0, 61,
                new[] { Ramp("A", 0, 100) }, new[] { new Reservation("A", 0, 40) });
            Assert.AreEqual(Outcome.Infeasible, pastClose.Status);
            Assert.IsNull(pastClose.Selection);

            // Gap between two reservations of exactly the service length, touching both.
            var gap = Choose(Pallets, 0, 10,
                new[] { Ramp("A", 0, 200) },
                new[] { new Reservation("A", 0, 10), new Reservation("A", 20, 30) });
            Assert.AreEqual(Outcome.Selected, gap.Status);
            Assert.AreEqual(new Window("A", 10, 20, 10), gap.Selection.Value);
        }

        [Test]
        public void EarliestStartWinsThenOrdinalIdTieBreak()
        {
            var ramps = new[] { Ramp("b", 0, 100), Ramp("A", 0, 100), Ramp("c", 20, 100) };
            var result = Choose(Pallets, 10, 20, ramps, new Reservation[0]);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(new Window("A", 10, 30, 0), result.Selection.Value);

            // Later opening can win when it gives an earlier start.
            var ramps2 = new[] { Ramp("z", 0, 100), Ramp("a", 40, 100) };
            var blocks2 = new[] { new Reservation("z", 0, 50) };
            var result2 = Choose(Pallets, 0, 20, ramps2, blocks2);
            Assert.AreEqual(new Window("a", 40, 60, 40), result2.Selection.Value);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var one = new[] { Ramp("A", 0, 100) };
            var empty = new Reservation[0];
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, -1, 5, one, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 0, one, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, -5, one, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 5, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 5, one, null).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new Ramp[] { null }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp(null, 0, 100) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp(" ", 0, 100) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp(" A", 0, 100) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp("A", 0, 100), Ramp("A", 0, 200) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp("A", -1, 100) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp("A", 100, 100) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp("A", 200, 100) }, empty).Status);
            // Invalid data is reported even when the window is fine; selection stays null.
            var bad = Choose(Pallets, 0, 5, one, empty);
            Assert.AreEqual(Outcome.Selected, bad.Status);
            Assert.AreEqual(Outcome.InvalidData,
                Choose(Pallets, 0, 5, new[] { Ramp("A", 0, 100), Ramp("A", 0, 100) },
                    new[] { new Reservation("A", 1, 2) }).Status);
        }

        [Test]
        public void RejectsInvalidReservationsEvenOutsideWindow()
        {
            var one = new[] { Ramp("A", 0, 100) };
            foreach (var bad in new[]
            {
                new Reservation("B", 8, 9), new Reservation("", 1, 2),
                new Reservation(" ", 1, 2), new Reservation("A", -1, 1),
                new Reservation("A", 8, 8), new Reservation("A", 9, 8)
            })
            {
                var result = Choose(Pallets, 0, 5, one, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void ReportsInfeasibleWhenNoGapFitsAndNeverOverflows()
        {
            var shortRamp = new[] { Ramp("A", 0, 30) };
            var result = Choose(Pallets, 0, 60, shortRamp, new Reservation[0]);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Selection);

            Assert.AreEqual(Outcome.Infeasible,
                Choose(Pallets, 0, 5, new Ramp[0], new Reservation[0]).Status);

            // Gaps shorter than the service are not summed.
            var blocks = new[] { new Reservation("A", 4, 6), new Reservation("A", 10, 12) };
            Assert.AreEqual(Outcome.Infeasible,
                Choose(Pallets, 0, 5, new[] { Ramp("A", 0, 16) }, blocks).Status);

            const long end = long.MaxValue;
            Assert.AreEqual(Outcome.Infeasible,
                Choose(Pallets, end - 1, 2, new[] { Ramp("A", 0, end) }, new Reservation[0]).Status);
            var atEdge = Choose(Pallets, end - 1, 1, new[] { Ramp("A", 0, end) }, new Reservation[0]);
            Assert.AreEqual(Outcome.Selected, atEdge.Status);
            Assert.AreEqual(new Window("A", end - 1, end, 0), atEdge.Selection.Value);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var ramps = new[] { Ramp("R1", 0, 480), Ramp("R2", 0, 600) };
            var blocks = new[]
            {
                new Reservation("R1", 18, 30), new Reservation("R1", 5, 20),
                new Reservation("R2", 0, 90)
            };
            var rampsCopy = (Ramp[])ramps.Clone();
            var blocksCopy = (Reservation[])blocks.Clone();

            var first = Choose(Pallets, 10, 10, ramps, blocks);
            var second = Choose(Pallets, 10, 10, ramps, blocks);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Selection, second.Selection);
            // R1: merged blocks [5,20) and [18,30) push start to 30; R2 is busy until 90.
            Assert.AreEqual(new Window("R1", 30, 40, 20), first.Selection.Value);

            // Reversing the input keeps the same selection (event order only matters within a minute).
            var revRamps = (Ramp[])ramps.Clone();
            var revBlocks = (Reservation[])blocks.Clone();
            Array.Reverse(revRamps);
            Array.Reverse(revBlocks);
            var third = Choose(Pallets, 10, 10, revRamps, revBlocks);
            Assert.AreEqual(first.Selection, third.Selection);

            CollectionAssert.AreEqual(rampsCopy, ramps);
            CollectionAssert.AreEqual(blocksCopy, blocks);
            Assert.AreEqual(0, ramps[0].OpenMinute);
            Assert.AreEqual(480, ramps[0].CloseMinute);
        }
    }
}
