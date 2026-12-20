using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Stock = Game.Gameplay.CurlingSliderLoan.Stock;
using Reservation = Game.Gameplay.CurlingSliderLoan.Reservation;
using Outcome = Game.Gameplay.CurlingSliderLoan.Outcome;

namespace Game.Tests.EditMode
{
    public class B10005Tests
    {
        // WORKING_VALUE: fictional Podlasie curling tournament sizes, teams and simulation minutes.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalTournamentComputesPeakAndDeliveryWithoutMutatingInput()
        {
            var stock = new[]
            {
                new Stock("EU45", 4),
                new Stock("EU39", 2),
                new Stock("EU42", 5),
                new Stock("EU48", 1)
            };
            var reservations = new[]
            {
                new Reservation("R1", "DRZ-BIALYSTOK", "EU42", 540, 660, 4),
                new Reservation("R2", "DRZ-SUWALKI", "EU42", 600, 720, 3),
                new Reservation("R3", "DRZ-LOMZA", "EU39", 540, 600, 2),
                new Reservation("R4", "DRZ-AUGUSTOW", "EU45", 1380, 1500, 3)
            };

            var result = CurlingSliderLoan.Calculate(Pallets, stock, reservations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.DeliveryRequired, result.Status);
            Assert.IsNotNull(result.Sizes);
            Assert.AreEqual(4, result.Sizes.Count);

            Assert.AreEqual("EU39", result.Sizes[0].SizeId);
            Assert.AreEqual(2, result.Sizes[0].OnSite);
            Assert.AreEqual(2, result.Sizes[0].Peak);
            Assert.AreEqual(0, result.Sizes[0].ToDeliver);

            Assert.AreEqual("EU42", result.Sizes[1].SizeId);
            Assert.AreEqual(5, result.Sizes[1].OnSite);
            Assert.AreEqual(7, result.Sizes[1].Peak);
            Assert.AreEqual(2, result.Sizes[1].ToDeliver);

            Assert.AreEqual("EU45", result.Sizes[2].SizeId);
            Assert.AreEqual(4, result.Sizes[2].OnSite);
            Assert.AreEqual(3, result.Sizes[2].Peak);
            Assert.AreEqual(0, result.Sizes[2].ToDeliver);

            Assert.AreEqual("EU48", result.Sizes[3].SizeId);
            Assert.AreEqual(1, result.Sizes[3].OnSite);
            Assert.AreEqual(0, result.Sizes[3].Peak);
            Assert.AreEqual(0, result.Sizes[3].ToDeliver);

            // Verify input arrays were not reordered or altered.
            Assert.AreEqual("EU45", stock[0].SizeId);
            Assert.AreEqual("EU39", stock[1].SizeId);
            Assert.AreEqual("EU42", stock[2].SizeId);
            Assert.AreEqual("EU48", stock[3].SizeId);
            Assert.AreEqual("R1", reservations[0].Id);
            Assert.AreEqual("R2", reservations[1].Id);
            Assert.AreEqual("R3", reservations[2].Id);
            Assert.AreEqual("R4", reservations[3].Id);
        }

        [Test]
        public void SameMinuteReturnPrecedesIssueAndAvoidsDoubleCounting()
        {
            var stock = new[] { new Stock("EU42", 4) };
            var backToBack = new[]
            {
                new Reservation("R1", "DRZ-A", "EU42", 100, 160, 4),
                new Reservation("R2", "DRZ-B", "EU42", 160, 220, 4),
                new Reservation("R3", "DRZ-C", "EU42", 220, 280, 2),
                new Reservation("R4", "DRZ-D", "EU42", 220, 260, 2)
            };

            var exact = CurlingSliderLoan.Calculate(Pallets, stock, backToBack);
            Assert.AreEqual(CargoFit.Verdict.Compatible, exact.Fit);
            Assert.AreEqual(Outcome.Ready, exact.Status);
            Assert.AreEqual(1, exact.Sizes.Count);
            Assert.AreEqual(4, exact.Sizes[0].Peak);
            Assert.AreEqual(0, exact.Sizes[0].ToDeliver);

            var overlapping = new[]
            {
                new Reservation("R1", "DRZ-A", "EU42", 100, 160, 4),
                new Reservation("R2", "DRZ-B", "EU42", 159, 220, 4)
            };

            var overlapResult = CurlingSliderLoan.Calculate(Pallets, stock, overlapping);
            Assert.AreEqual(CargoFit.Verdict.Compatible, overlapResult.Fit);
            Assert.AreEqual(Outcome.DeliveryRequired, overlapResult.Status);
            Assert.AreEqual(8, overlapResult.Sizes[0].Peak);
            Assert.AreEqual(4, overlapResult.Sizes[0].ToDeliver);
        }

