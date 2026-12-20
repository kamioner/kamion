using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryBackstopLift;

namespace Game.Tests.EditMode
{
    // B-10208: fictional tournament scenario data, all masses WORKING_VALUE (grams),
    // places as positive integers. Mass limit and places limit of the lift are scenario data.
    public sealed class B10208Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const long CapacityG = 10_000_000L; // 10 t in grams, WORKING_VALUE
        const int MaxPlaces = 4; // WORKING_VALUE

        static Pallet[] TypicalQueue() => new[]
        {
            new Pallet("P1", 3_000_000L, 2),
            new Pallet("P2", 4_500_000L, 1),
            new Pallet("P3", 2_000_000L, 2),
            new Pallet("P4", 2_500_000L, 1),
            new Pallet("P5", 6_000_000L, 2),
            new Pallet("P6", 5_000_000L, 3)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Plan(null, null, MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Plan((CargoFit.Feature)8, TypicalQueue(), MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = Plan(CargoFit.Feature.None, null, MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var compatible = Plan(Pallets, TypicalQueue(), MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Planned, compatible.Status);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void SplitsTypicalQueueIntoMaximalConsecutiveBatches()
        {
            var (fit, status, output) = Plan(Pallets, TypicalQueue(), MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Planned, status);
            Assert.IsNotNull(output);
            Assert.IsNull(output.FirstImpossibleId);
            Assert.AreEqual(4, output.BatchCount);
            Assert.AreEqual(4, output.Batches.Count);

            // Batch 1: P1+P2 = 7 500 000 g, 3 places; P3 needs 2 places > 4-3, so it starts batch 2.
            CollectionAssert.AreEqual(new[] { "P1", "P2" }, output.Batches[0].PalletIds);
            Assert.AreEqual(7_500_000L, output.Batches[0].TotalMassG);
            Assert.AreEqual(3, output.Batches[0].TotalPlaces);

            // Batch 2: P3+P4 = 4 500 000 g, 3 places; P5 mass 6 000 000 > 10 000 000-4 500 000.
            CollectionAssert.AreEqual(new[] { "P3", "P4" }, output.Batches[1].PalletIds);
            Assert.AreEqual(4_500_000L, output.Batches[1].TotalMassG);
            Assert.AreEqual(3, output.Batches[1].TotalPlaces);

            // Batch 3: P5 alone (6 000 000 g, 2 places); P6 mass 5 000 000 > remaining 4 000 000.
            CollectionAssert.AreEqual(new[] { "P5" }, output.Batches[2].PalletIds);
            Assert.AreEqual(6_000_000L, output.Batches[2].TotalMassG);
            Assert.AreEqual(2, output.Batches[2].TotalPlaces);

            // Batch 4: P6 alone (5 000 000 g, 3 places).
            CollectionAssert.AreEqual(new[] { "P6" }, output.Batches[3].PalletIds);
            Assert.AreEqual(5_000_000L, output.Batches[3].TotalMassG);
            Assert.AreEqual(3, output.Batches[3].TotalPlaces);
        }

        [Test]
        public void SinglePalletExceedingEmptyLiftLimitIsFirstImpossible()
        {
            // Próba graniczna: pojedyncza paleta przekracza limit pustej windy (masa).
            var overMass = Plan(Pallets, new[] { new Pallet("P-big", CapacityG + 1, 1) }, MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, overMass.Fit);
            Assert.AreEqual(Outcome.Infeasible, overMass.Status);
            Assert.IsNotNull(overMass.Output);
            Assert.AreEqual("P-big", overMass.Output.FirstImpossibleId);
            Assert.AreEqual(0, overMass.Output.BatchCount);

            // Pojedyncza paleta przekracza limit liczby miejsc pustej windy.
            var overPlaces = Plan(Pallets, new[] { new Pallet("P-wide", 1L, MaxPlaces + 1) }, MaxPlaces, CapacityG);
            Assert.AreEqual(Outcome.Infeasible, overPlaces.Status);
            Assert.AreEqual("P-wide", overPlaces.Output.FirstImpossibleId);

            // Pierwsza niemożliwa paleta w kolejności kolejki (P2 przed P3 mimo obu przekroczeń).
            var queue = new[]
            {
                new Pallet("P1", 1_000L, 1),
                new Pallet("P2", CapacityG + 1, 1),
                new Pallet("P3", 1L, MaxPlaces + 1)
            };
            var first = Plan(Pallets, queue, MaxPlaces, CapacityG);
            Assert.AreEqual(Outcome.Infeasible, first.Status);
            Assert.AreEqual("P2", first.Output.FirstImpossibleId);

            // Granica dozwolona: masa równa capacityG i miejsca równe maxPlaces mieszczą się w pustej windzie.
            var exact = Plan(Pallets, new[] { new Pallet("P-exact", CapacityG, MaxPlaces) }, MaxPlaces, CapacityG);
            Assert.AreEqual(Outcome.Planned, exact.Status);
            Assert.IsNull(exact.Output.FirstImpossibleId);
            Assert.AreEqual(1, exact.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "P-exact" }, exact.Output.Batches[0].PalletIds);
            Assert.AreEqual(CapacityG, exact.Output.Batches[0].TotalMassG);
            Assert.AreEqual(MaxPlaces, exact.Output.Batches[0].TotalPlaces);

            // Suma mas równa capacityG też się mieści (zamknięty limit, łącznie).
            var exactSum = Plan(Pallets, new[]
            {
                new Pallet("P-a", 6_000_000L, 2),
                new Pallet("P-b", 4_000_000L, 2)
            }, MaxPlaces, CapacityG);
            Assert.AreEqual(Outcome.Planned, exactSum.Status);
            Assert.AreEqual(1, exactSum.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "P-a", "P-b" }, exactSum.Output.Batches[0].PalletIds);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var validQueue = new[] { new Pallet("P1", 1_000L, 1) };

            // Null kolejka i niedodatnie limity windy.
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, MaxPlaces, CapacityG).Status);
            Assert.IsNull(Plan(Pallets, null, MaxPlaces, CapacityG).Output);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, validQueue, 0, CapacityG).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, validQueue, -1, CapacityG).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, validQueue, MaxPlaces, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, validQueue, MaxPlaces, -5).Status);

            // Błędne palety: ID, duplikaty, masa, miejsca.
            foreach (var bad in new[]
            {
                new Pallet(null, 1_000L, 1),
                new Pallet("", 1_000L, 1),
                new Pallet(" ", 1_000L, 1),
                new Pallet(" P1", 1_000L, 1),
                new Pallet("P1 ", 1_000L, 1),
                new Pallet("P1", 0L, 1),
                new Pallet("P1", -1L, 1),
                new Pallet("P1", 1_000L, 0),
                new Pallet("P1", 1_000L, -2),
                default
            })
            {
                var res = Plan(Pallets, new[] { bad }, MaxPlaces, CapacityG);
                Assert.AreEqual(Outcome.InvalidData, res.Status, "pallet " + bad.Id);
                Assert.IsNull(res.Output);
            }

            // Duplikat ID w kolejce.
            var dup = Plan(Pallets, new[] { validQueue[0], new Pallet("P1", 2_000L, 1) }, MaxPlaces, CapacityG);
            Assert.AreEqual(Outcome.InvalidData, dup.Status);
            Assert.IsNull(dup.Output);

            // Brama CargoFit wyprzedza walidację: Unknown mimo błędnych danych.
            Assert.AreEqual(Outcome.FitBlocked, Plan(null, null, 0, 0).Status);
        }

        [Test]
        public void HandlesExtremeValuesWithoutOverflowAndEmptyQueue()
        {
            // long.MaxValue / int.MaxValue: paleta równa limitom mieści się, druga zaczyna nową partię.
            var maxQueue = new[]
            {
                new Pallet("P-max1", long.MaxValue, int.MaxValue),
                new Pallet("P-max2", long.MaxValue, 1)
            };
            var maxRes = Plan(Pallets, maxQueue, int.MaxValue, long.MaxValue);
            Assert.AreEqual(Outcome.Planned, maxRes.Status);
            Assert.AreEqual(2, maxRes.Output.BatchCount);
            Assert.AreEqual(long.MaxValue, maxRes.Output.Batches[0].TotalMassG);
            Assert.AreEqual(int.MaxValue, maxRes.Output.Batches[0].TotalPlaces);
            CollectionAssert.AreEqual(new[] { "P-max2" }, maxRes.Output.Batches[1].PalletIds);

            // Masa long.MaxValue przy capacityG = long.MaxValue - 1 to paleta niemożliwa.
            var overMax = Plan(Pallets, new[] { new Pallet("P-over", long.MaxValue, 1) }, 1, long.MaxValue - 1);
            Assert.AreEqual(Outcome.Infeasible, overMax.Status);
            Assert.AreEqual("P-over", overMax.Output.FirstImpossibleId);

            // Pusta kolejka to poprawny pusty podział.
            var empty = Plan(Pallets, new Pallet[0], MaxPlaces, CapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Planned, empty.Status);
            Assert.AreEqual(0, empty.Output.BatchCount);
            Assert.IsNull(empty.Output.FirstImpossibleId);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var queue = TypicalQueue();
            var queueCopy = (Pallet[])queue.Clone();

            var first = Plan(Pallets, queue, MaxPlaces, CapacityG);
            var second = Plan(Pallets, queue, MaxPlaces, CapacityG);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.BatchCount, second.Output.BatchCount);
            Assert.AreEqual(first.Output.FirstImpossibleId, second.Output.FirstImpossibleId);
            for (int i = 0; i < first.Output.BatchCount; i++)
            {
                CollectionAssert.AreEqual(first.Output.Batches[i].PalletIds, second.Output.Batches[i].PalletIds);
                Assert.AreEqual(first.Output.Batches[i].TotalMassG, second.Output.Batches[i].TotalMassG);
                Assert.AreEqual(first.Output.Batches[i].TotalPlaces, second.Output.Batches[i].TotalPlaces);
            }

            CollectionAssert.AreEqual(queueCopy, queue);
            Assert.AreEqual("P1", queue[0].Id);
            Assert.AreEqual(3_000_000L, queue[0].MassG);
            Assert.AreEqual(2, queue[0].Places);
        }
    }
}
