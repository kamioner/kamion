using System;
using Game.Gameplay;
using NUnit.Framework;
using Rack = Game.Gameplay.PotteryRunWeight.Rack;
using Tray = Game.Gameplay.PotteryRunWeight.Tray;
using Batch = Game.Gameplay.PotteryRunWeight.Batch;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie pottery kiln run masses in grams (WORKING_VALUE).
    public sealed class B9505Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalRunSumsRacksTraysAndBatchesWithPositiveReserve()
        {
            var racks = new[]
            {
                new Rack("R-02", 18000), // 18.0 kg
                new Rack("R-01", 22000), // 22.0 kg
                new Rack("R-03", 15000)  // empty rack: 15.0 kg
            };
            var trays = new[]
            {
                new Tray("T-1", "R-01", 3200),
                new Tray("T-2", "R-01", 3200), // empty tray on R-01
                new Tray("T-3", "R-02", 2800)
            };
            var batches = new[]
            {
                new Batch("B-1", "T-1", 12, 450), // 5400 g
                new Batch("B-2", "T-1", 8, 600),  // 4800 g
                new Batch("B-3", "T-3", 6, 950)   // 5700 g
            };

            // Rack tare: 22000 + 18000 + 15000 = 55000 g
            // Tray tare: 3200 + 3200 + 2800 = 9200 g
            // Pieces:    5400 + 4800 + 5700 = 15900 g
            // Total:     80100 g; Payload: 100000 g; Reserve: +19900 g
            var eval = PotteryRunWeight.Evaluate(Pallets, 100000, racks, trays, batches);

            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Status);
            Assert.AreEqual(0, eval.MissingFeatures.Count);
            Assert.IsNotNull(eval.Output);
            Assert.AreEqual(55000L, eval.Output.TotalRackTareGrams);
            Assert.AreEqual(9200L, eval.Output.TotalTrayTareGrams);
            Assert.AreEqual(15900L, eval.Output.TotalPiecesMassGrams);
            Assert.AreEqual(80100L, eval.Output.TotalGrossGrams);
            Assert.AreEqual(100000L, eval.Output.VehiclePayloadGrams);
            Assert.AreEqual(19900L, eval.Output.ReserveGrams);
            Assert.IsTrue(eval.Output.FitsVehicle);
            Assert.AreEqual(3, eval.Output.Racks.Count);

            var r1 = eval.Output.Racks[0];
            Assert.AreEqual("R-01", r1.RackId);
            Assert.AreEqual(22000L, r1.RackTareGrams);
            Assert.AreEqual(6400L, r1.TraysTareGrams);
            Assert.AreEqual(10200L, r1.PiecesMassGrams);
            Assert.AreEqual(38600L, r1.GrossGrams);
            Assert.AreEqual(2, r1.TrayCount);
            Assert.AreEqual(2, r1.BatchCount);

            var r2 = eval.Output.Racks[1];
            Assert.AreEqual("R-02", r2.RackId);
            Assert.AreEqual(18000L, r2.RackTareGrams);
            Assert.AreEqual(2800L, r2.TraysTareGrams);
            Assert.AreEqual(5700L, r2.PiecesMassGrams);
            Assert.AreEqual(26500L, r2.GrossGrams);
            Assert.AreEqual(1, r2.TrayCount);
            Assert.AreEqual(1, r2.BatchCount);

            var r3 = eval.Output.Racks[2];
            Assert.AreEqual("R-03", r3.RackId);
            Assert.AreEqual(15000L, r3.RackTareGrams);
            Assert.AreEqual(0L, r3.TraysTareGrams);
            Assert.AreEqual(0L, r3.PiecesMassGrams);
            Assert.AreEqual(15000L, r3.GrossGrams);
            Assert.AreEqual(0, r3.TrayCount);
            Assert.AreEqual(0, r3.BatchCount);
        }

        [Test]
        public void EmptyRackAndZeroReserveFitVehicle()
        {
            var racks = new[] { new Rack("EMPTY-1", 12500) };
            var eval = PotteryRunWeight.Evaluate(
                Pallets, 12500, racks, Array.Empty<Tray>(), Array.Empty<Batch>());

            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Status);
            Assert.AreEqual(12500L, eval.Output.TotalGrossGrams);
            Assert.AreEqual(0L, eval.Output.ReserveGrams);
            Assert.IsTrue(eval.Output.FitsVehicle);
            Assert.AreEqual(1, eval.Output.Racks.Count);
            Assert.AreEqual(12500L, eval.Output.Racks[0].GrossGrams);

            var emptyRun = PotteryRunWeight.Evaluate(
                Pallets, 5000, Array.Empty<Rack>(), Array.Empty<Tray>(), Array.Empty<Batch>());
            Assert.AreEqual(0L, emptyRun.Output.TotalGrossGrams);
            Assert.AreEqual(5000L, emptyRun.Output.ReserveGrams);
            Assert.IsTrue(emptyRun.Output.FitsVehicle);
            Assert.AreEqual(0, emptyRun.Output.Racks.Count);
        }

        [Test]
        public void OverloadedRunReturnsNegativeReserveWithoutThrowing()
        {
            var racks = new[] { new Rack("R-1", 10000) };
            var trays = new[] { new Tray("T-1", "R-1", 2000) };
            var batches = new[] { new Batch("B-1", "T-1", 5, 600) }; // total 15000 g

            var eval = PotteryRunWeight.Evaluate(Pallets, 14999, racks, trays, batches);

            Assert.AreEqual(CargoFit.Verdict.Compatible, eval.Status);
            Assert.IsNotNull(eval.Output);
            Assert.AreEqual(15000L, eval.Output.TotalGrossGrams);
            Assert.AreEqual(-1L, eval.Output.ReserveGrams);
            Assert.IsFalse(eval.Output.FitsVehicle);
        }

        [Test]
        public void CargoFitGatePrecedesValidationForAllVerdicts()
        {
            var unknownNull = PotteryRunWeight.Evaluate(null, -1, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownBit = PotteryRunWeight.Evaluate((CargoFit.Feature)8, -1, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Status);
            Assert.AreEqual(0, unknownBit.MissingFeatures.Count);
            Assert.IsNull(unknownBit.Output);

            var incompatibleNone = PotteryRunWeight.Evaluate(CargoFit.Feature.None, -1, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleFridge = PotteryRunWeight.Evaluate(CargoFit.Feature.Refrigeration, -1, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleFridge.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleFridge.MissingFeatures);
            Assert.IsNull(incompatibleFridge.Output);

            var compatibleExtra = PotteryRunWeight.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                1000,
                Array.Empty<Rack>(),
                Array.Empty<Tray>(),
                Array.Empty<Batch>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(1000L, compatibleExtra.Output.ReserveGrams);
        }

        [Test]
        public void RejectsInvalidDataAndReferences()
        {
            var validRack = new Rack("R1", 1000);
            var validTray = new Tray("T1", "R1", 200);
            var validBatch = new Batch("B1", "T1", 2, 100);
            var emptyRacks = Array.Empty<Rack>();
            var emptyTrays = Array.Empty<Tray>();
            var emptyBatches = Array.Empty<Batch>();

            Assert.Throws<ArgumentNullException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, null, emptyTrays, emptyBatches));
            Assert.Throws<ArgumentNullException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, emptyRacks, null, emptyBatches));
            Assert.Throws<ArgumentNullException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, emptyRacks, emptyTrays, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PotteryRunWeight.Evaluate(Pallets, -1, emptyRacks, emptyTrays, emptyBatches));

            // Invalid rack definitions
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { new Rack(" ", 100) }, emptyTrays, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { new Rack("R1 ", 100) }, emptyTrays, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { new Rack("R1", -1) }, emptyTrays, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack, validRack }, emptyTrays, emptyBatches));

            // Invalid tray definitions and references
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { new Tray("", "R1", 100) }, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { new Tray("T1", " R1", 100) }, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { new Tray("T1", "R1", -1) }, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray, validTray }, emptyBatches));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { new Tray("T1", "MISSING", 100) }, emptyBatches));

            // Invalid batch definitions and references
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch(" ", "T1", 1, 100) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "T1 ", 1, 100) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "T1", 0, 100) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "T1", -2, 100) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "T1", 1, 0) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "T1", 1, -5) }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { validBatch, validBatch }));
            Assert.Throws<ArgumentException>(() =>
                PotteryRunWeight.Evaluate(Pallets, 1000, new[] { validRack }, new[] { validTray }, new[] { new Batch("B1", "MISSING", 1, 100) }));
        }

        [Test]
        public void ThrowsOnArithmeticOverflow()
        {
            var r = new[] { new Rack("R1", 0) };
            var t = new[] { new Tray("T1", "R1", 0) };

            // PieceCount * PieceWeightGrams overflow
            Assert.Throws<OverflowException>(() =>
                PotteryRunWeight.Evaluate(
                    Pallets,
                    long.MaxValue,
                    r,
                    t,
                    new[] { new Batch("B1", "T1", long.MaxValue, 2) }));

            // Sum of tray tares overflow
            Assert.Throws<OverflowException>(() =>
                PotteryRunWeight.Evaluate(
                    Pallets,
                    long.MaxValue,
                    r,
                    new[] { new Tray("T1", "R1", long.MaxValue), new Tray("T2", "R1", 1) },
                    Array.Empty<Batch>()));

            // Rack gross mass overflow
            Assert.Throws<OverflowException>(() =>
                PotteryRunWeight.Evaluate(
                    Pallets,
                    long.MaxValue,
                    new[] { new Rack("R1", long.MaxValue) },
                    new[] { new Tray("T1", "R1", 1) },
                    Array.Empty<Batch>()));
        }

        [Test]
        public void OrdinalRackOrderingAndCaseSensitivity()
        {
            var racks = new[]
            {
                new Rack("r1", 100),
                new Rack("a1", 200),
                new Rack("R1", 300),
                new Rack("A1", 400)
            };

            var eval = PotteryRunWeight.Evaluate(
                Pallets, 2000, racks, Array.Empty<Tray>(), Array.Empty<Batch>());

            Assert.AreEqual(4, eval.Output.Racks.Count);
            Assert.AreEqual("A1", eval.Output.Racks[0].RackId);
            Assert.AreEqual("R1", eval.Output.Racks[1].RackId);
            Assert.AreEqual("a1", eval.Output.Racks[2].RackId);
            Assert.AreEqual("r1", eval.Output.Racks[3].RackId);
            Assert.AreEqual(1000L, eval.Output.TotalGrossGrams);
        }

        [Test]
        public void RepeatEvaluationIsDeterministicAndDoesNotMutateInputs()
        {
            var racks = new[] { new Rack("R-2", 18000), new Rack("R-1", 22000) };
            var trays = new[] { new Tray("T-2", "R-2", 2800), new Tray("T-1", "R-1", 3200) };
            var batches = new[] { new Batch("B-2", "T-2", 6, 950), new Batch("B-1", "T-1", 10, 450) };

            var origRacks = (Rack[])racks.Clone();
            var origTrays = (Tray[])trays.Clone();
            var origBatches = (Batch[])batches.Clone();

            var first = PotteryRunWeight.Evaluate(Pallets, 60000, racks, trays, batches);
            var second = PotteryRunWeight.Evaluate(
                Pallets,
                60000,
                new[] { racks[1], racks[0] },
                new[] { trays[1], trays[0] },
                new[] { batches[1], batches[0] });

            Assert.AreEqual(first.Output.TotalGrossGrams, second.Output.TotalGrossGrams);
            Assert.AreEqual(first.Output.ReserveGrams, second.Output.ReserveGrams);
            Assert.AreEqual(first.Output.FitsVehicle, second.Output.FitsVehicle);
            CollectionAssert.AreEqual(first.Output.Racks, second.Output.Racks);

            CollectionAssert.AreEqual(origRacks, racks);
            CollectionAssert.AreEqual(origTrays, trays);
            CollectionAssert.AreEqual(origBatches, batches);
        }
    }
}
