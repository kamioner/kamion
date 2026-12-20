using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingCartLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional curling tournament lift capacities and pallet masses (grams).
    public class B10009Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SplitsTypicalQueueIntoMaximalConsecutiveBatches()
        {
            var queue = new[]
            {
                new Pallet("P-06", 120000, 1),
                new Pallet("P-02", 180000, 1),
                new Pallet("P-05", 150000, 1), // przekracza masę (450000 > 400000) -> partia 2
                new Pallet("P-01", 80000, 1),
                new Pallet("P-04", 90000, 1),  // przekracza miejsca (3 > 2) -> partia 3
                new Pallet("P-03", 100000, 2)  // przekracza miejsca (3 > 2) -> partia 4
            };
            var snapshot = (Pallet[])queue.Clone();

            var result = Plan(Pallets, queue, maxPlaces: 2, capacityG: 400000);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.IsNotNull(result.Output);
            Assert.IsNull(result.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.None, result.Output.FirstImpossibleReason);
            Assert.AreEqual(4, result.Output.BatchCount);
            Assert.AreEqual(4, result.Output.Batches.Count);

            CollectionAssert.AreEqual(new[] { "P-06", "P-02" }, result.Output.Batches[0].PalletIds);
            Assert.AreEqual(300000L, result.Output.Batches[0].TotalMassG);
            Assert.AreEqual(2, result.Output.Batches[0].TotalPlaces);

            CollectionAssert.AreEqual(new[] { "P-05", "P-01" }, result.Output.Batches[1].PalletIds);
            Assert.AreEqual(230000L, result.Output.Batches[1].TotalMassG);
            Assert.AreEqual(2, result.Output.Batches[1].TotalPlaces);

            CollectionAssert.AreEqual(new[] { "P-04" }, result.Output.Batches[2].PalletIds);
            Assert.AreEqual(90000L, result.Output.Batches[2].TotalMassG);
            Assert.AreEqual(1, result.Output.Batches[2].TotalPlaces);

            CollectionAssert.AreEqual(new[] { "P-03" }, result.Output.Batches[3].PalletIds);
            Assert.AreEqual(100000L, result.Output.Batches[3].TotalMassG);
            Assert.AreEqual(2, result.Output.Batches[3].TotalPlaces);

            // Wejście niezmienione; kolejność zdarzeń zachowana.
            CollectionAssert.AreEqual(snapshot, queue);

            // Wynik tylko do odczytu.
            Assert.Throws<NotSupportedException>(() => ((IList<Batch>)result.Output.Batches).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<string>)result.Output.Batches[0].PalletIds).Add("X"));
        }

        [Test]
        public void BoundarySinglePalletExceedingEmptyLiftReportsFirstImpossible()
        {
            var overMass = Plan(Pallets, new[] { new Pallet("P-MASS", 500001, 1) }, 2, 500000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, overMass.Fit);
            Assert.AreEqual(Outcome.Infeasible, overMass.Status);
            Assert.IsNotNull(overMass.Output);
            Assert.AreEqual(0, overMass.Output.BatchCount);
            Assert.IsEmpty(overMass.Output.Batches);
            Assert.AreEqual("P-MASS", overMass.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.Mass, overMass.Output.FirstImpossibleReason);

            var overPlaces = Plan(Pallets, new[] { new Pallet("P-PLACES", 100000, 3) }, 2, 500000);
            Assert.AreEqual(Outcome.Infeasible, overPlaces.Status);
            Assert.AreEqual(0, overPlaces.Output.BatchCount);
            Assert.AreEqual("P-PLACES", overPlaces.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.Places, overPlaces.Output.FirstImpossibleReason);

            var overBoth = Plan(Pallets, new[] { new Pallet("P-BOTH", 500001, 3) }, 2, 500000);
            Assert.AreEqual(Outcome.Infeasible, overBoth.Status);
            Assert.AreEqual("P-BOTH", overBoth.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.MassAndPlaces, overBoth.Output.FirstImpossibleReason);

            // Wskazuje pierwszą niemożliwą paletę w kolejności kolejki (nie po ID ordinal).
            var multiple = new[]
            {
                new Pallet("Z-OK", 200000, 1),
                new Pallet("Z-FIRST", 200000, 4),
                new Pallet("A-SECOND", 900000, 1)
            };
            var firstResult = Plan(Pallets, multiple, 2, 500000);
            Assert.AreEqual(Outcome.Infeasible, firstResult.Status);
            Assert.AreEqual(0, firstResult.Output.BatchCount);
            Assert.AreEqual("Z-FIRST", firstResult.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.Places, firstResult.Output.FirstImpossibleReason);
        }

        [Test]
        public void HandlesExactLimitsEmptyQueueAndMaxValuesWithoutOverflow()
        {
            var empty = Plan(Pallets, Array.Empty<Pallet>(), 2, 500000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Planned, empty.Status);
            Assert.AreEqual(0, empty.Output.BatchCount);
            Assert.IsEmpty(empty.Output.Batches);
            Assert.IsNull(empty.Output.FirstImpossibleId);
            Assert.AreEqual(ImpossibleReason.None, empty.Output.FirstImpossibleReason);

            var exact = Plan(
                Pallets,
                new[]
                {
                    new Pallet("E1", 250000, 1),
                    new Pallet("E2", 250000, 1),
                    new Pallet("E3", 1, 1)
                },
                maxPlaces: 2,
                capacityG: 500000);
            Assert.AreEqual(Outcome.Planned, exact.Status);
            Assert.AreEqual(2, exact.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "E1", "E2" }, exact.Output.Batches[0].PalletIds);
            Assert.AreEqual(500000L, exact.Output.Batches[0].TotalMassG);
            Assert.AreEqual(2, exact.Output.Batches[0].TotalPlaces);
            CollectionAssert.AreEqual(new[] { "E3" }, exact.Output.Batches[1].PalletIds);
            Assert.AreEqual(1L, exact.Output.Batches[1].TotalMassG);
            Assert.AreEqual(1, exact.Output.Batches[1].TotalPlaces);

            // Granice long.MaxValue i int.MaxValue — brak przepełnienia przy sumowaniu.
            var maxSplit = Plan(
                Pallets,
                new[]
                {
                    new Pallet("M1", long.MaxValue, int.MaxValue),
                    new Pallet("M2", long.MaxValue, int.MaxValue)
                },
                maxPlaces: int.MaxValue,
                capacityG: long.MaxValue);
            Assert.AreEqual(Outcome.Planned, maxSplit.Status);
            Assert.AreEqual(2, maxSplit.Output.BatchCount);
            Assert.AreEqual(long.MaxValue, maxSplit.Output.Batches[0].TotalMassG);
            Assert.AreEqual(int.MaxValue, maxSplit.Output.Batches[0].TotalPlaces);
            Assert.AreEqual(long.MaxValue, maxSplit.Output.Batches[1].TotalMassG);
            Assert.AreEqual(int.MaxValue, maxSplit.Output.Batches[1].TotalPlaces);

            var maxPair = Plan(
                Pallets,
                new[]
                {
                    new Pallet("H1", long.MaxValue - 1, 1),
                    new Pallet("H2", 1, int.MaxValue - 1),
                    new Pallet("H3", 1, 1)
                },
                maxPlaces: int.MaxValue,
                capacityG: long.MaxValue);
            Assert.AreEqual(Outcome.Planned, maxPair.Status);
            Assert.AreEqual(2, maxPair.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "H1", "H2" }, maxPair.Output.Batches[0].PalletIds);
            Assert.AreEqual(long.MaxValue, maxPair.Output.Batches[0].TotalMassG);
            Assert.AreEqual(int.MaxValue, maxPair.Output.Batches[0].TotalPlaces);
            CollectionAssert.AreEqual(new[] { "H3" }, maxPair.Output.Batches[1].PalletIds);
        }

        [Test]
        public void ChecksCargoFitBeforeValidatingInputs()
        {
            var unknownNull = Plan(null, null, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Plan((CargoFit.Feature)16, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Plan(CargoFit.Feature.None, null, -5, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRefrig = Plan(CargoFit.Feature.Refrigeration, null, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Output);

            var incompatibleBulk = Plan(CargoFit.Feature.LooseBulk, null, 2, 500000);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleBulk.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleBulk.Status);
            Assert.IsNull(incompatibleBulk.Output);

            var compatibleCombined = Plan(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Pallet("P1", 100000, 1) },
                maxPlaces: 2,
                capacityG: 500000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleCombined.Fit);
            Assert.AreEqual(Outcome.Planned, compatibleCombined.Status);
            Assert.AreEqual(1, compatibleCombined.Output.BatchCount);
        }

        [Test]
        public void RejectsInvalidDataAndDoesNotMaskItBehindInfeasibility()
        {
            var valid = new[] { new Pallet("P1", 100000, 1) };

            AssertInvalid(Plan(Pallets, null, 2, 500000));
            AssertInvalid(Plan(Pallets, valid, 0, 500000));
            AssertInvalid(Plan(Pallets, valid, -1, 500000));
            AssertInvalid(Plan(Pallets, valid, 2, 0));
            AssertInvalid(Plan(Pallets, valid, 2, -10));

            AssertInvalid(Plan(Pallets, new[] { new Pallet(null, 1000, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("", 1000, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("   ", 1000, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet(" P1", 1000, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1 ", 1000, 1) }, 2, 500000));

            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1", 1000, 1), new Pallet("P1", 2000, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1", 0, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1", -1, 1) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1", 1000, 0) }, 2, 500000));
            AssertInvalid(Plan(Pallets, new[] { new Pallet("P1", 1000, -2) }, 2, 500000));

            // Wcześniejsza za ciężka paleta nie może zamaskować błędnych danych w dalszej pozycji.
            AssertInvalid(Plan(
                Pallets,
                new[] { new Pallet("OVER", 900000, 1), new Pallet("OVER", 1000, 1) },
                maxPlaces: 2,
                capacityG: 500000));
            AssertInvalid(Plan(
                Pallets,
                new[] { new Pallet("OVER", 900000, 1), new Pallet("BAD", 0, 1) },
                maxPlaces: 2,
                capacityG: 500000));

            // Rozróżnianie wielkości liter ordinal: "p1" i "P1" to dwa różne poprawne ID.
            var ordinal = Plan(
                Pallets,
                new[] { new Pallet("p1", 100000, 1), new Pallet("P1", 100000, 1) },
                maxPlaces: 2,
                capacityG: 500000);
            Assert.AreEqual(Outcome.Planned, ordinal.Status);
            Assert.AreEqual(1, ordinal.Output.BatchCount);
            CollectionAssert.AreEqual(new[] { "p1", "P1" }, ordinal.Output.Batches[0].PalletIds);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInput()
        {
            var queue = new[]
            {
                new Pallet("C-3", 170000, 1),
                new Pallet("a-1", 170000, 1),
                new Pallet("B-2", 170000, 1),
                new Pallet("A-4", 100000, 2)
            };
            var original = (Pallet[])queue.Clone();

            var first = Plan(Pallets, queue, maxPlaces: 2, capacityG: 400000);
            var second = Plan(Pallets, queue, maxPlaces: 2, capacityG: 400000);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.BatchCount, second.Output.BatchCount);
            Assert.AreEqual(first.Output.FirstImpossibleId, second.Output.FirstImpossibleId);
            Assert.AreEqual(first.Output.FirstImpossibleReason, second.Output.FirstImpossibleReason);

            for (int i = 0; i < first.Output.BatchCount; i++)
            {
                CollectionAssert.AreEqual(first.Output.Batches[i].PalletIds, second.Output.Batches[i].PalletIds);
                Assert.AreEqual(first.Output.Batches[i].TotalMassG, second.Output.Batches[i].TotalMassG);
                Assert.AreEqual(first.Output.Batches[i].TotalPlaces, second.Output.Batches[i].TotalPlaces);
            }

            CollectionAssert.AreEqual(original, queue);
        }

        private static void AssertInvalid((CargoFit.Verdict Fit, Outcome Status, Report Output) result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Output);
        }
    }
}