        [Test]
        public void ThreeCargoFitVerdictsCheckedBeforeValidation()
        {
            var unknownNull = CurlingSliderLoan.Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Sizes);

            var unknownFlag = CurlingSliderLoan.Calculate((CargoFit.Feature)999, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Sizes);

            var incompatNone = CurlingSliderLoan.Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatNone.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatNone.Status);
            Assert.IsNull(incompatNone.Sizes);

            var incompatRefrig = CurlingSliderLoan.Calculate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatRefrig.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatRefrig.Status);
            Assert.IsNull(incompatRefrig.Sizes);

            var compatExtra = CurlingSliderLoan.Calculate(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Stock>(),
                Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatExtra.Fit);
            Assert.AreEqual(Outcome.Ready, compatExtra.Status);
            Assert.IsNotNull(compatExtra.Sizes);
            Assert.AreEqual(0, compatExtra.Sizes.Count);
        }

        [Test]
        public void ExactStockAndZeroStockDistinguishReadyFromDeliveryRequired()
        {
            var zeroStockNoDemand = CurlingSliderLoan.Calculate(
                Pallets,
                new[] { new Stock("EU40", 0) },
                Array.Empty<Reservation>());
            Assert.AreEqual(Outcome.Ready, zeroStockNoDemand.Status);
            Assert.AreEqual(0, zeroStockNoDemand.Sizes[0].Peak);
            Assert.AreEqual(0, zeroStockNoDemand.Sizes[0].ToDeliver);

            var zeroStockWithDemand = CurlingSliderLoan.Calculate(
                Pallets,
                new[] { new Stock("EU40", 0) },
                new[] { new Reservation("R1", "DRZ-A", "EU40", 10, 40, 3) });
            Assert.AreEqual(Outcome.DeliveryRequired, zeroStockWithDemand.Status);
            Assert.AreEqual(3, zeroStockWithDemand.Sizes[0].Peak);
            Assert.AreEqual(3, zeroStockWithDemand.Sizes[0].ToDeliver);

            var exactStock = CurlingSliderLoan.Calculate(
                Pallets,
                new[] { new Stock("EU40", 3) },
                new[] { new Reservation("R1", "DRZ-A", "EU40", 10, 40, 3) });
            Assert.AreEqual(Outcome.Ready, exactStock.Status);
            Assert.AreEqual(3, exactStock.Sizes[0].Peak);
            Assert.AreEqual(0, exactStock.Sizes[0].ToDeliver);
        }

        [Test]
        public void RejectsInvalidDataReferencesRangesAndOverflow()
        {
            var validStock = new[] { new Stock("EU42", 2) };
            var validRes = Array.Empty<Reservation>();

            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, null, validRes));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, null));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, new[] { new Stock(" ", 1) }, validRes));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, new[] { new Stock("EU42", -1) }, validRes));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, new[] { new Stock("EU42", 1), new Stock("EU42", 2) }, validRes));

            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("", "T1", "EU42", 0, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[]
            {
                new Reservation("R1", "T1", "EU42", 0, 10, 1),
                new Reservation("R1", "T2", "EU42", 10, 20, 1)
            }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", " ", "EU42", 0, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "eu42", 0, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU99", 0, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU42", -1, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU42", 10, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU42", 11, 10, 1) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU42", 0, 10, 0) }));
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, validStock, new[] { new Reservation("R1", "T1", "EU42", 0, 10, -2) }));

            var overflowStock = new[] { new Stock("EU42", long.MaxValue) };
            AssertInvalid(CurlingSliderLoan.Calculate(Pallets, overflowStock, new[]
            {
                new Reservation("R1", "T1", "EU42", 0, 10, long.MaxValue),
                new Reservation("R2", "T2", "EU42", 5, 15, 1)
            }));

            var adjacentMax = CurlingSliderLoan.Calculate(Pallets, overflowStock, new[]
            {
                new Reservation("R1", "T1", "EU42", 0, 10, long.MaxValue),
                new Reservation("R2", "T2", "EU42", 10, long.MaxValue, long.MaxValue)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, adjacentMax.Fit);
            Assert.AreEqual(Outcome.Ready, adjacentMax.Status);
            Assert.AreEqual(long.MaxValue, adjacentMax.Sizes[0].Peak);
            Assert.AreEqual(0, adjacentMax.Sizes[0].ToDeliver);
        }

        [Test]
        public void OrdinalOrderingAndPermutationsAreRepeatable()
        {
            var stockA = new[]
            {
                new Stock("s1", 1),
                new Stock("eu42", 2),
                new Stock("S1", 3),
                new Stock("EU42", 4)
            };
            var stockB = new[]
            {
                new Stock("EU42", 4),
                new Stock("s1", 1),
                new Stock("S1", 3),
                new Stock("eu42", 2)
            };
            var resA = new[]
            {
                new Reservation("R1", "DRZ-A", "s1", 10, 50, 2),
                new Reservation("R2", "DRZ-B", "s1", 30, 60, 1),
                new Reservation("R3", "DRZ-C", "S1", 10, 30, 2),
                new Reservation("R4", "DRZ-D", "EU42", 20, 40, 4),
                new Reservation("R5", "DRZ-E", "eu42", 20, 40, 3),
                new Reservation("R6", "DRZ-F", "s1", 50, 80, 2)
            };
            var resB = new List<Reservation>(resA);
            resB.Reverse();

            var first = CurlingSliderLoan.Calculate(Pallets, stockA, resA);
            var second = CurlingSliderLoan.Calculate(Pallets, stockB, resB);
            var third = CurlingSliderLoan.Calculate(Pallets, stockA, resA);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Status, third.Status);
            Assert.AreEqual(Outcome.DeliveryRequired, first.Status);
            Assert.AreEqual(4, first.Sizes.Count);
            Assert.AreEqual(first.Sizes.Count, second.Sizes.Count);
            Assert.AreEqual(first.Sizes.Count, third.Sizes.Count);

            var expectedOrder = new[] { "EU42", "S1", "eu42", "s1" };
            var expectedPeaks = new long[] { 4, 2, 3, 3 };
            var expectedDeliver = new long[] { 0, 0, 1, 2 };

            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(expectedOrder[i], first.Sizes[i].SizeId);
                Assert.AreEqual(expectedPeaks[i], first.Sizes[i].Peak);
                Assert.AreEqual(expectedDeliver[i], first.Sizes[i].ToDeliver);

                Assert.AreEqual(first.Sizes[i].SizeId, second.Sizes[i].SizeId);
                Assert.AreEqual(first.Sizes[i].Peak, second.Sizes[i].Peak);
                Assert.AreEqual(first.Sizes[i].ToDeliver, second.Sizes[i].ToDeliver);

                Assert.AreEqual(first.Sizes[i].SizeId, third.Sizes[i].SizeId);
                Assert.AreEqual(first.Sizes[i].Peak, third.Sizes[i].Peak);
                Assert.AreEqual(first.Sizes[i].ToDeliver, third.Sizes[i].ToDeliver);
            }
        }

        private static void AssertInvalid((CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<CurlingSliderLoan.Demand> Sizes) result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Sizes);
        }
    }
}
