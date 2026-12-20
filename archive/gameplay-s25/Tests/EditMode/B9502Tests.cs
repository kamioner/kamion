using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Cells = Game.Gameplay.PotteryRunCells;
using Orientation = Game.Gameplay.PotteryRunCells.Orientation;
using Status = Game.Gameplay.PotteryRunCells.Status;
using Tray = Game.Gameplay.PotteryRunCells.Tray;
using Mug = Game.Gameplay.PotteryRunCells.Mug;
using Request = Game.Gameplay.PotteryRunCells.Request;
using CellPlan = Game.Gameplay.PotteryRunCells.CellPlan;

namespace Game.Tests.EditMode
{
    public sealed class B9502Tests
    {
        // WORKING_VALUE: wymiary tac, kubka i przegród w mm z fikcyjnego zlecenia.
        private static readonly Mug Cup = new Mug(80, 30); // korpus 80 mm, ucho +30 mm -> szerokość 110 mm
        private const long Divider = 10; // przegroda 10 mm między sąsiednimi komórkami
        private static readonly Tray[] Trays =
        {
            new Tray("T1", 300, 200),
            new Tray("T2", 230, 110),
            new Tray("T3", 229, 110),
            new Tray("T4", 50, 50),
        };

        [Test]
        public void TypicalTrayPicksTheBetterOrientation()
        {
            var requests = new[] { new Request("T1", Orientation.HandleAlongWidth) };
            var result = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Fitted, result.State);
            Assert.AreEqual(1, result.Plans.Count);
            // HandleAlongLength: 300 -> 2 kolumny po 110 mm, 200 -> 2 rzędy po 80 mm (z przegrodami) = 4.
            // HandleAlongWidth: 300 -> 3 kolumny po 80 mm, 200 -> 1 rząd po 110 mm = 3. Wygrywa 4.
            Assert.AreEqual(("T1", 4L, Orientation.HandleAlongLength, 2L, 2L), Plan(result.Plans[0]));
        }

        [Test]
        public void ExactBoundaryFitsAndTieKeepsInputOrientation()
        {
            // Granica: 230 = 2*110 + 1*10 dokładnie, więc mieszczą się 2 komórki wzdłuż długości.
            // Druga orientacja też daje 2, więc remis zachowuje orientację wejściową.
            var requests = new[] { new Request("T2", Orientation.HandleAlongLength) };
            var result = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, requests);
            Assert.AreEqual(Status.Fitted, result.State);
            Assert.AreEqual(("T2", 2L, Orientation.HandleAlongLength, 2L, 1L), Plan(result.Plans[0]));
            // Pojedyncza komórka (110 mm na 110 mm) nie wymaga przegrody: 1 rząd mimo divider=10.

