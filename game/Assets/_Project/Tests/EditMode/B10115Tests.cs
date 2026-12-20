using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HandballMidnightLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie handball tournament scenario; amounts in grosze (PLN).
    // Fixed fuel cost entries represent fuel computed from settings price per D102.
    public class B10115Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] DefaultHalls = { "hala-a", "HALA-Z", "hala-unused" };

        private static void AssertRow(
            GroupRow row,
            long day,
            long startMinute,
            long endMinute,
            string hallId,
            int tripCount,
            long revenueGrosz,
            long costGrosz,
            long balanceGrosz,
            string[] expectedTripIds,
            string[] expectedCostIds)
        {
            Assert.AreEqual(day, row.PaymentDay);
            Assert.AreEqual(startMinute, row.DayStartMinute);
            Assert.AreEqual(endMinute, row.DayEndMinute);
            Assert.AreEqual(hallId, row.HallId);
            Assert.AreEqual(tripCount, row.TripCount);
            Assert.AreEqual(revenueGrosz, row.RevenueGrosz);
            Assert.AreEqual(costGrosz, row.CostGrosz);
            Assert.AreEqual(balanceGrosz, row.BalanceGrosz);
            CollectionAssert.AreEqual(expectedTripIds, row.TripIds);
            CollectionAssert.AreEqual(expectedCostIds, row.CostIds);
        }

        [Test]
        public void GroupsPaidTripsByDayAndHallInOrdinalOrderAndSkipsUnpaid()
        {
            // WORKING_VALUE: fictional tournament deliveries and assigned PLN grosz costs.
            var trips = new[]
            {
                new Trip("t-late", "HALA-Z", 900, 120000),
                new Trip("t-tie-1", "HALA-Z", 600, 80000),
                new Trip("t-unpaid", "HALA-Z", null, 50000),
                new Trip("t-tie-2", "HALA-Z", 600, 70000),
                new Trip("t-loss", "hala-a", 720, 40000),
                new Trip("t-day1", "hala-a", 1500, 95000)
            };
            var costs = new[]
            {
                new CostEntry("c-fuel-1", "t-tie-1", 18000),
                new CostEntry("c-toll-1", "t-tie-1", 4000),
                new CostEntry("c-skip", "t-unpaid", 15000),
                new CostEntry("c-fuel-2", "t-late", 22000),
                new CostEntry("c-loss", "t-loss", 55000),
                new CostEntry("c-day1", "t-day1", 25000)
            };

            Result result = Summarize(Pallets, DefaultHalls, trips, costs);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.IsNull(result.Reason);
            Assert.IsNotNull(result.Output);

            Report report = result.Output;
            Assert.AreEqual(3, report.Rows.Count);
            Assert.AreEqual(5, report.PaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidCostCount);
            Assert.AreEqual(405000, report.TotalRevenueGrosz);
            Assert.AreEqual(124000, report.TotalCostGrosz);
            Assert.AreEqual(281000, report.TotalBalanceGrosz);

            // Ordinal sort: "HALA-Z" < "hala-a". Day 0 rows before day 1.
            AssertRow(
                report.Rows[0], 0, 0, 1440, "HALA-Z", 3,
                270000, 44000, 226000,
                new[] { "t-tie-1", "t-tie-2", "t-late" },
                new[] { "c-fuel-1", "c-toll-1", "c-fuel-2" });
            AssertRow(
                report.Rows[1], 0, 0, 1440, "hala-a", 1,
                40000, 55000, -15000,
                new[] { "t-loss" },
                new[] { "c-loss" });
            AssertRow(
                report.Rows[2], 1, 1440, 2880, "hala-a", 1,
                95000, 25000, 70000,
                new[] { "t-day1" },
                new[] { "c-day1" });
        }

        [Test]
        public void PaymentExactlyAtMidnightBelongsToNextDay()
        {
            var trips = new[]
            {
                new Trip("t-0", "hala-a", 0, 10000),
                new Trip("t-1439", "hala-a", 1439, 20000),
                new Trip("t-1440", "hala-a", 1440, 30000),
                new Trip("t-2879", "hala-a", 2879, 40000),
                new Trip("t-2880", "hala-a", 2880, 50000)
            };
            var costs = new[]
            {
                new CostEntry("c-0", "t-0", 1000),
                new CostEntry("c-1439", "t-1439", 2000),
                new CostEntry("c-1440", "t-1440", 3000),
                new CostEntry("c-2879", "t-2879", 4000),
                new CostEntry("c-2880", "t-2880", 5000)
            };

            Result result = Summarize(Pallets, DefaultHalls, trips, costs);

            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(3, result.Output.Rows.Count);
            AssertRow(
                result.Output.Rows[0], 0, 0, 1440, "hala-a", 2,
                30000, 3000, 27000,
                new[] { "t-0", "t-1439" },
                new[] { "c-0", "c-1439" });
            AssertRow(
                result.Output.Rows[1], 1, 1440, 2880, "hala-a", 2,
                70000, 7000, 63000,
                new[] { "t-1440", "t-2879" },
                new[] { "c-1440", "c-2879" });
            AssertRow(
                result.Output.Rows[2], 2, 2880, 4320, "hala-a", 1,
                50000, 5000, 45000,
                new[] { "t-2880" },
                new[] { "c-2880" });
            Assert.AreEqual(150000, result.Output.TotalRevenueGrosz);
            Assert.AreEqual(15000, result.Output.TotalCostGrosz);
            Assert.AreEqual(135000, result.Output.TotalBalanceGrosz);
        }

        [Test]
        public void AllUnpaidOrEmptyScenarioSettlesWithZeroRows()
        {
            Result empty = Summarize(Pallets, Array.Empty<string>(), Array.Empty<Trip>(), Array.Empty<CostEntry>());
            Assert.AreEqual(Outcome.Settled, empty.Status);
            Assert.AreEqual(0, empty.Output.Rows.Count);
            Assert.AreEqual(0, empty.Output.PaidTripCount);
            Assert.AreEqual(0, empty.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(0, empty.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(0, empty.Output.TotalBalanceGrosz);

            var unpaidTrips = new[] { new Trip("u1", "hala-a", null, 12000) };
            var unpaidCosts = new[] { new CostEntry("cu1", "u1", 3000) };
            Result onlyUnpaid = Summarize(Pallets, DefaultHalls, unpaidTrips, unpaidCosts);
            Assert.AreEqual(Outcome.Settled, onlyUnpaid.Status);
            Assert.AreEqual(0, onlyUnpaid.Output.Rows.Count);
            Assert.AreEqual(0, onlyUnpaid.Output.PaidTripCount);
            Assert.AreEqual(1, onlyUnpaid.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(1, onlyUnpaid.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(0, onlyUnpaid.Output.TotalRevenueGrosz);
            Assert.AreEqual(0, onlyUnpaid.Output.TotalCostGrosz);
            Assert.AreEqual(0, onlyUnpaid.Output.TotalBalanceGrosz);
        }

        [Test]
        public void ChecksCargoFitPalletsBeforeScenarioValidation()
        {
            Result unknownNull = Summarize(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);
            Assert.IsNotEmpty(unknownNull.Reason);

            Result unknownFlag = Summarize((CargoFit.Feature)99, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            Result incompatibleNone = Summarize(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);
            Assert.IsNull(incompatibleNone.Output);

            Result incompatibleRefrig = Summarize(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRefrig.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.IsNull(incompatibleRefrig.Output);

            Result compatibleSuperset = Summarize(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                DefaultHalls,
                new[] { new Trip("t1", "hala-a", 10, 5000) },
                Array.Empty<CostEntry>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleSuperset.Verdict);
            Assert.AreEqual(Outcome.Settled, compatibleSuperset.Status);
            Assert.AreEqual(1, compatibleSuperset.Output.Rows.Count);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndNulls()
        {
            var validTrip = new Trip("t1", "hala-a", 10, 1000);
            var validTrips = new[] { validTrip };
            var validCosts = new[] { new CostEntry("c1", "t1", 200) };

            Result[] invalidCases =
            {
                Summarize(Pallets, null, validTrips, validCosts),
                Summarize(Pallets, DefaultHalls, null, validCosts),
                Summarize(Pallets, DefaultHalls, validTrips, null),
                Summarize(Pallets, new[] { " " }, Array.Empty<Trip>(), Array.Empty<CostEntry>()),
                Summarize(Pallets, new[] { " hala-a" }, Array.Empty<Trip>(), Array.Empty<CostEntry>()),
                Summarize(Pallets, new[] { "hala-a", "hala-a" }, validTrips, validCosts),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("", "hala-a", 10, 0) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("t1 ", "hala-a", 10, 0) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, new[] { validTrip, new Trip("t1", "hala-a", null, 0) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("t1", "HALA-A", 10, 0) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("t1", "hala-a", -1, 0) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("t1", "hala-a", 10, -1) }, Array.Empty<CostEntry>()),
                Summarize(Pallets, DefaultHalls, validTrips, new[] { new CostEntry(" ", "t1", 0) }),
                Summarize(Pallets, DefaultHalls, validTrips, new[] { new CostEntry("c1", "t1", 0), new CostEntry("c1", "t1", 1) }),
                Summarize(Pallets, DefaultHalls, new[] { new Trip("u1", "hala-a", null, 0) }, new[] { new CostEntry("c1", "u1", 0), new CostEntry("c1", "u1", 1) }),
                Summarize(Pallets, DefaultHalls, validTrips, new[] { new CostEntry("c1", "missing-trip", 0) }),
                Summarize(Pallets, DefaultHalls, validTrips, new[] { new CostEntry("c1", "t1", -1) })
            };

            for (int i = 0; i < invalidCases.Length; i++)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalidCases[i].Verdict, "Case " + i);
                Assert.AreEqual(Outcome.InvalidData, invalidCases[i].Status, "Case " + i);
                Assert.IsNull(invalidCases[i].Output, "Case " + i);
                Assert.IsNotEmpty(invalidCases[i].Reason, "Case " + i);
            }
        }

        [Test]
        public void RejectsArithmeticOverflowsForTotalsAndDayWindow()
        {
            Result groupRevOverflow = Summarize(
                Pallets,
                DefaultHalls,
                new[]
                {
                    new Trip("t1", "hala-a", 10, long.MaxValue),
                    new Trip("t2", "hala-a", 20, 1)
                },
                Array.Empty<CostEntry>());
            Assert.AreEqual(Outcome.InvalidData, groupRevOverflow.Status);
            Assert.IsNull(groupRevOverflow.Output);

            Result groupCostOverflow = Summarize(
                Pallets,
                DefaultHalls,
                new[] { new Trip("t1", "hala-a", 10, 0) },
                new[]
                {
                    new CostEntry("c1", "t1", long.MaxValue),
                    new CostEntry("c2", "t1", 1)
                });
            Assert.AreEqual(Outcome.InvalidData, groupCostOverflow.Status);
            Assert.IsNull(groupCostOverflow.Output);

            Result totalRevOverflow = Summarize(
                Pallets,
                DefaultHalls,
                new[]
                {
                    new Trip("t1", "hala-a", 10, long.MaxValue),
                    new Trip("t2", "HALA-Z", 10, 1)
                },
                Array.Empty<CostEntry>());
            Assert.AreEqual(Outcome.InvalidData, totalRevOverflow.Status);
            Assert.IsNull(totalRevOverflow.Output);

            Result totalCostOverflow = Summarize(
                Pallets,
                DefaultHalls,
                new[]
                {
                    new Trip("t1", "hala-a", 10, 0),
                    new Trip("t2", "HALA-Z", 10, 0)
                },
                new[]
                {
                    new CostEntry("c1", "t1", long.MaxValue),
                    new CostEntry("c2", "t2", 1)
                });
            Assert.AreEqual(Outcome.InvalidData, totalCostOverflow.Status);
            Assert.IsNull(totalCostOverflow.Output);

            Result dayEndOverflow = Summarize(
                Pallets,
                DefaultHalls,
                new[] { new Trip("t1", "hala-a", long.MaxValue, 100) },
                Array.Empty<CostEntry>());
            Assert.AreEqual(Outcome.InvalidData, dayEndOverflow.Status);
            Assert.IsNull(dayEndOverflow.Output);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var halls = new[] { "hala-a", "HALA-Z" };
            var trips = new[]
            {
                new Trip("t2", "hala-a", 1440, 20000),
                new Trip("t1", "HALA-Z", 500, 15000),
                new Trip("tu", "HALA-Z", null, 5000)
            };
            var costs = new[]
            {
                new CostEntry("c2", "t2", 4000),
                new CostEntry("c1", "t1", 3000),
                new CostEntry("cu", "tu", 1000)
            };
            var hallsCopy = (string[])halls.Clone();
            var tripsCopy = (Trip[])trips.Clone();
            var costsCopy = (CostEntry[])costs.Clone();

            Result first = Summarize(Pallets, halls, trips, costs);
            Result second = Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual(Outcome.Settled, second.Status);
            Assert.AreEqual(first.Output.Rows.Count, second.Output.Rows.Count);
            Assert.AreEqual(first.Output.TotalRevenueGrosz, second.Output.TotalRevenueGrosz);
            Assert.AreEqual(first.Output.TotalCostGrosz, second.Output.TotalCostGrosz);
            Assert.AreEqual(first.Output.TotalBalanceGrosz, second.Output.TotalBalanceGrosz);
            for (int i = 0; i < first.Output.Rows.Count; i++)
            {
                GroupRow a = first.Output.Rows[i];
                GroupRow b = second.Output.Rows[i];
                AssertRow(
                    b, a.PaymentDay, a.DayStartMinute, a.DayEndMinute, a.HallId,
                    a.TripCount, a.RevenueGrosz, a.CostGrosz, a.BalanceGrosz,
                    new System.Collections.Generic.List<string>(a.TripIds).ToArray(),
                    new System.Collections.Generic.List<string>(a.CostIds).ToArray());
            }

            CollectionAssert.AreEqual(hallsCopy, halls);
            CollectionAssert.AreEqual(tripsCopy, trips);
            CollectionAssert.AreEqual(costsCopy, costs);
        }
    }
}
