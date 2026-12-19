using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballBenchLift;

namespace Game.Tests.EditMode
{
    // B-9908: fictional Podlasie floorball tournament data, all masses in g (WORKING_VALUE).
    public sealed class B9908Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Pallet[] TypicalQueue() => new[]
        {
            new Pallet("PAL-01", 40000),
            new Pallet("PAL-02", 35000),
            new Pallet("PAL-03", 30000),
            new Pallet("PAL-04", 25000),
            new Pallet("PAL-05", 60000),
            new Pallet("PAL-06", 10000)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, 3, 100000);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalQueue(), 3, 100000);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, null, 3, 100000);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleOther = Evaluate(CargoFit.Feature.Refrigeration, TypicalQueue(), 3, 100000);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleOther.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleOther.Status);
            Assert.IsNull(incompatibleOther.Output);

            var compatible = Evaluate(Pallets, TypicalQueue(), 3, 100000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Valid, compatible.Status);
            Assert.IsNotNull(compatible.Output);

            var compatibleSuperset = Evaluate(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalQueue(),
                3,
                100000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleSuperset.Fit);
            Assert.AreEqual(Outcome.Valid, compatibleSuperset.Status);
            Assert.IsNotNull(compatibleSuperset.Output);
        }

        [Test]
        public void SplitsQueueIntoMaximalConsecutiveBatchesByMassAndPlaces()
        {
            // Winda: 3 miejsca, 100000 g. Kolejność kolejki zachowana.
            var (fit, status, output) = Evaluate(Pallets, TypicalQueue(), 3, 100000);

            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Valid, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(3, output.LiftPlaces);
            Assert.AreEqual(100000L, output.LiftCapacityG);
            Assert.AreEqual(6, output.QueueCount);
            Assert.AreEqual(3, output.BatchCount);
            Assert.IsTrue(output.IsFeasible);
            Assert.IsNull(output.FirstImpossiblePalletId);

            // Partia 0: PAL-01 (40000) + PAL-02 (35000) = 75000 g; PAL-03 (30000) już się nie mieści (rem 25000).
            Assert.AreEqual(0, output.Batches[0].Index);
            Assert.AreEqual(2, output.Batches[0].PlacesUsed);
            Assert.AreEqual(75000L, output.Batches[0].TotalMassG);
            Assert.AreEqual(25000L, output.Batches[0].RemainingMassG);
            CollectionAssert.AreEqual(new[] { "PAL-01", "PAL-02" }, output.Batches[0].PalletIds);

            // Partia 1: PAL-03 (30000) + PAL-04 (25000) = 55000 g; PAL-05 (60000) nie mieści się (rem 45000).
            Assert.AreEqual(1, output.Batches[1].Index);
            Assert.AreEqual(2, output.Batches[1].PlacesUsed);
            Assert.AreEqual(55000L, output.Batches[1].TotalMassG);
            Assert.AreEqual(45000L, output.Batches[1].RemainingMassG);
            CollectionAssert.AreEqual(new[] { "PAL-03", "PAL-04" }, output.Batches[1].PalletIds);

            // Partia 2: PAL-05 (60000) + PAL-06 (10000) = 70000 g (koniec kolejki domyka partię).
            Assert.AreEqual(2, output.Batches[2].Index);
            Assert.AreEqual(2, output.Batches[2].PlacesUsed);
            Assert.AreEqual(70000L, output.Batches[2].TotalMassG);
            Assert.AreEqual(30000L, output.Batches[2].RemainingMassG);
            CollectionAssert.AreEqual(new[] { "PAL-05", "PAL-06" }, output.Batches[2].PalletIds);
        }

        [Test]
        public void PlacesLimitAloneSplitsMaximalBatches()
        {
            // Duży limit masy, mało miejsc: o podziale decyduje liczba miejsc (2).
            var queue = new[]
            {
                new Pallet("P1", 1000),
                new Pallet("P2", 2000),
                new Pallet("P3", 3000),
                new Pallet("P4", 4000),
                new Pallet("P5", 5000)
            };

            var (fit, status, output) = Evaluate(Pallets, queue, 2, 1000000000L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Valid, status);
            Assert.AreEqual(3, output.BatchCount);
            CollectionAssert.AreEqual(new[] { "P1", "P2" }, output.Batches[0].PalletIds);
            CollectionAssert.AreEqual(new[] { "P3", "P4" }, output.Batches[1].PalletIds);
            CollectionAssert.AreEqual(new[] { "P5" }, output.Batches[2].PalletIds);
            Assert.AreEqual(2, output.Batches[0].PlacesUsed);
            Assert.AreEqual(1, output.Batches[2].PlacesUsed);
            Assert.AreEqual(3000L, output.Batches[0].TotalMassG);
        }

        [Test]
        public void ExactLimitsAreInclusiveAndMaxLongDoesNotOverflow()
        {
            // Paleta równa limitowi pustej windy mieści się sama; partia równa limitowi masy też.
            var queue = new[]
            {
                new Pallet("PAL-A", 30000),
                new Pallet("PAL-B", 20000), // razem dokładnie 50000 g
                new Pallet("PAL-C", 1)      // rem 0 -> nowa partia
            };

            var (fit, status, output) = Evaluate(Pallets, queue, 5, 50000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Valid, status);
            Assert.AreEqual(2, output.BatchCount);
            Assert.AreEqual(50000L, output.Batches[0].TotalMassG);
            Assert.AreEqual(0L, output.Batches[0].RemainingMassG);
            CollectionAssert.AreEqual(new[] { "PAL-A", "PAL-B" }, output.Batches[0].PalletIds);
            CollectionAssert.AreEqual(new[] { "PAL-C" }, output.Batches[1].PalletIds);

            // long.MaxValue jako masa palety i limit windy: dokładnie pasuje, bez przepełnienia.
            var maxCase = Evaluate(
                Pallets,
                new[] { new Pallet("PAL-MAX", long.MaxValue) },
                1,
                long.MaxValue);
            Assert.AreEqual(Outcome.Valid, maxCase.Status);
            Assert.AreEqual(1, maxCase.Output.BatchCount);
            Assert.AreEqual(long.MaxValue, maxCase.Output.Batches[0].TotalMassG);
            Assert.AreEqual(0L, maxCase.Output.Batches[0].RemainingMassG);
        }

        [Test]
        public void SinglePalletExceedingEmptyLiftLimitIsFirstImpossible()
        {
            // Próba graniczna: jedna paleta (60000 g) przekracza limit pustej windy (50000 g).
            var queue = new[]
            {
                new Pallet("PAL-OK", 20000),
                new Pallet("PAL-HEAVY", 60000),
                new Pallet("PAL-AFTER", 10000)
            };

            var (fit, status, output) = Evaluate(Pallets, queue, 4, 50000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.IsFalse(output.IsFeasible);
            Assert.AreEqual("PAL-HEAVY", output.FirstImpossiblePalletId);
            Assert.AreEqual(3, output.QueueCount);
            // Partie sprzed palety niemożliwej są nadal zwracane.
            Assert.AreEqual(1, output.BatchCount);
            CollectionAssert.AreEqual(new[] { "PAL-OK" }, output.Batches[0].PalletIds);
            Assert.AreEqual(20000L, output.Batches[0].TotalMassG);

            // Paleta niemożliwa jako pierwsza w kolejce: zero partii.
            var firstHeavy = Evaluate(
                Pallets,
                new[] { new Pallet("PAL-FIRST-HEAVY", 50001), new Pallet("PAL-2", 1000) },
                4,
                50000);
            Assert.AreEqual(Outcome.Infeasible, firstHeavy.Status);
            Assert.AreEqual("PAL-FIRST-HEAVY", firstHeavy.Output.FirstImpossiblePalletId);
            Assert.AreEqual(0, firstHeavy.Output.BatchCount);
        }

        [Test]
        public void RejectsInvalidQueueAndLiftParameters()
        {
            var validQueue = TypicalQueue();

            // Null kolejka.
            var nullQueue = Evaluate(Pallets, null, 3, 100000);
            Assert.AreEqual(Outcome.InvalidData, nullQueue.Status);
            Assert.IsNull(nullQueue.Output);

            // Błędne parametry windy.
            foreach (var bad in new[] { (places: 0, capacity: 100000L), (places: -1, capacity: 100000L), (places: 3, capacity: 0L), (places: 3, capacity: -5L) })
            {
                var res = Evaluate(Pallets, validQueue, bad.places, bad.capacity);
                Assert.AreEqual(CargoFit.Verdict.Compatible, res.Fit);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Błędne ID palet i masa <= 0.
            foreach (var badPallet in new[]
            {
                new Pallet(null, 1000),
                new Pallet("", 1000),
                new Pallet(" ", 1000),
                new Pallet(" PAL-1", 1000),
                new Pallet("PAL-1 ", 1000),
                new Pallet("PAL-1", 0),
                new Pallet("PAL-1", -1)
            })
            {
                var res = Evaluate(Pallets, new[] { badPallet }, 3, 100000);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplikat ID (ordinal).
            var dup = Evaluate(
                Pallets,
                new[] { new Pallet("PAL-1", 1000), new Pallet("PAL-1", 2000) },
                3,
                100000);
            Assert.AreEqual(Outcome.InvalidData, dup.Status);
            Assert.IsNull(dup.Output);

            // Pusta kolejka jest poprawna: zero partii, wykonalne.
            var empty = Evaluate(Pallets, new Pallet[0], 3, 100000);
            Assert.AreEqual(Outcome.Valid, empty.Status);
            Assert.AreEqual(0, empty.Output.BatchCount);
            Assert.AreEqual(0, empty.Output.QueueCount);
            Assert.IsTrue(empty.Output.IsFeasible);
            Assert.IsNull(empty.Output.FirstImpossiblePalletId);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var queue = TypicalQueue();
            var queueCopy = (Pallet[])queue.Clone();

            var first = Evaluate(Pallets, queue, 3, 100000);
            var second = Evaluate(Pallets, queue, 3, 100000);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.BatchCount, second.Output.BatchCount);
            Assert.AreEqual(first.Output.FirstImpossiblePalletId, second.Output.FirstImpossiblePalletId);

            for (int i = 0; i < first.Output.BatchCount; i++)
            {
                Assert.AreEqual(first.Output.Batches[i].Index, second.Output.Batches[i].Index);
                Assert.AreEqual(first.Output.Batches[i].TotalMassG, second.Output.Batches[i].TotalMassG);
                Assert.AreEqual(first.Output.Batches[i].RemainingMassG, second.Output.Batches[i].RemainingMassG);
                Assert.AreEqual(first.Output.Batches[i].PlacesUsed, second.Output.Batches[i].PlacesUsed);
                CollectionAssert.AreEqual(first.Output.Batches[i].PalletIds, second.Output.Batches[i].PalletIds);
            }

            CollectionAssert.AreEqual(queueCopy, queue);
            Assert.AreEqual("PAL-01", queue[0].Id);
            Assert.AreEqual(40000L, queue[0].MassG);
            Assert.AreEqual("PAL-06", queue[5].Id);
        }
    }
}
