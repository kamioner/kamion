using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie curling tournament scenarios across midnight (D102).
    public class B10015Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalScenario_GroupsPaidTripsByHallAndDayAndSkipsUnpaid()
        {
            var halls = new[] { "Hala-a", "Hala-B", "Hala-Pusta" };
            var trips = new[]
            {
                new Trip("K-01", "Hala-a", 1439L, 120000L),
                new Trip("K-02", "Hala-a", 1439L, 80000L),
                new Trip("K-03", "Hala-a", 1440L, 150000L),
                new Trip("K-04", "Hala-a", null, 99000L),
                new Trip("K-05", "Hala-B", 1500L, 40000L),
                new Trip("K-06", "Hala-B", 1440L, 30000L)
            };
            var costs = new[]
            {
                new CostEntry("C-01", "K-01", 45000L),
                new CostEntry("C-02", "K-01", 15000L),
                new CostEntry("C-03", "K-02", 20000L),
                new CostEntry("C-04", "K-04", 33000L),
                new CostEntry("C-05", "K-06", 55000L)
            };

            var result = Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.IsNull(result.Reason);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(5, report.PaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidCostCount);
            Assert.AreEqual(420000L, report.TotalRevenueGrosz);
            Assert.AreEqual(135000L, report.TotalCostGrosz);
            Assert.AreEqual(285000L, report.TotalBalanceGrosz);
            Assert.AreEqual(3, report.Rows.Count);

            // Row 0: Hala-B precedes Hala-a under StringComparer.Ordinal.
            var r0 = report.Rows[0];
            Assert.AreEqual("Hala-B", r0.HallId);
            Assert.AreEqual(1L, r0.PaymentDay);
            Assert.AreEqual(1440L, r0.DayStartMinute);
            Assert.AreEqual(2880L, r0.DayEndMinute);
            Assert.AreEqual(2, r0.TripCount);
            Assert.AreEqual(70000L, r0.RevenueGrosz);
            Assert.AreEqual(55000L, r0.CostGrosz);
            Assert.AreEqual(15000L, r0.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "K-06", "K-05" }, r0.TripIds);
            CollectionAssert.AreEqual(new[] { "C-05" }, r0.CostIds);

            // Row 1: Hala-a, day 0 [0, 1440), equal-minute tie keeps input order.
            var r1 = report.Rows[1];
            Assert.AreEqual("Hala-a", r1.HallId);
            Assert.AreEqual(0L, r1.PaymentDay);
            Assert.AreEqual(0L, r1.DayStartMinute);
            Assert.AreEqual(1440L, r1.DayEndMinute);
            Assert.AreEqual(2, r1.TripCount);
            Assert.AreEqual(200000L, r1.RevenueGrosz);
            Assert.AreEqual(80000L, r1.CostGrosz);
            Assert.AreEqual(120000L, r1.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "K-01", "K-02" }, r1.TripIds);
            CollectionAssert.AreEqual(new[] { "C-01", "C-02", "C-03" }, r1.CostIds);

            // Row 2: Hala-a, day 1 [1440, 2880), paid trip with no costs.
            var r2 = report.Rows[2];
            Assert.AreEqual("Hala-a", r2.HallId);
            Assert.AreEqual(1L, r2.PaymentDay);
            Assert.AreEqual(1440L, r2.DayStartMinute);
            Assert.AreEqual(2880L, r2.DayEndMinute);
            Assert.AreEqual(1, r2.TripCount);
            Assert.AreEqual(150000L, r2.RevenueGrosz);
            Assert.AreEqual(0L, r2.CostGrosz);
            Assert.AreEqual(150000L, r2.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "K-03" }, r2.TripIds);
            Assert.AreEqual(0, r2.CostIds.Count);
        }

        [Test]
        public void MidnightBoundary_PaymentAtExactMidnightBelongsToNextDay()
        {
            var halls = new[] { "Lodowisko-1" };
            var trips = new[]
            {
                new Trip("T0", "Lodowisko-1", 0L, 1000L),
                new Trip("T1", "Lodowisko-1", 1439L, 2000L),
                new Trip("T2", "Lodowisko-1", 1440L, 3000L),
                new Trip("T3", "Lodowisko-1", 2879L, 4000L),
                new Trip("T4", "Lodowisko-1", 2880L, 5000L)
            };
            var costs = new[]
            {
                new CostEntry("F2", "T2", 4500L) // negative balance on day 1 is valid
            };

            var result = Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            Assert.AreEqual(3, report.Rows.Count);
            Assert.AreEqual(0L, report.Rows[0].PaymentDay);
            Assert.AreEqual(0L, report.Rows[0].DayStartMinute);
            Assert.AreEqual(1440L, report.Rows[0].DayEndMinute);
            CollectionAssert.AreEqual(new[] { "T0", "T1" }, report.Rows[0].TripIds);
            Assert.AreEqual(3000L, report.Rows[0].RevenueGrosz);

            Assert.AreEqual(1L, report.Rows[1].PaymentDay);
            Assert.AreEqual(1440L, report.Rows[1].DayStartMinute);
            Assert.AreEqual(2880L, report.Rows[1].DayEndMinute);
            CollectionAssert.AreEqual(new[] { "T2", "T3" }, report.Rows[1].TripIds);
            Assert.AreEqual(7000L, report.Rows[1].RevenueGrosz);
            Assert.AreEqual(4500L, report.Rows[1].CostGrosz);
            Assert.AreEqual(2500L, report.Rows[1].BalanceGrosz);

            Assert.AreEqual(2L, report.Rows[2].PaymentDay);
            Assert.AreEqual(2880L, report.Rows[2].DayStartMinute);
            Assert.AreEqual(4320L, report.Rows[2].DayEndMinute);
            CollectionAssert.AreEqual(new[] { "T4" }, report.Rows[2].TripIds);
            Assert.AreEqual(5000L, report.Rows[2].RevenueGrosz);
        }

        [Test]
        public void CargoFitGate_ReturnsVerdictWithoutReportBeforeValidation()
        {
            var unknownNull = Summarize(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Summarize((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Summarize(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRefrig = Summarize(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Output);

            var compatibleCombined = Summarize(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                new[] { "H1" },
                new[] { new Trip("T1", "H1", 10L, 500L) },
                Array.Empty<CostEntry>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleCombined.Verdict);
            Assert.AreEqual(0, compatibleCombined.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Settled, compatibleCombined.Status);
            Assert.AreEqual(1, compatibleCombined.Output.PaidTripCount);
        }

        [Test]
        public void InvalidData_RejectsNullsBadIdsDuplicatesUnknownRefsAndNegativeValues()
        {
            var validHalls = new[] { "H1" };
            var validTrips = new[] { new Trip("T1", "H1", 10L, 100L) };
            var validCosts = new[] { new CostEntry("C1", "T1", 10L) };

            AssertInvalid(Summarize(Pallets, null, validTrips, validCosts));
            AssertInvalid(Summarize(Pallets, validHalls, null, validCosts));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, null));

            AssertInvalid(Summarize(Pallets, new string[] { null }, Array.Empty<Trip>(), Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, new[] { " " }, Array.Empty<Trip>(), Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, new[] { " H1" }, Array.Empty<Trip>(), Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, new[] { "H1", "H1" }, Array.Empty<Trip>(), Array.Empty<CostEntry>()));

            AssertInvalid(Summarize(Pallets, validHalls, new[] { default(Trip) }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { new Trip("T1 ", "H1", 10L, 100L) }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { validTrips[0], validTrips[0] }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { new Trip("T2", "MISSING", 10L, 100L) }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { new Trip("T2", null, 10L, 100L) }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { new Trip("T2", "H1", -1L, 100L) }, Array.Empty<CostEntry>()));
            AssertInvalid(Summarize(Pallets, validHalls, new[] { new Trip("T2", "H1", 10L, -1L) }, Array.Empty<CostEntry>()));

            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { default(CostEntry) }));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { new CostEntry(" C1", "T1", 10L) }));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { validCosts[0], validCosts[0] }));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { new CostEntry("C2", "UNKNOWN", 10L) }));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { new CostEntry("C2", null, 10L) }));
            AssertInvalid(Summarize(Pallets, validHalls, validTrips, new[] { new CostEntry("C2", "T1", -1L) }));
        }

        [Test]
        public void OverflowProtection_ReturnsInvalidDataWithoutWrapAround()
        {
            var halls = new[] { "H1", "H2" };

            AssertInvalid(Summarize(
                Pallets,
                halls,
                new[] { new Trip("T1", "H1", long.MaxValue, 100L) },
                Array.Empty<CostEntry>()));

            AssertInvalid(Summarize(
                Pallets,
                halls,
                new[]
                {
                    new Trip("T1", "H1", 10L, long.MaxValue),
                    new Trip("T2", "H1", 20L, 1L)
                },
                Array.Empty<CostEntry>()));

            AssertInvalid(Summarize(
                Pallets,
                halls,
                new[]
                {
                    new Trip("T1", "H1", 10L, long.MaxValue),
                    new Trip("T2", "H2", 20L, 1L)
                },
                Array.Empty<CostEntry>()));

            AssertInvalid(Summarize(
                Pallets,
                halls,
                new[] { new Trip("T1", "H1", 10L, 100L) },
                new[]
                {
                    new CostEntry("C1", "T1", long.MaxValue),
                    new CostEntry("C2", "T1", 1L)
                }));

            AssertInvalid(Summarize(
                Pallets,
                halls,
                new[]
                {
                    new Trip("T1", "H1", 10L, 100L),
                    new Trip("T2", "H2", 10L, 100L)
                },
                new[]
                {
                    new CostEntry("C1", "T1", long.MaxValue),
                    new CostEntry("C2", "T2", 1L)
                }));
        }

        [Test]
        public void ZeroPaidTripsNegativeBalanceAndZeroRevenue_AreValidSettledReports()
        {
            var empty = Summarize(Pallets, Array.Empty<string>(), Array.Empty<Trip>(), Array.Empty<CostEntry>());
            Assert.AreEqual(Outcome.Settled, empty.Status);
            Assert.AreEqual(0, empty.Output.Rows.Count);
            Assert.AreEqual(0, empty.Output.PaidTripCount);
            Assert.AreEqual(0L, empty.Output.TotalBalanceGrosz);

            var onlyUnpaid = Summarize(
                Pallets,
                new[] { "H1" },
                new[] { new Trip("U1", "H1", null, 5000L) },
                new[] { new CostEntry("UC1", "U1", 1200L) });
            Assert.AreEqual(Outcome.Settled, onlyUnpaid.Status);
            Assert.AreEqual(0, onlyUnpaid.Output.Rows.Count);
            Assert.AreEqual(0, onlyUnpaid.Output.PaidTripCount);
            Assert.AreEqual(1, onlyUnpaid.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(1, onlyUnpaid.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(0L, onlyUnpaid.Output.TotalCostGrosz);

            var loss = Summarize(
                Pallets,
                new[] { "H1" },
                new[] { new Trip("Z1", "H1", 1440L, 0L) },
                new[] { new CostEntry("ZC1", "Z1", 7500L) });
            Assert.AreEqual(Outcome.Settled, loss.Status);
            Assert.AreEqual(1, loss.Output.Rows.Count);
            Assert.AreEqual(0L, loss.Output.Rows[0].RevenueGrosz);
            Assert.AreEqual(7500L, loss.Output.Rows[0].CostGrosz);
            Assert.AreEqual(-7500L, loss.Output.Rows[0].BalanceGrosz);
            Assert.AreEqual(-7500L, loss.Output.TotalBalanceGrosz);
        }

        [Test]
        public void DeterminismAndImmutability_RepeatedCallsMatchAndInputsStayUnchanged()
        {
            var halls = new[] { "hala-z", "Hala-Z", "hala-a" };
            var trips = new[]
            {
                new Trip("t1", "hala-z", 100L, 2000L),
                new Trip("T1", "Hala-Z", 100L, 3000L),
                new Trip("t2", "hala-a", 1440L, 4000L),
                new Trip("t3", "hala-z", 50L, 1000L)
            };
            var costs = new[]
            {
                new CostEntry("c2", "t1", 500L),
                new CostEntry("c1", "t3", 300L),
                new CostEntry("c3", "t1", 200L)
            };

            var hallsSnapshot = (string[])halls.Clone();
            var tripsSnapshot = (Trip[])trips.Clone();
            var costsSnapshot = (CostEntry[])costs.Clone();

            var first = Summarize(Pallets, halls, trips, costs);
            var second = Summarize(Pallets, halls, trips, costs);

            CollectionAssert.AreEqual(hallsSnapshot, halls);
            CollectionAssert.AreEqual(tripsSnapshot, trips);
            CollectionAssert.AreEqual(costsSnapshot, costs);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual(Outcome.Settled, second.Status);
            Assert.AreEqual(first.Output.Rows.Count, second.Output.Rows.Count);
            Assert.AreEqual(first.Output.TotalRevenueGrosz, second.Output.TotalRevenueGrosz);
            Assert.AreEqual(first.Output.TotalCostGrosz, second.Output.TotalCostGrosz);
            Assert.AreEqual(first.Output.TotalBalanceGrosz, second.Output.TotalBalanceGrosz);

            // Ordinal order: Hala-Z < hala-a < hala-z
            Assert.AreEqual("Hala-Z", first.Output.Rows[0].HallId);
            Assert.AreEqual("hala-a", first.Output.Rows[1].HallId);
            Assert.AreEqual("hala-z", first.Output.Rows[2].HallId);

            // Chronological order within hala-z: t3 (50) before t1 (100); costs keep input order.
            CollectionAssert.AreEqual(new[] { "t3", "t1" }, first.Output.Rows[2].TripIds);
            CollectionAssert.AreEqual(new[] { "c2", "c1", "c3" }, first.Output.Rows[2].CostIds);

            for (int i = 0; i < first.Output.Rows.Count; i++)
            {
                Assert.AreEqual(first.Output.Rows[i].HallId, second.Output.Rows[i].HallId);
                Assert.AreEqual(first.Output.Rows[i].PaymentDay, second.Output.Rows[i].PaymentDay);
                Assert.AreEqual(first.Output.Rows[i].BalanceGrosz, second.Output.Rows[i].BalanceGrosz);
                CollectionAssert.AreEqual(first.Output.Rows[i].TripIds, second.Output.Rows[i].TripIds);
                CollectionAssert.AreEqual(first.Output.Rows[i].CostIds, second.Output.Rows[i].CostIds);
            }
        }

        private static void AssertInvalid(Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Output);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Reason));
        }
    }
}
