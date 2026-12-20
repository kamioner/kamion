using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketLiftBatches;

namespace Game.Tests.EditMode
{
    // B-10308: fikcyjne dane scenariusza jarmarku bożonarodzeniowego na Podlasiu (WORKING_VALUE).
    // Masy palet i nośność windy w gramach (g), miejsca jako dodatnie liczby całkowite.
    public sealed class B10308Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const int LiftMaxPlaces = 4; // WORKING_VALUE
        private const long LiftCapacityG = 2_500_000L; // 2,5 t w g, WORKING_VALUE

        private static Pallet[] TypicalQueue() => new[]
        {
            new Pallet("ST-01", 900_000L, 1),
            new Pallet("ST-02", 850_000L, 2),
            new Pallet("ST-03", 750_000L, 2), // masa mieści się (2,5 t), miejsca nie (5 > 4)
            new Pallet("ST-04", 1_100_000L, 1),
            new Pallet("ST-05", 650_000L, 1), // razem dokładnie 2 500 000 g i 4 miejsca
            new Pallet("ST-06", 1_800_000L, 2) // nowa partia przez brak miejsca i masy
        };

        [Test]
        public void TypicalScenarioSplitsQueueIntoMaximalConsecutiveBatches()
        {
            var result = Plan(Pallets, TypicalQueue(), LiftMaxPlaces, LiftCapacityG);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.IsTrue(result.HasPlan);
            Assert.IsNull(result.ErrorCode);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(LiftCapacityG, report.LiftCapacityG);
            Assert.AreEqual(LiftMaxPlaces, report.LiftMaxPlaces);
            Assert.AreEqual(6, report.QueueCount);
            Assert.AreEqual(3, report.BatchCount);
            Assert.AreEqual(3, report.Batches.Count);
            Assert.IsTrue(report.IsFeasible);
            Assert.IsNull(report.FirstImpossiblePalletId);
            Assert.AreEqual(-1, report.FirstImpossibleIndex);
            Assert.AreEqual(ImpossibleReason.None, report.FirstImpossibleReason);

            // Partia 0: ST-01 + ST-02 = 1 750 000 g, 3 miejsca.
            var b0 = report.Batches[0];
            Assert.AreEqual(0, b0.Index);
            CollectionAssert.AreEqual(new[] { "ST-01", "ST-02" }, b0.PalletIds);
            Assert.AreEqual(1_750_000L, b0.TotalMassG);
            Assert.AreEqual(3, b0.TotalPlaces);
            Assert.AreEqual(750_000L, b0.RemainingMassG);
            Assert.AreEqual(1, b0.RemainingPlaces);

            // Partia 1: ST-03 + ST-04 + ST-05 = dokładnie 2 500 000 g i 4 miejsca.
            var b1 = report.Batches[1];
            Assert.AreEqual(1, b1.Index);
            CollectionAssert.AreEqual(new[] { "ST-03", "ST-04", "ST-05" }, b1.PalletIds);
            Assert.AreEqual(2_500_000L, b1.TotalMassG);
            Assert.AreEqual(4, b1.TotalPlaces);
            Assert.AreEqual(0L, b1.RemainingMassG);
            Assert.AreEqual(0, b1.RemainingPlaces);

            // Partia 2: ST-06 = 1 800 000 g, 2 miejsca.
            var b2 = report.Batches[2];
            Assert.AreEqual(2, b2.Index);
            CollectionAssert.AreEqual(new[] { "ST-06" }, b2.PalletIds);
            Assert.AreEqual(1_800_000L, b2.TotalMassG);
            Assert.AreEqual(2, b2.TotalPlaces);
            Assert.AreEqual(700_000L, b2.RemainingMassG);
            Assert.AreEqual(2, b2.RemainingPlaces);
        }

