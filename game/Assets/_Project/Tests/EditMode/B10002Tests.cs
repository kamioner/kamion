using System;
using Game.Gameplay;
using NUnit.Framework;
using MountingStandard = Game.Gameplay.CurlingHandleSet.MountingStandard;
using HandleBox = Game.Gameplay.CurlingHandleSet.HandleBox;
using SheetRequest = Game.Gameplay.CurlingHandleSet.SheetRequest;
using HandleCounts = Game.Gameplay.CurlingHandleSet.HandleCounts;
using HandleSide = Game.Gameplay.CurlingHandleSet.HandleSide;
using Outcome = Game.Gameplay.CurlingHandleSet.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional curling tournament handle boxes, standards and sheet requirements.
    public class B10002Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void AssemblesTypicalMultiStandardInventoryWithLeftovers()
        {
            var standards = new[]
            {
                new MountingStandard("std-b", "yellow", "blue"),
                new MountingStandard("std-a", "red", "yellow")
            };
            var boxes = new[]
            {
                new HandleBox("box-3", "std-a", 5, 4, 4, 6),
                new HandleBox("box-1", "std-a", 4, 4, 5, 3),
                new HandleBox("box-2", "std-b", 3, 2, 2, 4)
            };
            var sheets = new[]
            {
                new SheetRequest("sheet-2", "std-a", 4),
                new SheetRequest("sheet-1", "std-b", 2),
                new SheetRequest("sheet-3", "std-a", 3)
            };

            var eval = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(0, eval.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Complete, eval.Status);
            Assert.IsNotNull(eval.Output);

            var report = eval.Output;
            Assert.AreEqual(10L, report.TotalMaxCompleteSets);
            Assert.AreEqual(9L, report.TotalRequiredSets);
            Assert.AreEqual(9L, report.TotalAssignedSets);
            Assert.AreEqual(0L, report.TotalMissingSets);
            Assert.AreEqual(2, report.Standards.Count);

            var stdA = report.Standards[0];
            Assert.AreEqual("std-a", stdA.StandardId);
            Assert.AreEqual("red", stdA.ColorA);
            Assert.AreEqual("yellow", stdA.ColorB);
            Assert.AreEqual(2, stdA.BoxCount);
            Assert.AreEqual(new HandleCounts(9, 8, 9, 9), stdA.Available);
            Assert.AreEqual(8L, stdA.MaxCompleteSets);
            Assert.AreEqual(new HandleCounts(1, 0, 1, 1), stdA.RemainingAfterMax);
            Assert.AreEqual(7L, stdA.RequiredSets);
            Assert.AreEqual(7L, stdA.AssignedSets);
            Assert.AreEqual(0L, stdA.MissingSets);
            Assert.AreEqual(1L, stdA.UnassignedCompleteSets);
            Assert.AreEqual(new HandleCounts(2, 1, 2, 2), stdA.RemainingAfterAllocation);
            Assert.AreEqual(4, stdA.ByType.Count);
            Assert.AreEqual("red", stdA.ByType[0].Color);
            Assert.AreEqual(HandleSide.Left, stdA.ByType[0].Side);
            Assert.AreEqual(1L, stdA.ByType[0].RemainingAfterMax);
            Assert.AreEqual(2L, stdA.ByType[0].RemainingAfterAllocation);
            Assert.AreEqual("red", stdA.ByType[1].Color);
            Assert.AreEqual(HandleSide.Right, stdA.ByType[1].Side);
            Assert.AreEqual(0L, stdA.ByType[1].RemainingAfterMax);
            Assert.AreEqual("yellow", stdA.ByType[2].Color);
            Assert.AreEqual(HandleSide.Left, stdA.ByType[2].Side);
            Assert.AreEqual(1L, stdA.ByType[2].RemainingAfterMax);
            Assert.AreEqual("yellow", stdA.ByType[3].Color);
            Assert.AreEqual(HandleSide.Right, stdA.ByType[3].Side);
            Assert.AreEqual(1L, stdA.ByType[3].RemainingAfterMax);

            var stdB = report.Standards[1];
            Assert.AreEqual("std-b", stdB.StandardId);
            Assert.AreEqual(new HandleCounts(3, 2, 2, 4), stdB.Available);
            Assert.AreEqual(2L, stdB.MaxCompleteSets);
            Assert.AreEqual(new HandleCounts(1, 0, 0, 2), stdB.RemainingAfterMax);
            Assert.AreEqual(2L, stdB.AssignedSets);
            Assert.AreEqual(0L, stdB.UnassignedCompleteSets);
            Assert.AreEqual("blue", stdB.ByType[0].Color);
            Assert.AreEqual(HandleSide.Left, stdB.ByType[0].Side);
            Assert.AreEqual(0L, stdB.ByType[0].RemainingAfterMax);
            Assert.AreEqual("blue", stdB.ByType[1].Color);
            Assert.AreEqual(HandleSide.Right, stdB.ByType[1].Side);
            Assert.AreEqual(2L, stdB.ByType[1].RemainingAfterMax);
            Assert.AreEqual("yellow", stdB.ByType[2].Color);
            Assert.AreEqual(HandleSide.Left, stdB.ByType[2].Side);
            Assert.AreEqual(1L, stdB.ByType[2].RemainingAfterMax);

            Assert.AreEqual(3, report.Sheets.Count);
            Assert.AreEqual("sheet-2", report.Sheets[0].SheetId);
            Assert.AreEqual(4L, report.Sheets[0].AssignedSets);
            Assert.IsTrue(report.Sheets[0].Fulfilled);
            Assert.AreEqual("sheet-1", report.Sheets[1].SheetId);
            Assert.AreEqual(2L, report.Sheets[1].AssignedSets);
            Assert.IsTrue(report.Sheets[1].Fulfilled);
            Assert.AreEqual("sheet-3", report.Sheets[2].SheetId);
            Assert.AreEqual(3L, report.Sheets[2].AssignedSets);
            Assert.IsTrue(report.Sheets[2].Fulfilled);
        }

        [Test]
        public void SingleMissingHandleInBoxLimitsSetAndMarksInfeasible()
        {
            var standards = new[] { new MountingStandard("M8", "red", "yellow") };
            var singleBox = new[] { new HandleBox("box-1", "M8", 8, 8, 8, 7) };
            var sheets = new[] { new SheetRequest("S-01", "M8", 8) };

            var eval = CurlingHandleSet.Evaluate(Pallets, standards, singleBox, sheets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);
            Assert.IsNotNull(eval.Output);
            Assert.AreEqual(7L, eval.Output.TotalMaxCompleteSets);
            Assert.AreEqual(7L, eval.Output.TotalAssignedSets);
            Assert.AreEqual(1L, eval.Output.TotalMissingSets);

            var std = eval.Output.Standards[0];
            Assert.AreEqual(new HandleCounts(1, 1, 1, 0), std.RemainingAfterMax);
            Assert.AreEqual(new HandleCounts(1, 1, 1, 0), std.RemainingAfterAllocation);

            var sheet = eval.Output.Sheets[0];
            Assert.AreEqual(8L, sheet.RequiredSets);
            Assert.AreEqual(7L, sheet.AssignedSets);
            Assert.AreEqual(1L, sheet.MissingSets);
            Assert.IsFalse(sheet.Fulfilled);
        }

        [Test]
        public void SpareHandleFromSecondBoxOfSameStandardCompletesSet()
        {
            var standards = new[] { new MountingStandard("M8", "red", "yellow") };
            var boxes = new[]
            {
                new HandleBox("box-1", "M8", 8, 8, 8, 7),
                new HandleBox("box-2", "M8", 0, 0, 0, 1)
            };
            var sheets = new[] { new SheetRequest("S-01", "M8", 8) };

            var eval = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);
            Assert.AreEqual(Outcome.Complete, eval.Status);
            Assert.AreEqual(8L, eval.Output.TotalMaxCompleteSets);
            Assert.AreEqual(8L, eval.Output.TotalAssignedSets);
            Assert.AreEqual(0L, eval.Output.TotalMissingSets);
            Assert.AreEqual(new HandleCounts(0, 0, 0, 0), eval.Output.Standards[0].RemainingAfterMax);
            Assert.IsTrue(eval.Output.Sheets[0].Fulfilled);
        }

        [Test]
        public void NeverMixesDifferentMountingStandards()
        {
            var standards = new[]
            {
                new MountingStandard("M8", "red", "yellow"),
                new MountingStandard("M10", "red", "yellow")
            };
            var boxes = new[]
            {
                new HandleBox("box-m8", "M8", 4, 4, 4, 3),
                new HandleBox("box-m10", "M10", 0, 0, 0, 1)
            };
            var sheets = new[] { new SheetRequest("S-01", "M8", 4) };

            var eval = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);
            Assert.AreEqual(3L, eval.Output.TotalMaxCompleteSets);
            Assert.AreEqual(3L, eval.Output.TotalAssignedSets);
            Assert.AreEqual(1L, eval.Output.TotalMissingSets);
            Assert.AreEqual("M10", eval.Output.Standards[0].StandardId);
            Assert.AreEqual(0L, eval.Output.Standards[0].MaxCompleteSets);
            Assert.AreEqual(new HandleCounts(0, 0, 0, 1), eval.Output.Standards[0].RemainingAfterMax);
            Assert.AreEqual("M8", eval.Output.Standards[1].StandardId);
            Assert.AreEqual(3L, eval.Output.Standards[1].MaxCompleteSets);
            Assert.AreEqual(new HandleCounts(1, 1, 1, 0), eval.Output.Standards[1].RemainingAfterMax);
        }

        [Test]
        public void PreservesSheetEventOrderAndBreaksStandardTiesOrdinal()
        {
            var standards = new[]
            {
                new MountingStandard("a", "red", "yellow"),
                new MountingStandard("Z", "red", "yellow")
            };
            var boxes = new[]
            {
                new HandleBox("box-a", "a", 5, 5, 5, 5),
                new HandleBox("box-Z", "Z", 1, 1, 1, 1)
            };
            var sheets = new[]
            {
                new SheetRequest("S-first", "a", 4),
                new SheetRequest("S-second", "a", 3)
            };

            var eval = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);
            Assert.AreEqual(Outcome.Infeasible, eval.Status);
            Assert.AreEqual("Z", eval.Output.Standards[0].StandardId);
            Assert.AreEqual("a", eval.Output.Standards[1].StandardId);
            Assert.AreEqual("S-first", eval.Output.Sheets[0].SheetId);
            Assert.AreEqual(4L, eval.Output.Sheets[0].AssignedSets);
            Assert.AreEqual(0L, eval.Output.Sheets[0].MissingSets);
            Assert.AreEqual("S-second", eval.Output.Sheets[1].SheetId);
            Assert.AreEqual(1L, eval.Output.Sheets[1].AssignedSets);
            Assert.AreEqual(2L, eval.Output.Sheets[1].MissingSets);
        }

        [Test]
        public void ChecksCargoFitBeforeValidation()
        {
            var unknownNull = CurlingHandleSet.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.Unknown, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = CurlingHandleSet.Evaluate((CargoFit.Feature)128, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Unknown, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = CurlingHandleSet.Evaluate(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(1, incompatible.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, incompatible.MissingFeatures[0]);
            Assert.IsNull(incompatible.Output);

            var compatible = CurlingHandleSet.Evaluate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<MountingStandard>(),
                Array.Empty<HandleBox>(),
                Array.Empty<SheetRequest>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Complete, compatible.Status);
            Assert.IsNotNull(compatible.Output);
            Assert.AreEqual(0L, compatible.Output.TotalMaxCompleteSets);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndOverflows()
        {
            var validStandards = new[] { new MountingStandard("M8", "red", "yellow") };
            var validBoxes = new[] { new HandleBox("box-1", "M8", 2, 2, 2, 2) };
            var validSheets = new[] { new SheetRequest("S-01", "M8", 1) };

            AssertInvalid(CurlingHandleSet.Evaluate(Pallets, null, validBoxes, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(Pallets, validStandards, null, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(Pallets, validStandards, validBoxes, null));

            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, new[] { new MountingStandard(" M8", "red", "yellow") }, validBoxes, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, new[] { new MountingStandard("M8", "red", "red") }, validBoxes, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, new[] { new MountingStandard("M8", " ", "yellow") }, validBoxes, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, new[] { validStandards[0], validStandards[0] }, validBoxes, validSheets));

            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { new HandleBox("box-1", "UNKNOWN", 1, 1, 1, 1) }, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { validBoxes[0], validBoxes[0] }, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { new HandleBox("box-1", "M8", -1, 1, 1, 1) }, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { new HandleBox("box-1", "M8", 1, -1, 1, 1) }, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { new HandleBox("box-1", "M8", 1, 1, -1, 1) }, validSheets));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, new[] { new HandleBox("box-1", "M8", 1, 1, 1, -1) }, validSheets));

            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, validBoxes, new[] { new SheetRequest("S-01", "UNKNOWN", 1) }));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, validBoxes, new[] { validSheets[0], validSheets[0] }));
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets, validStandards, validBoxes, new[] { new SheetRequest("S-01", "M8", -1) }));

            // Box count sum overflow.
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets,
                validStandards,
                new[]
                {
                    new HandleBox("box-1", "M8", long.MaxValue, 1, 1, 1),
                    new HandleBox("box-2", "M8", 1, 0, 0, 0)
                },
                Array.Empty<SheetRequest>()));

            // Global MaxCompleteSets sum overflow across standards.
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets,
                new[]
                {
                    new MountingStandard("M8", "red", "yellow"),
                    new MountingStandard("M10", "blue", "green")
                },
                new[]
                {
                    new HandleBox("box-1", "M8", long.MaxValue, long.MaxValue, long.MaxValue, long.MaxValue),
                    new HandleBox("box-2", "M10", 1, 1, 1, 1)
                },
                Array.Empty<SheetRequest>()));

            // Sheet RequiredSets sum overflow.
            AssertInvalid(CurlingHandleSet.Evaluate(
                Pallets,
                validStandards,
                validBoxes,
                new[]
                {
                    new SheetRequest("S-01", "M8", long.MaxValue),
                    new SheetRequest("S-02", "M8", 1)
                }));
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputsAndAllowsZeroSheet()
        {
            var standards = new[]
            {
                new MountingStandard("M10", "blue", "green"),
                new MountingStandard("M8", "red", "yellow")
            };
            var boxes = new[]
            {
                new HandleBox("box-b", "M8", 3, 4, 3, 5),
                new HandleBox("box-a", "M8", 2, 1, 2, 0),
                new HandleBox("box-c", "M10", 1, 1, 1, 1)
            };
            var sheets = new[]
            {
                new SheetRequest("S-idle", "M10", 0),
                new SheetRequest("S-main", "M8", 4)
            };

            var standardsCopy = (MountingStandard[])standards.Clone();
            var boxesCopy = (HandleBox[])boxes.Clone();
            var sheetsCopy = (SheetRequest[])sheets.Clone();

            var first = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);
            var second = CurlingHandleSet.Evaluate(Pallets, standards, boxes, sheets);

            CollectionAssert.AreEqual(standardsCopy, standards);
            CollectionAssert.AreEqual(boxesCopy, boxes);
            CollectionAssert.AreEqual(sheetsCopy, sheets);

            Assert.AreEqual(Outcome.Complete, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalMaxCompleteSets, second.Output.TotalMaxCompleteSets);
            Assert.AreEqual(first.Output.TotalAssignedSets, second.Output.TotalAssignedSets);
            Assert.AreEqual(first.Output.Standards[1].RemainingAfterMax, second.Output.Standards[1].RemainingAfterMax);
            Assert.AreEqual(first.Output.Standards[1].RemainingAfterAllocation, second.Output.Standards[1].RemainingAfterAllocation);
            Assert.AreEqual(6L, first.Output.TotalMaxCompleteSets);
            Assert.AreEqual(4L, first.Output.TotalAssignedSets);
            Assert.AreEqual(new HandleCounts(0, 0, 0, 0), first.Output.Standards[1].RemainingAfterMax);
            Assert.AreEqual(new HandleCounts(1, 1, 1, 1), first.Output.Standards[1].RemainingAfterAllocation);
            Assert.IsTrue(first.Output.Sheets[0].Fulfilled);
            Assert.AreEqual(0L, first.Output.Sheets[0].AssignedSets);

            // Reversed box order produces the exact same standard totals and leftovers.
            var reversedBoxes = new[] { boxes[2], boxes[1], boxes[0] };
            var third = CurlingHandleSet.Evaluate(Pallets, standards, reversedBoxes, sheets);
            Assert.AreEqual(first.Output.TotalMaxCompleteSets, third.Output.TotalMaxCompleteSets);
            Assert.AreEqual(first.Output.Standards[1].Available, third.Output.Standards[1].Available);
            Assert.AreEqual(first.Output.Standards[1].RemainingAfterMax, third.Output.Standards[1].RemainingAfterMax);
        }

        private static void AssertInvalid(CurlingHandleSet.Evaluation eval)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Fit);
            Assert.AreEqual(Outcome.InvalidData, eval.Status);
            Assert.IsNull(eval.Output);
        }
    }
}