            // O 1 mm mniej (T3 = 229): wzdłuż długości mieści się tylko 1 komórka szeroka na 110 mm,
            // więc wygrywa orientacja HandleAlongWidth (2 kolumny po 80 mm).
            var fewer = new[] { new Request("T3", Orientation.HandleAlongLength) };
            var result3 = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, fewer);
            Assert.AreEqual(("T3", 2L, Orientation.HandleAlongWidth, 2L, 1L), Plan(result3.Plans[0]));
        }

        [Test]
        public void CargoFitVerdictsPrecedeEverything()
        {
            var requests = new[] { new Request("T1", Orientation.HandleAlongLength) };

            var unknown = Cells.Calculate(null, Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.IsNull(unknown.Plans);

            var undefined = Cells.Calculate((CargoFit.Feature)8, Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Unknown, undefined.Fit);
            Assert.IsNull(undefined.Plans);

            var incompatible = Cells.Calculate(CargoFit.Feature.None, Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Status.CargoBlocked, incompatible.State);
            Assert.IsNull(incompatible.Plans);

            var compatible = Cells.Calculate(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Status.Fitted, compatible.State);
            Assert.IsNotNull(compatible.Plans);
        }

        [Test]
        public void InvalidDataHasNoPlans()
        {
            var requests = new[] { new Request("T1", Orientation.HandleAlongLength) };
            var fit = CargoFit.Feature.Pallets;

            Invalid(Cells.Calculate(fit, null, Cup, Divider, requests));
            Invalid(Cells.Calculate(fit, Trays, Cup, Divider, null));
            Invalid(Cells.Calculate(fit, Trays, new Mug(0, 30), Divider, requests));
            Invalid(Cells.Calculate(fit, Trays, new Mug(80, -1), Divider, requests));
            Invalid(Cells.Calculate(fit, Trays, new Mug(1, long.MaxValue), Divider, requests));
            Invalid(Cells.Calculate(fit, Trays, Cup, -1, requests));
            Invalid(Cells.Calculate(fit, new[] { new Tray("T1", 0, 200) }, Cup, Divider, requests));
            Invalid(Cells.Calculate(fit, new[] { new Tray("T1", 300, -5) }, Cup, Divider, requests));
            Invalid(Cells.Calculate(fit, new[] { new Tray(" ", 300, 200) }, Cup, Divider, requests));
            Invalid(Cells.Calculate(fit, new[] { new Tray("T1", 300, 200), new Tray("T1", 100, 100) },
                Cup, Divider, requests));
            Invalid(Cells.Calculate(fit, Trays, Cup, Divider,
                new[] { new Request("Brak", Orientation.HandleAlongLength) }));
            Invalid(Cells.Calculate(fit, Trays, Cup, Divider,
                new[] { new Request(null, Orientation.HandleAlongLength) }));
            // Przepełnienie wyniku: taca long.MaxValue x long.MaxValue, kubek 1 mm -> pojemność poza Int64.
            var huge = new[] { new Tray("H", long.MaxValue, long.MaxValue) };
            var hugeReq = new[] { new Request("H", Orientation.HandleAlongLength) };
            Invalid(Cells.Calculate(fit, huge, new Mug(1, 0), 0, hugeReq));
        }

        [Test]
        public void MugTooBigForTrayIsNoSolutionNotInvalidData()
        {
            var requests = new[] { new Request("T4", Orientation.HandleAlongWidth) };
            var result = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.NoSolution, result.State);
            Assert.AreEqual(1, result.Plans.Count);
            // Obie orientacje dają 0; remis zerowej pojemności zachowuje orientację wejściową.
            Assert.AreEqual(("T4", 0L, Orientation.HandleAlongWidth, 0L, 0L), Plan(result.Plans[0]));
        }

        [Test]
        public void RepeatCallsAreDeterministicAndKeepRequestOrder()
        {
            var requests = new[]
            {
                new Request("T3", Orientation.HandleAlongLength),
                new Request("T1", Orientation.HandleAlongWidth),
                new Request("T2", Orientation.HandleAlongWidth),
            };
            var first = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, requests);
            var second = Cells.Calculate(CargoFit.Feature.Pallets, Trays, Cup, Divider, requests);
            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.Plans.Count, second.Plans.Count);
            for (int i = 0; i < first.Plans.Count; i++)
                Assert.AreEqual(Plan(first.Plans[i]), Plan(second.Plans[i]));
            // Kolejność plans = kolejność zdarzeń.
            Assert.AreEqual("T3", first.Plans[0].TrayId);
            Assert.AreEqual("T1", first.Plans[1].TrayId);
            Assert.AreEqual("T2", first.Plans[2].TrayId);
            // Remis na T2 przy preferowanej HandleAlongWidth zachowuje wejście.
            Assert.AreEqual(("T2", 2L, Orientation.HandleAlongWidth, 2L, 1L), Plan(first.Plans[2]));
        }

        [Test]
        public void InputsAreNotMutated()
        {
            var trays = new[]
            {
                new Tray("T1", 300, 200),
                new Tray("T2", 230, 110),
            };
            var requests = new[]
            {
                new Request("T1", Orientation.HandleAlongWidth),
                new Request("T2", Orientation.HandleAlongLength),
            };
            var traysCopy = (Tray[])trays.Clone();
            var requestsCopy = (Request[])requests.Clone();
            var mug = Cup;
            const long divider = Divider;

            var result = Cells.Calculate(CargoFit.Feature.Pallets, trays, mug, divider, requests);
            Assert.AreEqual(Status.Fitted, result.State);

            CollectionAssert.AreEqual(traysCopy, trays);
            CollectionAssert.AreEqual(requestsCopy, requests);
            Assert.AreEqual(Cup, mug);
            Assert.AreEqual(Divider, divider);
        }

        private static (string, long, Orientation, long, long) Plan(CellPlan plan) =>
            (plan.TrayId, plan.Capacity, plan.Chosen, plan.Columns, plan.Rows);

        private static void Invalid((CargoFit.Verdict Fit, Status State, IReadOnlyList<CellPlan> Plans) r)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Status.InvalidData, r.State);
            Assert.IsNull(r.Plans);
        }
    }
}
