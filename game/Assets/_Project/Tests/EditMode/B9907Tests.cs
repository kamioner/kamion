using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballPadSlots;

namespace Game.Tests.EditMode
{
    // B-9907: fictional Podlasie floorball tournament data, all masses in g and dimensions in mm (WORKING_VALUE).
    public sealed class B9907Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Slot[] TypicalSlots() => new[]
        {
            new Slot("S1", 90, 620),
            new Slot("S2", 80, 560),
            new Slot("S3", 100, 650),
            new Slot("S4", 75, 500)
        };

        static Pad[] TypicalValidPads() => new[]
        {
            // Hits exact MaxThicknessMm (90 mm).
            new Pad("P-knee-01", "S1", 90, 580, 12000),
            // Hits exact MaxLengthMm (560 mm).
            new Pad("P-shin-02", "S2", 70, 560, 11000),
            // Inside both slot limits; net = 36000 g, with tare 24000 g hits exact MaxGrossMassG (60000 g).
            new Pad("P-goal-03", "S3", 95, 640, 13000)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, default, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, new Pallet("PAL-1", 20000, 60000), TypicalSlots(), TypicalValidPads());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, default, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleOther = Evaluate(CargoFit.Feature.Refrigeration, new Pallet("PAL-1", 20000, 60000), TypicalSlots(), TypicalValidPads());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleOther.Status);
            Assert.IsNull(incompatibleOther.Output);

            var compatible = Evaluate(Pallets, new Pallet("PAL-UNIH-01", 24000, 60000), TypicalSlots(), TypicalValidPads());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Valid, compatible.Status);
            Assert.IsNotNull(compatible.Output);

            var compatibleSuperset = Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new Pallet("PAL-UNIH-01", 24000, 60000),
                TypicalSlots(),
                TypicalValidPads());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleSuperset.Fit);
            Assert.AreEqual(Outcome.Valid, compatibleSuperset.Status);
            Assert.IsNotNull(compatibleSuperset.Output);
        }

        [Test]
        public void ChecksTypicalValidScenarioWithInclusiveLimits()
        {
            var pallet = new Pallet("PAL-UNIH-01", 24000, 60000);
            var (fit, status, output) = Evaluate(Pallets, pallet, TypicalSlots(), TypicalValidPads());

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Valid, status);
            Assert.IsNotNull(output);
            Assert.AreEqual("PAL-UNIH-01", output.PalletId);
            Assert.AreEqual(24000L, output.TareMassG);
            Assert.AreEqual(36000L, output.NetMassG);
            Assert.AreEqual(60000L, output.GrossMassG);
            Assert.AreEqual(60000L, output.MaxGrossMassG);
            Assert.AreEqual(0L, output.ExcessMassG);
            Assert.IsTrue(output.IsValid);
            Assert.AreEqual(0, output.Violations.Count);
        }

        [Test]
        public void BoundaryTarePushesOtherwiseFittingPadsOverGrossLimit()
        {
            // Every pad fits its dedicated slot in thickness and length, and net mass (32000 g)
            // is below MaxGrossMassG (50000 g). Tare (22000 g) alone causes gross mass (54000 g) to exceed 50000 g.
            var pallet = new Pallet("PAL-BOUNDARY", 22000, 50000);
            var slots = new[]
            {
                new Slot("S1", 90, 600),
                new Slot("S2", 85, 550),
                new Slot("S3", 100, 650)
            };
            var pads = new[]
            {
                new Pad("P1", "S1", 90, 600, 10000),
                new Pad("P2", "S2", 80, 540, 11000),
                new Pad("P3", "S3", 95, 620, 11000)
            };

            var (fit, status, output) = Evaluate(Pallets, pallet, slots, pads);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual("PAL-BOUNDARY", output.PalletId);
            Assert.AreEqual(22000L, output.TareMassG);
            Assert.AreEqual(32000L, output.NetMassG);
            Assert.AreEqual(54000L, output.GrossMassG);
            Assert.AreEqual(50000L, output.MaxGrossMassG);
            Assert.AreEqual(4000L, output.ExcessMassG);
            Assert.IsFalse(output.IsValid);
            Assert.AreEqual(1, output.Violations.Count);

            var v = output.Violations[0];
            Assert.AreEqual(ViolationReason.GrossMassExceeded, v.Reason);
            Assert.AreEqual("PAL-BOUNDARY", v.PalletId);
            Assert.IsNull(v.SlotId);
            Assert.IsNull(v.PadId);
            Assert.AreEqual(54000L, v.Actual);
            Assert.AreEqual(50000L, v.Limit);
        }

        [Test]
        public void ReportsAllViolationsDeterministicallyByOrdinalId()
        {
            var pallet = new Pallet("PAL-MIX", 20000, 50000);
            var slots = new[]
            {
                new Slot("S1", 80, 550),
                new Slot("S2", 90, 600)
            };
            // Deliberately unsorted input order and mixed-case IDs for ordinal tie-breaking ("A" < "b").
            var pads = new[]
            {
                new Pad("b", "S1", 85, 550, 15000), // SharedSlot + ThicknessExceeded
                new Pad("z", "S2", 90, 625, 10000), // LengthExceeded
                new Pad("A", "S1", 92, 570, 12000)  // SharedSlot + ThicknessExceeded + LengthExceeded
            };
            // Net = 37000 g, Tare = 20000 g, Gross = 57000 g > 50000 g (GrossMassExceeded).

            var (fit, status, output) = Evaluate(Pallets, pallet, slots, pads);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(37000L, output.NetMassG);
            Assert.AreEqual(57000L, output.GrossMassG);
            Assert.AreEqual(7000L, output.ExcessMassG);
            Assert.IsFalse(output.IsValid);
            Assert.AreEqual(7, output.Violations.Count);

            // Pad "A" (ordinal first): SharedSlot, ThicknessExceeded, LengthExceeded
            Assert.AreEqual(ViolationReason.SharedSlot, output.Violations[0].Reason);
            Assert.AreEqual("PAL-MIX", output.Violations[0].PalletId);
            Assert.AreEqual("S1", output.Violations[0].SlotId);
            Assert.AreEqual("A", output.Violations[0].PadId);
            Assert.AreEqual(2L, output.Violations[0].Actual);
            Assert.AreEqual(1L, output.Violations[0].Limit);

            Assert.AreEqual(ViolationReason.ThicknessExceeded, output.Violations[1].Reason);
            Assert.AreEqual("A", output.Violations[1].PadId);
            Assert.AreEqual(92L, output.Violations[1].Actual);
            Assert.AreEqual(80L, output.Violations[1].Limit);

            Assert.AreEqual(ViolationReason.LengthExceeded, output.Violations[2].Reason);
            Assert.AreEqual("A", output.Violations[2].PadId);
            Assert.AreEqual(570L, output.Violations[2].Actual);
            Assert.AreEqual(550L, output.Violations[2].Limit);

            // Pad "b": SharedSlot, ThicknessExceeded
            Assert.AreEqual(ViolationReason.SharedSlot, output.Violations[3].Reason);
            Assert.AreEqual("b", output.Violations[3].PadId);
            Assert.AreEqual("S1", output.Violations[3].SlotId);
            Assert.AreEqual(2L, output.Violations[3].Actual);
            Assert.AreEqual(1L, output.Violations[3].Limit);

            Assert.AreEqual(ViolationReason.ThicknessExceeded, output.Violations[4].Reason);
            Assert.AreEqual("b", output.Violations[4].PadId);
            Assert.AreEqual(85L, output.Violations[4].Actual);
            Assert.AreEqual(80L, output.Violations[4].Limit);

            // Pad "z": LengthExceeded
            Assert.AreEqual(ViolationReason.LengthExceeded, output.Violations[5].Reason);
            Assert.AreEqual("z", output.Violations[5].PadId);
            Assert.AreEqual("S2", output.Violations[5].SlotId);
            Assert.AreEqual(625L, output.Violations[5].Actual);
            Assert.AreEqual(600L, output.Violations[5].Limit);

            // Pallet-level GrossMassExceeded always last.
            Assert.AreEqual(ViolationReason.GrossMassExceeded, output.Violations[6].Reason);
            Assert.AreEqual("PAL-MIX", output.Violations[6].PalletId);
            Assert.IsNull(output.Violations[6].SlotId);
            Assert.IsNull(output.Violations[6].PadId);
            Assert.AreEqual(57000L, output.Violations[6].Actual);
            Assert.AreEqual(50000L, output.Violations[6].Limit);
        }

        [Test]
        public void RejectsInvalidPalletSlotAndPadData()
        {
            var validPallet = new Pallet("PAL-1", 20000, 60000);
            var validSlots = new[] { new Slot("S1", 90, 600) };
            var validPads = new[] { new Pad("P1", "S1", 80, 550, 10000) };

            // Null collections.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, null, validPads).Status);
            Assert.IsNull(Evaluate(Pallets, validPallet, null, validPads).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, validSlots, null).Status);
            Assert.IsNull(Evaluate(Pallets, validPallet, validSlots, null).Output);

            // Invalid pallet ID / tare / max gross.
            foreach (var badPallet in new[]
            {
                new Pallet("", 20000, 60000),
                new Pallet(" ", 20000, 60000),
                new Pallet(" PAL-1", 20000, 60000),
                new Pallet("PAL-1 ", 20000, 60000),
                new Pallet("PAL-1", -1, 60000),
                new Pallet("PAL-1", 20000, 0),
                new Pallet("PAL-1", 20000, -100)
            })
            {
                var res = Evaluate(Pallets, badPallet, validSlots, validPads);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Invalid or duplicate slots.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("", 90, 600) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot(" S1", 90, 600) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("S1", 0, 600) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("S1", 90, 0) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("S1", -5, 600) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("S1", 90, -1) }, new Pad[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, new[] { new Slot("S1", 90, 600), new Slot("S1", 80, 500) }, new Pad[0]).Status);

            // Invalid pads: IDs, unknown slot reference, ranges.
            foreach (var badPad in new[]
            {
                new Pad("", "S1", 80, 550, 10000),
                new Pad(" P1", "S1", 80, 550, 10000),
                new Pad("P1", null, 80, 550, 10000),
                new Pad("P1", " S1", 80, 550, 10000),
                new Pad("P1", "S-unknown", 80, 550, 10000),
                new Pad("P1", "S1", 0, 550, 10000),
                new Pad("P1", "S1", -1, 550, 10000),
                new Pad("P1", "S1", 80, 0, 10000),
                new Pad("P1", "S1", 80, -1, 10000),
                new Pad("P1", "S1", 80, 550, 0),
                new Pad("P1", "S1", 80, 550, -500)
            })
            {
                var res = Evaluate(Pallets, validPallet, validSlots, new[] { badPad });
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplicate pad IDs.
            var dupPads = new[]
            {
                new Pad("P1", "S1", 80, 550, 10000),
                new Pad("P1", "S1", 80, 550, 5000)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validPallet, validSlots, dupPads).Status);
        }

        [Test]
        public void HandlesOverflowAndEmptyAssignmentsWithoutThrowing()
        {
            var slots = new[]
            {
                new Slot("S1", 90, 600),
                new Slot("S2", 90, 600)
            };

            // Net mass overflow.
            var netOverflow = Evaluate(
                Pallets,
                new Pallet("PAL-OVF-1", 0, long.MaxValue),
                slots,
                new[]
                {
                    new Pad("P1", "S1", 80, 550, long.MaxValue),
                    new Pad("P2", "S2", 80, 550, 1)
                });
            Assert.AreEqual(Outcome.InvalidData, netOverflow.Status);
            Assert.IsNull(netOverflow.Output);

            // Gross mass overflow (tare + net).
            var grossOverflow = Evaluate(
                Pallets,
                new Pallet("PAL-OVF-2", 1, long.MaxValue),
                slots,
                new[]
                {
                    new Pad("P1", "S1", 80, 550, long.MaxValue)
                });
            Assert.AreEqual(Outcome.InvalidData, grossOverflow.Status);
            Assert.IsNull(grossOverflow.Output);

            // Empty pad assignment with zero tare within limit is valid.
            var emptyValid = Evaluate(Pallets, new Pallet("PAL-EMPTY", 0, 50000), slots, new Pad[0]);
            Assert.AreEqual(Outcome.Valid, emptyValid.Status);
            Assert.AreEqual(0L, emptyValid.Output.GrossMassG);
            Assert.AreEqual(0, emptyValid.Output.Violations.Count);

            // Empty pad assignment where tare alone exceeds MaxGrossMassG is infeasible.
            var emptyOver = Evaluate(Pallets, new Pallet("PAL-HEAVY-TARE", 55000, 50000), slots, new Pad[0]);
            Assert.AreEqual(Outcome.Infeasible, emptyOver.Status);
            Assert.AreEqual(55000L, emptyOver.Output.GrossMassG);
            Assert.AreEqual(5000L, emptyOver.Output.ExcessMassG);
            Assert.AreEqual(1, emptyOver.Output.Violations.Count);
            Assert.AreEqual(ViolationReason.GrossMassExceeded, emptyOver.Output.Violations[0].Reason);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var pallet = new Pallet("PAL-MIX", 20000, 50000);
            var slots = new[]
            {
                new Slot("S1", 80, 550),
                new Slot("S2", 90, 600)
            };
            var pads = new[]
            {
                new Pad("b", "S1", 85, 550, 15000),
                new Pad("z", "S2", 90, 625, 10000),
                new Pad("A", "S1", 92, 570, 12000)
            };
            var slotsCopy = (Slot[])slots.Clone();
            var padsCopy = (Pad[])pads.Clone();

            var first = Evaluate(Pallets, pallet, slots, pads);
            var second = Evaluate(Pallets, pallet, slots, pads);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.GrossMassG, second.Output.GrossMassG);
            Assert.AreEqual(first.Output.ExcessMassG, second.Output.ExcessMassG);
            Assert.AreEqual(first.Output.Violations.Count, second.Output.Violations.Count);

            for (int i = 0; i < first.Output.Violations.Count; i++)
            {
                Assert.AreEqual(first.Output.Violations[i].Reason, second.Output.Violations[i].Reason);
                Assert.AreEqual(first.Output.Violations[i].PalletId, second.Output.Violations[i].PalletId);
                Assert.AreEqual(first.Output.Violations[i].SlotId, second.Output.Violations[i].SlotId);
                Assert.AreEqual(first.Output.Violations[i].PadId, second.Output.Violations[i].PadId);
                Assert.AreEqual(first.Output.Violations[i].Actual, second.Output.Violations[i].Actual);
                Assert.AreEqual(first.Output.Violations[i].Limit, second.Output.Violations[i].Limit);
            }

            CollectionAssert.AreEqual(slotsCopy, slots);
            CollectionAssert.AreEqual(padsCopy, pads);
            Assert.AreEqual("b", pads[0].Id);
            Assert.AreEqual("S1", pads[0].SlotId);
        }
    }
}