        [Test]
        public void BoundarySinglePalletExceedingEmptyLiftReportsFirstImpossible()
        {
            // Próba graniczna: pojedyncza paleta przekracza limit masy pustej windy.
            var overMass = Plan(Pallets, new[] { new Pallet("ST-BIG", LiftCapacityG + 1L, 1) }, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, overMass.Fit);
            Assert.AreEqual(Outcome.Infeasible, overMass.Status);
            Assert.IsFalse(overMass.HasPlan);
            Assert.IsNull(overMass.ErrorCode);
            Assert.IsNotNull(overMass.Output);
            Assert.IsFalse(overMass.Output.IsFeasible);
            Assert.AreEqual("ST-BIG", overMass.Output.FirstImpossiblePalletId);
            Assert.AreEqual(0, overMass.Output.FirstImpossibleIndex);
            Assert.AreEqual(ImpossibleReason.MassExceedsLiftCapacity, overMass.Output.FirstImpossibleReason);
            Assert.AreEqual(0, overMass.Output.BatchCount);
            Assert.AreEqual(1, overMass.Output.QueueCount);

            // Pojedyncza paleta przekracza limit liczby miejsc pustej windy.
            var overPlaces = Plan(Pallets, new[] { new Pallet("ST-WIDE", 500_000L, LiftMaxPlaces + 1) }, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Infeasible, overPlaces.Status);
            Assert.AreEqual("ST-WIDE", overPlaces.Output.FirstImpossiblePalletId);
            Assert.AreEqual(0, overPlaces.Output.FirstImpossibleIndex);
            Assert.AreEqual(ImpossibleReason.PlacesExceedLiftCapacity, overPlaces.Output.FirstImpossibleReason);

            // Pojedyncza paleta przekracza oba limity naraz.
            var overBoth = Plan(Pallets, new[] { new Pallet("ST-BOTH", LiftCapacityG + 10L, LiftMaxPlaces + 2) }, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Infeasible, overBoth.Status);
            Assert.AreEqual("ST-BOTH", overBoth.Output.FirstImpossiblePalletId);
            Assert.AreEqual(ImpossibleReason.MassAndPlacesExceedLiftCapacity, overBoth.Output.FirstImpossibleReason);

            // Kolejka z wieloma paletami przekraczającymi limity — wskazuje pierwszą w kolejności.
            var multiImpossible = new[]
            {
                new Pallet("ST-OK", 500_000L, 1),
                new Pallet("ST-IMP-1", LiftCapacityG + 1L, 1),
                new Pallet("ST-IMP-2", 100_000L, LiftMaxPlaces + 1)
            };
            var first = Plan(Pallets, multiImpossible, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Infeasible, first.Status);
            Assert.AreEqual("ST-IMP-1", first.Output.FirstImpossiblePalletId);
            Assert.AreEqual(1, first.Output.FirstImpossibleIndex);
            Assert.AreEqual(ImpossibleReason.MassExceedsLiftCapacity, first.Output.FirstImpossibleReason);
            Assert.AreEqual(3, first.Output.QueueCount);
            Assert.AreEqual(0, first.Output.BatchCount);

            // Domknięta granica dozwolona: dokładnie limit masy i miejsc.
            var exact = Plan(Pallets, new[] { new Pallet("ST-EXACT", LiftCapacityG, LiftMaxPlaces) }, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Planned, exact.Status);
            Assert.IsTrue(exact.Output.IsFeasible);
            Assert.AreEqual(1, exact.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "ST-EXACT" }, exact.Output.Batches[0].PalletIds);
            Assert.AreEqual(0L, exact.Output.Batches[0].RemainingMassG);
            Assert.AreEqual(0, exact.Output.Batches[0].RemainingPlaces);

