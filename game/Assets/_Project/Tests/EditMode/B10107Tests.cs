using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HandballBoardSlots;

namespace Game.Tests.EditMode
{
    // B-10107: fictional Podlasie handball tournament data, all masses in g and dimensions in mm (WORKING_VALUE).
    public sealed class B10107Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Slot[] TypicalSlots() => new[]
        {
            new Slot("S1", 400, 620),
            new Slot("S2", 380, 580),
            new Slot("S3", 420, 650),
            new Slot("S4", 350, 500)
        };

        static Board[] TypicalValidBoards() => new[]
        {
            // Hits exact MaxWidthMm (400 mm).
            new Board("TB-home-01", "S1", 400, 560, 9000),
            // Hits exact MaxHeightMm (580 mm).
            new Board("TB-away-02", "S2", 360, 580, 8500),
            // Inside both slot limits; net = 32000 g, with tare 18000 g hits exact MaxGrossMassG (50000 g).
            new Board("TB-ref-03", "S3", 410, 610, 14500)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, default, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, new Crate("CRATE-1", 18000, 50000), TypicalSlots(), TypicalValidBoards());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, default, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleOther = Evaluate(CargoFit.Feature.Refrigeration, new Crate("CRATE-1", 18000, 50000), TypicalSlots(), TypicalValidBoards());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleOther.Status);
            Assert.IsNull(incompatibleOther.Output);

            var compatible = Evaluate(Pallets, new Crate("CRATE-HB-01", 18000, 50000), TypicalSlots(), TypicalValidBoards());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Valid, compatible.Status);
            Assert.IsNotNull(compatible.Output);

            var compatibleSuperset = Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new Crate("CRATE-HB-01", 18000, 50000),
                TypicalSlots(),
                TypicalValidBoards());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleSuperset.Fit);
            Assert.AreEqual(Outcome.Valid, compatibleSuperset.Status);
            Assert.IsNotNull(compatibleSuperset.Output);
        }

        [Test]
        public void ChecksTypicalValidScenarioWithInclusiveLimits()
        {
            var crate = new Crate("CRATE-HB-01", 18000, 50000);
            var (fit, status, output) = Evaluate(Pallets, crate, TypicalSlots(), TypicalValidBoards());

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Valid, status);
            Assert.IsNotNull(output);
            Assert.AreEqual("CRATE-HB-01", output.CrateId);
            Assert.AreEqual(18000L, output.TareMassG);
            Assert.AreEqual(32000L, output.NetMassG);
            Assert.AreEqual(50000L, output.GrossMassG);
            Assert.AreEqual(50000L, output.MaxGrossMassG);
            Assert.AreEqual(0L, output.ExcessMassG);
            Assert.IsTrue(output.IsValid);
            Assert.AreEqual(0, output.Violations.Count);
        }

        [Test]
        public void BoundaryTarePushesOtherwiseFittingBoardsOverGrossLimit()
        {
            // Every board fits its dedicated slot in width and height, and net mass (28000 g)
            // is below MaxGrossMassG (40000 g). Tare (16000 g) alone causes gross mass (44000 g) to exceed 40000 g.
            var crate = new Crate("CRATE-BOUNDARY", 16000, 40000);
            var slots = new[]
            {
                new Slot("S1", 400, 600),
                new Slot("S2", 380, 560),
                new Slot("S3", 420, 640)
            };
            var boards = new[]
            {
                new Board("TB1", "S1", 400, 600, 9000),
                new Board("TB2", "S2", 370, 540, 9500),
                new Board("TB3", "S3", 410, 620, 9500)
            };

            var (fit, status, output) = Evaluate(Pallets, crate, slots, boards);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual("CRATE-BOUNDARY", output.CrateId);
            Assert.AreEqual(16000L, output.TareMassG);
            Assert.AreEqual(28000L, output.NetMassG);
            Assert.AreEqual(44000L, output.GrossMassG);
            Assert.AreEqual(40000L, output.MaxGrossMassG);
            Assert.AreEqual(4000L, output.ExcessMassG);
            Assert.IsFalse(output.IsValid);
            Assert.AreEqual(1, output.Violations.Count);

            var v = output.Violations[0];
            Assert.AreEqual(ViolationReason.GrossMassExceeded, v.Reason);
            Assert.AreEqual("CRATE-BOUNDARY", v.CrateId);
            Assert.IsNull(v.SlotId);
            Assert.IsNull(v.BoardId);
            Assert.AreEqual(44000L, v.Actual);
            Assert.AreEqual(40000L, v.Limit);
        }

        [Test]
        public void ReportsAllViolationsDeterministicallyByOrdinalId()
        {
            var crate = new Crate("CRATE-MIX", 15000, 40000);
            var slots = new[]
            {
                new Slot("S1", 380, 560),
                new Slot("S2", 400, 600)
            };
            // Deliberately unsorted input order and mixed-case IDs for ordinal tie-breaking ("A" < "b").
            var boards = new[]
            {
                new Board("b", "S1", 390, 560, 12000), // SharedSlot + WidthExceeded
                new Board("z", "S2", 400, 625, 9000),  // HeightExceeded
                new Board("A", "S1", 395, 575, 11000)  // SharedSlot + WidthExceeded + HeightExceeded
            };
            // Net = 32000 g, Tare = 15000 g, Gross = 47000 g > 40000 g (GrossMassExceeded).

            var (fit, status, output) = Evaluate(Pallets, crate, slots, boards);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(32000L, output.NetMassG);
            Assert.AreEqual(47000L, output.GrossMassG);
            Assert.AreEqual(7000L, output.ExcessMassG);
            Assert.IsFalse(output.IsValid);
            Assert.AreEqual(7, output.Violations.Count);

            // Board "A" (ordinal first): SharedSlot, WidthExceeded, HeightExceeded
            Assert.AreEqual(ViolationReason.SharedSlot, output.Violations[0].Reason);
            Assert.AreEqual("CRATE-MIX", output.Violations[0].CrateId);
            Assert.AreEqual("S1", output.Violations[0].SlotId);
            Assert.AreEqual("A", output.Violations[0].BoardId);
            Assert.AreEqual(2L, output.Violations[0].Actual);
            Assert.AreEqual(1L, output.Violations[0].Limit);

            Assert.AreEqual(ViolationReason.WidthExceeded, output.Violations[1].Reason);
            Assert.AreEqual("A", output.Violations[1].BoardId);
            Assert.AreEqual(395L, output.Violations[1].Actual);
            Assert.AreEqual(380L, output.Violations[1].Limit);

            Assert.AreEqual(ViolationReason.HeightExceeded, output.Violations[2].Reason);
            Assert.AreEqual("A", output.Violations[2].BoardId);
            Assert.AreEqual(575L, output.Violations[2].Actual);
            Assert.AreEqual(560L, output.Violations[2].Limit);

            // Board "b": SharedSlot, WidthExceeded
            Assert.AreEqual(ViolationReason.SharedSlot, output.Violations[3].Reason);
            Assert.AreEqual("b", output.Violations[3].BoardId);
            Assert.AreEqual("S1", output.Violations[3].SlotId);
            Assert.AreEqual(2L, output.Violations[3].Actual);
            Assert.AreEqual(1L, output.Violations[3].Limit);

            Assert.AreEqual(ViolationReason.WidthExceeded, output.Violations[4].Reason);
            Assert.AreEqual("b", output.Violations[4].BoardId);
            Assert.AreEqual(390L, output.Violations[4].Actual);
            Assert.AreEqual(380L, output.Violations[4].Limit);

            // Board "z": HeightExceeded
            Assert.AreEqual(ViolationReason.HeightExceeded, output.Violations[5].Reason);
            Assert.AreEqual("z", output.Violations[5].BoardId);
            Assert.AreEqual("S2", output.Violations[5].SlotId);
            Assert.AreEqual(625L, output.Violations[5].Actual);
            Assert.AreEqual(600L, output.Violations[5].Limit);

            // Crate-level GrossMassExceeded always last.
            Assert.AreEqual(ViolationReason.GrossMassExceeded, output.Violations[6].Reason);
            Assert.AreEqual("CRATE-MIX", output.Violations[6].CrateId);
            Assert.IsNull(output.Violations[6].SlotId);
            Assert.IsNull(output.Violations[6].BoardId);
            Assert.AreEqual(47000L, output.Violations[6].Actual);
            Assert.AreEqual(40000L, output.Violations[6].Limit);
        }

        [Test]
        public void RejectsInvalidCrateSlotAndBoardData()
        {
            var validCrate = new Crate("CRATE-1", 18000, 50000);
            var validSlots = new[] { new Slot("S1", 400, 600) };
            var validBoards = new[] { new Board("TB1", "S1", 380, 560, 9000) };

            // Null collections.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, null, validBoards).Status);
            Assert.IsNull(Evaluate(Pallets, validCrate, null, validBoards).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, validSlots, null).Status);
            Assert.IsNull(Evaluate(Pallets, validCrate, validSlots, null).Output);

            // Invalid crate ID / tare / max gross.
            foreach (var badCrate in new[]
            {
                new Crate("", 18000, 50000),
                new Crate(" ", 18000, 50000),
                new Crate(" CRATE-1", 18000, 50000),
                new Crate("CRATE-1 ", 18000, 50000),
                new Crate("CRATE-1", -1, 50000),
                new Crate("CRATE-1", 18000, 0),
                new Crate("CRATE-1", 18000, -100)
            })
            {
                var res = Evaluate(Pallets, badCrate, validSlots, validBoards);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Invalid or duplicate slots.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("", 400, 600) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot(" S1", 400, 600) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("S1", 0, 600) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("S1", 400, 0) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("S1", -5, 600) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("S1", 400, -1) }, new Board[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, new[] { new Slot("S1", 400, 600), new Slot("S1", 380, 500) }, new Board[0]).Status);

            // Invalid boards: IDs, unknown slot reference, ranges.
            foreach (var badBoard in new[]
            {
                new Board("", "S1", 380, 560, 9000),
                new Board(" TB1", "S1", 380, 560, 9000),
                new Board("TB1", null, 380, 560, 9000),
                new Board("TB1", " S1", 380, 560, 9000),
                new Board("TB1", "S-unknown", 380, 560, 9000),
                new Board("TB1", "S1", 0, 560, 9000),
                new Board("TB1", "S1", -1, 560, 9000),
                new Board("TB1", "S1", 380, 0, 9000),
                new Board("TB1", "S1", 380, -1, 9000),
                new Board("TB1", "S1", 380, 560, 0),
                new Board("TB1", "S1", 380, 560, -500)
            })
            {
                var res = Evaluate(Pallets, validCrate, validSlots, new[] { badBoard });
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplicate board IDs.
            var dupBoards = new[]
            {
                new Board("TB1", "S1", 380, 560, 9000),
                new Board("TB1", "S1", 380, 560, 5000)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validCrate, validSlots, dupBoards).Status);
        }

        [Test]
        public void HandlesOverflowAndEmptyAssignmentsWithoutThrowing()
        {
            var slots = new[]
            {
                new Slot("S1", 400, 600),
                new Slot("S2", 400, 600)
            };

            // Net mass overflow.
            var netOverflow = Evaluate(
                Pallets,
                new Crate("CRATE-OVF-1", 0, long.MaxValue),
                slots,
                new[]
                {
                    new Board("TB1", "S1", 380, 560, long.MaxValue),
                    new Board("TB2", "S2", 380, 560, 1)
                });
            Assert.AreEqual(Outcome.InvalidData, netOverflow.Status);
            Assert.IsNull(netOverflow.Output);

            // Gross mass overflow (tare + net).
            var grossOverflow = Evaluate(
                Pallets,
                new Crate("CRATE-OVF-2", 1, long.MaxValue),
                slots,
                new[]
                {
                    new Board("TB1", "S1", 380, 560, long.MaxValue)
                });
            Assert.AreEqual(Outcome.InvalidData, grossOverflow.Status);
            Assert.IsNull(grossOverflow.Output);

            // Empty board assignment with zero tare within limit is valid.
            var emptyValid = Evaluate(Pallets, new Crate("CRATE-EMPTY", 0, 40000), slots, new Board[0]);
            Assert.AreEqual(Outcome.Valid, emptyValid.Status);
            Assert.AreEqual(0L, emptyValid.Output.GrossMassG);
            Assert.AreEqual(0, emptyValid.Output.Violations.Count);

            // Empty board assignment where tare alone exceeds MaxGrossMassG is infeasible.
            var emptyOver = Evaluate(Pallets, new Crate("CRATE-HEAVY-TARE", 45000, 40000), slots, new Board[0]);
            Assert.AreEqual(Outcome.Infeasible, emptyOver.Status);
            Assert.AreEqual(45000L, emptyOver.Output.GrossMassG);
            Assert.AreEqual(5000L, emptyOver.Output.ExcessMassG);
            Assert.AreEqual(1, emptyOver.Output.Violations.Count);
            Assert.AreEqual(ViolationReason.GrossMassExceeded, emptyOver.Output.Violations[0].Reason);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var crate = new Crate("CRATE-MIX", 15000, 40000);
            var slots = new[]
            {
                new Slot("S1", 380, 560),
                new Slot("S2", 400, 600)
            };
            var boards = new[]
            {
                new Board("b", "S1", 390, 560, 12000),
                new Board("z", "S2", 400, 625, 9000),
                new Board("A", "S1", 395, 575, 11000)
            };
            var slotsCopy = (Slot[])slots.Clone();
            var boardsCopy = (Board[])boards.Clone();

            var first = Evaluate(Pallets, crate, slots, boards);
            var second = Evaluate(Pallets, crate, slots, boards);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.GrossMassG, second.Output.GrossMassG);
            Assert.AreEqual(first.Output.ExcessMassG, second.Output.ExcessMassG);
            Assert.AreEqual(first.Output.Violations.Count, second.Output.Violations.Count);

            for (int i = 0; i < first.Output.Violations.Count; i++)
            {
                Assert.AreEqual(first.Output.Violations[i].Reason, second.Output.Violations[i].Reason);
                Assert.AreEqual(first.Output.Violations[i].CrateId, second.Output.Violations[i].CrateId);
                Assert.AreEqual(first.Output.Violations[i].SlotId, second.Output.Violations[i].SlotId);
                Assert.AreEqual(first.Output.Violations[i].BoardId, second.Output.Violations[i].BoardId);
                Assert.AreEqual(first.Output.Violations[i].Actual, second.Output.Violations[i].Actual);
                Assert.AreEqual(first.Output.Violations[i].Limit, second.Output.Violations[i].Limit);
            }

            CollectionAssert.AreEqual(slotsCopy, slots);
            CollectionAssert.AreEqual(boardsCopy, boards);
            Assert.AreEqual("b", boards[0].Id);
            Assert.AreEqual("S1", boards[0].SlotId);
        }
    }
}
