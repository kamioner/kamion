using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryLaneRelease;

namespace Game.Tests.EditMode
{
    // B-10210: fictional tournament scenario data, all minutes WORKING_VALUE (continuous simulation minutes).
    public sealed class B10210Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Lane[] TypicalLanes() => new[]
        {
            new Lane("L1", new[] { new Requirement("arrows", 120), new Requirement("butts", 4), new Requirement("faces", 20) }),
            new Lane("L2", new[] { new Requirement("arrows", 80), new Requirement("stands", 2) }),
            new Lane("L3", new[] { new Requirement("faces", 15), new Requirement("stands", 3) })
        };

        static Receipt[] TypicalReceipts() => new[]
        {
            new Receipt("R1", "L1", 30, new[] { new ReceiptLine("arrows", 70), new ReceiptLine("butts", 4) }),
            new Receipt("R2", "L2", 20, new[] { new ReceiptLine("arrows", 80) }),
            new Receipt("R3", "L1", 90, new[] { new ReceiptLine("arrows", 50), new ReceiptLine("faces", 20) }),
            new Receipt("R4", "L2", 45, new[] { new ReceiptLine("stands", 2) }),
            new Receipt("R5", "L3", 60, new[] { new ReceiptLine("faces", 10) }),
            // Later surplus receipt must not move L1's first ready minute from 90.
            new Receipt("R6", "L1", 120, new[] { new ReceiptLine("arrows", 30) })
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalLanes(), TypicalReceipts());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var compatible = Evaluate(Pallets, TypicalLanes(), TypicalReceipts());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Infeasible, compatible.Status);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void SettlesTypicalScenarioWithReadyAndPendingShortages()
        {
            var (fit, status, output) = Evaluate(Pallets, TypicalLanes(), TypicalReceipts());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(2, output.ReadyCount);
            Assert.AreEqual(1, output.PendingCount);
            Assert.AreEqual(3, output.Lanes.Count);

            // Ready sorted by ReadyMinute ascending: L2 (45), then L1 (90).
            Assert.AreEqual("L2", output.Ready[0].LaneId);
            Assert.IsTrue(output.Ready[0].IsReady);
            Assert.AreEqual(45L, output.Ready[0].ReadyMinute);
            Assert.AreEqual(0, output.Ready[0].Missing.Count);

            Assert.AreEqual("L1", output.Ready[1].LaneId);
            Assert.IsTrue(output.Ready[1].IsReady);
            Assert.AreEqual(90L, output.Ready[1].ReadyMinute);
            Assert.AreEqual(0, output.Ready[1].Missing.Count);

            // Pending sorted by LaneId ordinal; missing sorted by CategoryId ordinal.
            Assert.AreEqual("L3", output.Pending[0].LaneId);
            Assert.IsFalse(output.Pending[0].IsReady);
            Assert.IsNull(output.Pending[0].ReadyMinute);
            Assert.AreEqual(2, output.Pending[0].Missing.Count);
            Assert.AreEqual("faces", output.Pending[0].Missing[0].CategoryId);
            Assert.AreEqual(5L, output.Pending[0].Missing[0].MissingQuantity);
            Assert.AreEqual("stands", output.Pending[0].Missing[1].CategoryId);
            Assert.AreEqual(3L, output.Pending[0].Missing[1].MissingQuantity);

            // Lanes aggregates Ready followed by Pending.
            Assert.AreEqual("L2", output.Lanes[0].LaneId);
            Assert.AreEqual("L1", output.Lanes[1].LaneId);
            Assert.AreEqual("L3", output.Lanes[2].LaneId);
        }

        [Test]
        public void FinalDeliveryClosesTwoCategoriesSimultaneously()
        {
            var lanes = new[]
            {
                new Lane("L-boundary", new[]
                {
                    new Requirement("arrows", 100),
                    new Requirement("faces", 40)
                })
            };
            var receipts = new[]
            {
                new Receipt("R1", "L-boundary", 15, new[]
                {
                    new ReceiptLine("arrows", 60),
                    new ReceiptLine("faces", 25)
                }),
                // Single final receipt closes both remaining categories (40 arrows and 15 faces) at minute 75.
                new Receipt("R2", "L-boundary", 75, new[]
                {
                    new ReceiptLine("arrows", 40),
                    new ReceiptLine("faces", 15)
                })
            };

            var (fit, status, output) = Evaluate(Pallets, lanes, receipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Ready, status);
            Assert.AreEqual(1, output.ReadyCount);
            Assert.AreEqual(0, output.PendingCount);
            Assert.AreEqual("L-boundary", output.Ready[0].LaneId);
            Assert.AreEqual(75L, output.Ready[0].ReadyMinute);
            Assert.AreEqual(0, output.Ready[0].Missing.Count);
        }

        [Test]
        public void SameMinuteEventsAndOrdinalTieBreaksAreDeterministic()
        {
            var lanes = new[]
            {
                new Lane("b", new[] { new Requirement("arrows", 10), new Requirement("faces", 5) }),
                new Lane("A", new[] { new Requirement("arrows", 10) }),
                new Lane("z", new[] { new Requirement("stands", 4), new Requirement("arrows", 2) }),
                new Lane("B", new[] { new Requirement("faces", 1), new Requirement("arrows", 1) })
            };
            // Receipts arrive out of chronological order and include two events in the same minute for lane "b".
            var receipts = new[]
            {
                new Receipt("R-later", "b", 50, new[] { new ReceiptLine("faces", 5) }),
                new Receipt("R-A", "A", 50, new[] { new ReceiptLine("arrows", 10) }),
                new Receipt("R-early", "b", 50, new[] { new ReceiptLine("arrows", 10) })
            };

            var (fit, status, output) = Evaluate(Pallets, lanes, receipts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.AreEqual(2, output.ReadyCount);
            Assert.AreEqual(2, output.PendingCount);

            // Ordinal tie-break at ReadyMinute 50: "A" before "b".
            Assert.AreEqual("A", output.Ready[0].LaneId);
            Assert.AreEqual(50L, output.Ready[0].ReadyMinute);
            Assert.AreEqual("b", output.Ready[1].LaneId);
            Assert.AreEqual(50L, output.Ready[1].ReadyMinute);

            // Ordinal tie-break for pending lanes: "B" before "z"; missing categories also ordinal.
            Assert.AreEqual("B", output.Pending[0].LaneId);
            Assert.AreEqual("arrows", output.Pending[0].Missing[0].CategoryId);
            Assert.AreEqual("faces", output.Pending[0].Missing[1].CategoryId);
            Assert.AreEqual("z", output.Pending[1].LaneId);
            Assert.AreEqual("arrows", output.Pending[1].Missing[0].CategoryId);
            Assert.AreEqual("stands", output.Pending[1].Missing[1].CategoryId);
        }

        [Test]
        public void RejectsInvalidLaneAndReceiptData()
        {
            var validLane = new Lane("L1", new[] { new Requirement("arrows", 10) });
            var validLanes = new[] { validLane };
            var emptyReceipts = new Receipt[0];

            // Null collections.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, emptyReceipts).Status);
            Assert.IsNull(Evaluate(Pallets, null, emptyReceipts).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validLanes, null).Status);

            // Invalid lane headers and requirements.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("", new[] { new Requirement("arrows", 1) }) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane(" L1", new[] { new Requirement("arrows", 1) }) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { validLane, validLane }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", null) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", new Requirement[0]) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", new[] { new Requirement(" ", 1) }) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", new[] { new Requirement("arrows", 0) }) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", new[] { new Requirement("arrows", -3) }) }, emptyReceipts).Status);
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { new Lane("L1", new[] { new Requirement("arrows", 5), new Requirement("arrows", 2) }) }, emptyReceipts).Status);

            // Invalid receipts: IDs, references, minute range, lines.
            var oneLine = new[] { new ReceiptLine("arrows", 1) };
            foreach (var bad in new[]
            {
                new Receipt("", "L1", 0, oneLine),
                new Receipt("R1 ", "L1", 0, oneLine),
                new Receipt("R1", "L-unknown", 0, oneLine),
                new Receipt("R1", "L1", -1, oneLine),
                new Receipt("R1", "L1", 0, null),
                new Receipt("R1", "L1", 0, new ReceiptLine[0]),
                new Receipt("R1", "L1", 0, new[] { new ReceiptLine("faces", 1) }),
                new Receipt("R1", "L1", 0, new[] { new ReceiptLine("arrows", 0) }),
                new Receipt("R1", "L1", 0, new[] { new ReceiptLine("arrows", -1) }),
                new Receipt("R1", "L1", 0, new[] { new ReceiptLine("arrows", 1), new ReceiptLine("arrows", 2) })
            })
            {
                var res = Evaluate(Pallets, validLanes, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplicate receipt IDs.
            var dupReceipts = new[]
            {
                new Receipt("R1", "L1", 1, oneLine),
                new Receipt("R1", "L1", 2, oneLine)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validLanes, dupReceipts).Status);
        }

        [Test]
        public void HandlesMaxLongQuantitiesWithoutOverflowAndEmptyScenario()
        {
            var lanes = new[]
            {
                new Lane("L-max", new[] { new Requirement("arrows", long.MaxValue) })
            };
            var receipts = new[]
            {
                new Receipt("R1", "L-max", 0, new[] { new ReceiptLine("arrows", long.MaxValue) }),
                new Receipt("R2", "L-max", 10, new[] { new ReceiptLine("arrows", long.MaxValue) })
            };

            var maxRes = Evaluate(Pallets, lanes, receipts);
            Assert.AreEqual(Outcome.Ready, maxRes.Status);
            Assert.AreEqual(0L, maxRes.Output.Ready[0].ReadyMinute);

            var partialMax = Evaluate(Pallets, lanes, new[]
            {
                new Receipt("R1", "L-max", 5, new[] { new ReceiptLine("arrows", long.MaxValue - 1) })
            });
            Assert.AreEqual(Outcome.Infeasible, partialMax.Status);
            Assert.AreEqual(1L, partialMax.Output.Pending[0].Missing[0].MissingQuantity);

            // Empty lane list with no receipts is a valid empty report.
            var emptyRes = Evaluate(Pallets, new Lane[0], new Receipt[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, emptyRes.Fit);
            Assert.AreEqual(Outcome.Ready, emptyRes.Status);
            Assert.AreEqual(0, emptyRes.Output.ReadyCount);
            Assert.AreEqual(0, emptyRes.Output.PendingCount);
            Assert.AreEqual(0, emptyRes.Output.Lanes.Count);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var lanes = TypicalLanes();
            var receipts = TypicalReceipts();
            var lanesCopy = (Lane[])lanes.Clone();
            var receiptsCopy = (Receipt[])receipts.Clone();

            var first = Evaluate(Pallets, lanes, receipts);
            var second = Evaluate(Pallets, lanes, receipts);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.ReadyCount, second.Output.ReadyCount);
            Assert.AreEqual(first.Output.PendingCount, second.Output.PendingCount);

            for (int i = 0; i < first.Output.ReadyCount; i++)
            {
                Assert.AreEqual(first.Output.Ready[i].LaneId, second.Output.Ready[i].LaneId);
                Assert.AreEqual(first.Output.Ready[i].ReadyMinute, second.Output.Ready[i].ReadyMinute);
            }

            for (int i = 0; i < first.Output.PendingCount; i++)
            {
                Assert.AreEqual(first.Output.Pending[i].LaneId, second.Output.Pending[i].LaneId);
                Assert.AreEqual(first.Output.Pending[i].Missing.Count, second.Output.Pending[i].Missing.Count);
                for (int j = 0; j < first.Output.Pending[i].Missing.Count; j++)
                {
                    Assert.AreEqual(first.Output.Pending[i].Missing[j].CategoryId,
                        second.Output.Pending[i].Missing[j].CategoryId);
                    Assert.AreEqual(first.Output.Pending[i].Missing[j].MissingQuantity,
                        second.Output.Pending[i].Missing[j].MissingQuantity);
                }
            }

            CollectionAssert.AreEqual(lanesCopy, lanes);
            CollectionAssert.AreEqual(receiptsCopy, receipts);
            Assert.AreEqual("R1", receipts[0].Id);
            Assert.AreEqual(30L, receipts[0].Minute);
        }
    }
}