            // Dwie palety razem dokładnie na limicie masy i miejsc.
            var exactPair = Plan(Pallets, new[]
            {
                new Pallet("ST-A", 1_500_000L, 3),
                new Pallet("ST-B", 1_000_000L, 1)
            }, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Planned, exactPair.Status);
            Assert.AreEqual(1, exactPair.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "ST-A", "ST-B" }, exactPair.Output.Batches[0].PalletIds);
            Assert.AreEqual(0L, exactPair.Output.Batches[0].RemainingMassG);
            Assert.AreEqual(0, exactPair.Output.Batches[0].RemainingPlaces);
        }

        [Test]
        public void CargoFitGateCoversAllThreeVerdictsBeforeValidation()
        {
            var unknownNull = Plan(null, null, 0, 0L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsFalse(unknownNull.HasPlan);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.ErrorCode);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Plan((CargoFit.Feature)8, TypicalQueue(), LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.AreEqual(0, unknownFlag.MissingFeatures.Count);
            Assert.IsNull(unknownFlag.Output);

            var none = Plan(CargoFit.Feature.None, null, 0, -1L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Fit);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.ErrorCode);
            Assert.IsNull(none.Output);

            var bulk = Plan(CargoFit.Feature.LooseBulk, TypicalQueue(), LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, bulk.Fit);
            Assert.AreEqual(Outcome.FitBlocked, bulk.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, bulk.MissingFeatures);
            Assert.IsNull(bulk.Output);

            var refrigeration = Plan(CargoFit.Feature.Refrigeration, TypicalQueue(), LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.Fit);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = Plan(Pallets | CargoFit.Feature.Refrigeration, TypicalQueue(), LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Fit);
            Assert.AreEqual(Outcome.Planned, compatibleExtra.Status);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(3, compatibleExtra.Output.BatchCount);
        }

        [Test]
        public void InvalidDataIsRejectedAndPrecedesInfeasibility()
        {
            var valid = new[] { new Pallet("ST-1", 1_000L, 1) };

            AssertInvalid(Plan(Pallets, null, LiftMaxPlaces, LiftCapacityG), "queue_null");
            AssertInvalid(Plan(Pallets, valid, 0, LiftCapacityG), "invalid_max_places");
            AssertInvalid(Plan(Pallets, valid, -2, LiftCapacityG), "invalid_max_places");
            AssertInvalid(Plan(Pallets, valid, LiftMaxPlaces, 0L), "invalid_capacity_g");
            AssertInvalid(Plan(Pallets, valid, LiftMaxPlaces, -5L), "invalid_capacity_g");

            foreach (var badId in new[] { null, "", " ", "\t", " ST-1", "ST-1 ", "\tST-1" })
            {
                AssertInvalid(Plan(Pallets, new[] { new Pallet(badId, 1_000L, 1) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_id");
            }

            AssertInvalid(Plan(Pallets, new[] { default(Pallet) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_id");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", 0L, 1) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_mass");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", -1L, 1) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_mass");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", long.MinValue, 1) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_mass");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", 1_000L, 0) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_places");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", 1_000L, -3) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_places");
            AssertInvalid(Plan(Pallets, new[] { new Pallet("ST-1", 1_000L, int.MinValue) }, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_places");

            AssertInvalid(
                Plan(Pallets, new[] { new Pallet("ST-1", 1_000L, 1), new Pallet("ST-1", 2_000L, 1) }, LiftMaxPlaces, LiftCapacityG),
                "duplicate_pallet_id");

            // Błędna paleta za paletą przekraczającą limit pustej windy wciąż daje InvalidData.
            var invalidAfterImpossible = new[]
            {
                new Pallet("ST-IMP", LiftCapacityG + 100L, 1),
                new Pallet("ST-BAD", -1L, 1)
            };
            AssertInvalid(Plan(Pallets, invalidAfterImpossible, LiftMaxPlaces, LiftCapacityG), "invalid_pallet_mass");

            var duplicateAfterImpossible = new[]
            {
                new Pallet("ST-IMP", LiftCapacityG + 100L, 1),
                new Pallet("ST-IMP", 100L, 1)
            };
            AssertInvalid(Plan(Pallets, duplicateAfterImpossible, LiftMaxPlaces, LiftCapacityG), "duplicate_pallet_id");
        }

        [Test]
        public void HandlesExtremeValuesAndEmptyQueueWithoutOverflow()
        {
            var maxQueue = new[]
            {
                new Pallet("ST-MAX-1", long.MaxValue, int.MaxValue),
                new Pallet("ST-MAX-2", long.MaxValue, 1),
                new Pallet("ST-MAX-3", 1L, int.MaxValue - 1)
            };

            var maxResult = Plan(Pallets, maxQueue, int.MaxValue, long.MaxValue);
            Assert.AreEqual(Outcome.Planned, maxResult.Status);
            Assert.AreEqual(3, maxResult.Output.BatchCount);
            Assert.AreEqual(long.MaxValue, maxResult.Output.Batches[0].TotalMassG);
            Assert.AreEqual(int.MaxValue, maxResult.Output.Batches[0].TotalPlaces);
            Assert.AreEqual(0L, maxResult.Output.Batches[0].RemainingMassG);
            Assert.AreEqual(0, maxResult.Output.Batches[0].RemainingPlaces);
            CollectionAssert.AreEqual(new[] { "ST-MAX-2" }, maxResult.Output.Batches[1].PalletIds);
            Assert.AreEqual(0L, maxResult.Output.Batches[1].RemainingMassG);
            Assert.AreEqual(int.MaxValue - 1, maxResult.Output.Batches[1].RemainingPlaces);
            CollectionAssert.AreEqual(new[] { "ST-MAX-3" }, maxResult.Output.Batches[2].PalletIds);
            Assert.AreEqual(long.MaxValue - 1L, maxResult.Output.Batches[2].RemainingMassG);
            Assert.AreEqual(1, maxResult.Output.Batches[2].RemainingPlaces);

            // Masa long.MaxValue przekracza capacityG = long.MaxValue - 1 bez przepełnienia.
            var overMax = Plan(Pallets, new[] { new Pallet("ST-OVER", long.MaxValue, 1) }, 1, long.MaxValue - 1L);
            Assert.AreEqual(Outcome.Infeasible, overMax.Status);
            Assert.AreEqual("ST-OVER", overMax.Output.FirstImpossiblePalletId);
            Assert.AreEqual(ImpossibleReason.MassExceedsLiftCapacity, overMax.Output.FirstImpossibleReason);

            // Pusta kolejka jest poprawnym planem z zerem partii.
            var empty = Plan(Pallets, Array.Empty<Pallet>(), LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Planned, empty.Status);
            Assert.IsTrue(empty.HasPlan);
            Assert.IsTrue(empty.Output.IsFeasible);
            Assert.AreEqual(0, empty.Output.QueueCount);
            Assert.AreEqual(0, empty.Output.BatchCount);
            Assert.IsNull(empty.Output.FirstImpossiblePalletId);
            Assert.AreEqual(-1, empty.Output.FirstImpossibleIndex);
        }

        [Test]
        public void PreservesQueueOrderWithOrdinalDistinctIds()
        {
            var queue = new[]
            {
                new Pallet("st-a", 1_000_000L, 2),
                new Pallet("ST-A", 1_000_000L, 2),
                new Pallet("St-A", 1_000_000L, 1)
            };

            var result = Plan(Pallets, queue, LiftMaxPlaces, LiftCapacityG);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2, result.Output.BatchCount);
            // Kolejność wejścia zachowana bez sortowania po ID.
            CollectionAssert.AreEqual(new[] { "st-a", "ST-A" }, result.Output.Batches[0].PalletIds);
            CollectionAssert.AreEqual(new[] { "St-A" }, result.Output.Batches[1].PalletIds);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var queue = TypicalQueue();
            var snapshot = (Pallet[])queue.Clone();

            var first = Plan(Pallets, queue, LiftMaxPlaces, LiftCapacityG);
            var second = Plan(Pallets, queue, LiftMaxPlaces, LiftCapacityG);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.BatchCount, second.Output.BatchCount);
            Assert.AreEqual(first.Output.IsFeasible, second.Output.IsFeasible);
            Assert.AreEqual(first.Output.FirstImpossiblePalletId, second.Output.FirstImpossiblePalletId);
            for (int i = 0; i < first.Output.BatchCount; i++)
            {
                Assert.AreEqual(first.Output.Batches[i].Index, second.Output.Batches[i].Index);
                CollectionAssert.AreEqual(first.Output.Batches[i].PalletIds, second.Output.Batches[i].PalletIds);
                Assert.AreEqual(first.Output.Batches[i].TotalMassG, second.Output.Batches[i].TotalMassG);
                Assert.AreEqual(first.Output.Batches[i].TotalPlaces, second.Output.Batches[i].TotalPlaces);
                Assert.AreEqual(first.Output.Batches[i].RemainingMassG, second.Output.Batches[i].RemainingMassG);
                Assert.AreEqual(first.Output.Batches[i].RemainingPlaces, second.Output.Batches[i].RemainingPlaces);
            }

            CollectionAssert.AreEqual(snapshot, queue);
            Assert.IsTrue(new Pallet("ST-01", 900_000L, 1).Equals(queue[0]));
            Assert.AreEqual(new Pallet("ST-01", 900_000L, 1).GetHashCode(), queue[0].GetHashCode());
            Assert.IsFalse(new Pallet("st-01", 900_000L, 1).Equals(queue[0]));
            Assert.AreEqual("ST-01 (900000 g, 1 pl)", queue[0].ToString());
        }

        private static void AssertInvalid(Result result, string expectedCode)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit, expectedCode);
            Assert.AreEqual(Outcome.InvalidData, result.Status, expectedCode);
            Assert.IsFalse(result.HasPlan, expectedCode);
            Assert.AreEqual(expectedCode, result.ErrorCode);
            Assert.IsNull(result.Output, expectedCode);
        }
    }
}
