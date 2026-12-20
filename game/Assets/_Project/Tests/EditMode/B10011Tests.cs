using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingSheetRelease;

namespace Game.Tests.EditMode
{
    public class B10011Tests
    {
        // WORKING_VALUE — fictional Podlasie curling tournament scenario, continuous minutes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalPartialReceiptsReportFirstReadyMinuteAndMissingShortages()
        {
            var sheets = new[] { "TOR-b", "TOR-A" };
            var requirements = new[]
            {
                new Requirement("TOR-A", "stones", 16),
                new Requirement("TOR-A", "brooms", 8),
                new Requirement("TOR-b", "stones", 16),
                new Requirement("TOR-b", "hacks", 4),
                new Requirement("TOR-b", "brooms", 8)
            };
            var receipts = new[]
            {
                new Receipt("R-3", "TOR-A", 180, new[] { new DeliveryLine("brooms", 5) }),
                new Receipt("R-1", "TOR-A", 100, new[] { new DeliveryLine("stones", 10), new DeliveryLine("brooms", 3) }),
                new Receipt("R-4", "TOR-A", 240, new[] { new DeliveryLine("stones", 4) }),
                new Receipt("R-2", "TOR-A", 140, new[] { new DeliveryLine("stones", 6) }),
                new Receipt("R-5", "TOR-b", 120, new[] { new DeliveryLine("stones", 10), new DeliveryLine("brooms", 8) })
            };
            var originalSheets = (string[])sheets.Clone();
            var originalRequirements = (Requirement[])requirements.Clone();
            var originalReceipts = (Receipt[])receipts.Clone();

            var outcome = Evaluate(Pallets, sheets, requirements, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(Outcome.Infeasible, outcome.Status);
            Assert.IsNotNull(outcome.Result);
            Assert.IsFalse(outcome.Result.AllReady);
            Assert.AreEqual(2, outcome.Result.Sheets.Count);

            SheetStatus sheetA = outcome.Result.Sheets[0];
            Assert.AreEqual("TOR-A", sheetA.SheetId);
            Assert.IsTrue(sheetA.IsReady);
            Assert.AreEqual(180L, sheetA.ReadyMinute.Value);
            Assert.AreEqual(0, sheetA.Missing.Count);

            SheetStatus sheetB = outcome.Result.Sheets[1];
            Assert.AreEqual("TOR-b", sheetB.SheetId);
            Assert.IsFalse(sheetB.IsReady);
            Assert.IsNull(sheetB.ReadyMinute);
            Assert.AreEqual(2, sheetB.Missing.Count);
            Assert.AreEqual("hacks", sheetB.Missing[0].CategoryId);
            Assert.AreEqual(4L, sheetB.Missing[0].MissingQuantity);
            Assert.AreEqual("stones", sheetB.Missing[1].CategoryId);
            Assert.AreEqual(6L, sheetB.Missing[1].MissingQuantity);

            CollectionAssert.AreEqual(originalSheets, sheets);
            CollectionAssert.AreEqual(originalRequirements, requirements);
            CollectionAssert.AreEqual(originalReceipts, receipts);
        }

        [Test]
        public void BoundaryLastDeliveryClosesTwoCategoriesSimultaneously()
        {
            var sheets = new[] { "TOR-1" };
            var requirements = new[]
            {
                new Requirement("TOR-1", "stones", 16),
                new Requirement("TOR-1", "brooms", 8)
            };
            var receipts = new[]
            {
                new Receipt("R-1", "TOR-1", 1430, new[]
                {
                    new DeliveryLine("stones", 10),
                    new DeliveryLine("brooms", 5)
                }),
                new Receipt("R-2", "TOR-1", 1440, new[]
                {
                    new DeliveryLine("stones", 6),
                    new DeliveryLine("brooms", 3)
                })
            };

            var outcome = Evaluate(Pallets, sheets, requirements, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(Outcome.Ready, outcome.Status);
            Assert.IsNotNull(outcome.Result);
            Assert.IsTrue(outcome.Result.AllReady);
            Assert.AreEqual(1, outcome.Result.Sheets.Count);
            Assert.AreEqual("TOR-1", outcome.Result.Sheets[0].SheetId);
            Assert.IsTrue(outcome.Result.Sheets[0].IsReady);
            Assert.AreEqual(1440L, outcome.Result.Sheets[0].ReadyMinute.Value);
            Assert.AreEqual(0, outcome.Result.Sheets[0].Missing.Count);
        }

        [Test]
        public void BoundaryDuplicateLinesMinuteZeroAndNoReceiptsAreHandled()
        {
            var sheets = new[] { "TOR-0", "TOR-2", "TOR-3" };
            var requirements = new[]
            {
                new Requirement("TOR-0", "stones", 4),
                new Requirement("TOR-2", "brooms", 2)
            };
            var receipts = new[]
            {
                new Receipt("R-0", "TOR-0", 0, new[]
                {
                    new DeliveryLine("stones", 2),
                    new DeliveryLine("stones", 3)
                })
            };

            var outcome = Evaluate(Pallets, sheets, requirements, receipts);

            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(Outcome.Infeasible, outcome.Status);
            Assert.AreEqual(3, outcome.Result.Sheets.Count);
            Assert.IsTrue(outcome.Result.Sheets[0].IsReady);
            Assert.AreEqual(0L, outcome.Result.Sheets[0].ReadyMinute.Value);
            Assert.IsNull(outcome.Result.Sheets[1].ReadyMinute);
            Assert.AreEqual(1, outcome.Result.Sheets[1].Missing.Count);
            Assert.AreEqual(2L, outcome.Result.Sheets[1].Missing[0].MissingQuantity);
            Assert.IsTrue(outcome.Result.Sheets[2].IsReady);
            Assert.AreEqual(0L, outcome.Result.Sheets[2].ReadyMinute.Value);
            Assert.AreEqual(0, outcome.Result.Sheets[2].Missing.Count);
        }

        [Test]
        public void RepeatabilityAndOrdinalOrderingAreDeterministic()
        {
            var sheets = new[] { "tor-1", "TOR-1", "TOR-02" };
            var requirements = new[]
            {
                new Requirement("TOR-1", "stones", 8),
                new Requirement("tor-1", "stones", 8),
                new Requirement("TOR-02", "brooms", 4)
            };
            var receipts = new[]
            {
                new Receipt("R-2", "TOR-1", 60, new[] { new DeliveryLine("stones", 8) }),
                new Receipt("R-1", "tor-1", 60, new[] { new DeliveryLine("stones", 8) }),
                new Receipt("R-3", "TOR-02", 90, new[] { new DeliveryLine("brooms", 4) })
            };

            var first = Evaluate(Pallets | CargoFit.Feature.Refrigeration, sheets, requirements, receipts);
            var second = Evaluate(Pallets | CargoFit.Feature.Refrigeration, sheets, requirements, receipts);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.AllReady, second.Result.AllReady);
            Assert.AreEqual(first.Result.Sheets.Count, second.Result.Sheets.Count);
            Assert.AreEqual("TOR-02", first.Result.Sheets[0].SheetId);
            Assert.AreEqual("TOR-1", first.Result.Sheets[1].SheetId);
            Assert.AreEqual("tor-1", first.Result.Sheets[2].SheetId);
            for (int i = 0; i < first.Result.Sheets.Count; i++)
            {
                Assert.AreEqual(first.Result.Sheets[i].SheetId, second.Result.Sheets[i].SheetId);
                Assert.AreEqual(first.Result.Sheets[i].ReadyMinute, second.Result.Sheets[i].ReadyMinute);
                Assert.AreEqual(first.Result.Sheets[i].Missing.Count, second.Result.Sheets[i].Missing.Count);
            }
        }

        [Test]
        public void RejectsNullsIdentifiersReferencesRangesAndOverflow()
        {
            var sheets = new[] { "TOR-1" };
            var reqs = new[] { new Requirement("TOR-1", "stones", 10) };
            var emptyReceipts = Array.Empty<Receipt>();

            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, reqs, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, null, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, reqs, null).Status);

            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { " " }, reqs, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, new[] { "TOR-1", "TOR-1" }, reqs, emptyReceipts).Status);

            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, new[] { new Requirement("TOR-X", "stones", 1) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, new[] { new Requirement("TOR-1", " ", 1) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, new[] { new Requirement("TOR-1", "stones", 0) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, new[] { new Requirement("TOR-1", "stones", 1), new Requirement("TOR-1", "stones", 2) }, emptyReceipts).Status);

            var badReceipts = new[]
            {
                default(Receipt),
                new Receipt("R-1", "TOR-X", 10, new[] { new DeliveryLine("stones", 1) }),
                new Receipt("R-1", "TOR-1", -1, new[] { new DeliveryLine("stones", 1) }),
                new Receipt("R-1", "TOR-1", 10, null),
                new Receipt("R-1", "TOR-1", 10, Array.Empty<DeliveryLine>()),
                new Receipt("R-1", "TOR-1", 10, new[] { new DeliveryLine("unknown", 1) }),
                new Receipt("R-1", "TOR-1", 10, new[] { new DeliveryLine("stones", 0) })
            };
            foreach (Receipt bad in badReceipts)
            {
                var outcome = Evaluate(Pallets, sheets, reqs, new[] { bad });
                Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
                Assert.AreEqual(Outcome.InvalidData, outcome.Status);
                Assert.IsNull(outcome.Result);
            }

            var dupReceipt = new[]
            {
                new Receipt("R-1", "TOR-1", 10, new[] { new DeliveryLine("stones", 1) }),
                new Receipt("R-1", "TOR-1", 20, new[] { new DeliveryLine("stones", 1) })
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, sheets, reqs, dupReceipt).Status);

            var overflowReceipts = new[]
            {
                new Receipt("R-1", "TOR-1", 10, new[] { new DeliveryLine("stones", long.MaxValue) }),
                new Receipt("R-2", "TOR-1", 20, new[] { new DeliveryLine("stones", 1) })
            };
            var overflowOutcome = Evaluate(Pallets, sheets, reqs, overflowReceipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, overflowOutcome.Fit);
            Assert.AreEqual(Outcome.InvalidData, overflowOutcome.Status);
            Assert.IsNull(overflowOutcome.Result);
        }

        [Test]
        public void CargoFitVerdictsPrecedeValidationAndBlockWithoutResult()
        {
            var cases = new (CargoFit.Feature? Declared, CargoFit.Verdict Expected)[]
            {
                (null, CargoFit.Verdict.Unknown),
                ((CargoFit.Feature)8, CargoFit.Verdict.Unknown),
                (CargoFit.Feature.None, CargoFit.Verdict.Incompatible),
                (CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)
            };

            foreach (var testCase in cases)
            {
                var outcome = Evaluate(testCase.Declared, null, null, null);
                Assert.AreEqual(testCase.Expected, outcome.Fit);
                Assert.AreEqual(Outcome.CargoBlocked, outcome.Status);
                Assert.IsNull(outcome.Result);
            }

            var compatible = Evaluate(Pallets, Array.Empty<string>(), Array.Empty<Requirement>(), Array.Empty<Receipt>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Ready, compatible.Status);
            Assert.IsNotNull(compatible.Result);
            Assert.IsTrue(compatible.Result.AllReady);
            Assert.AreEqual(0, compatible.Result.Sheets.Count);
        }
    }
}
