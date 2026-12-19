using System;
using Game.Gameplay;
using NUnit.Framework;
using CostEntry = Game.Gameplay.TableTennisNightLedger.CostEntry;
using Ledger = Game.Gameplay.TableTennisNightLedger;
using Trip = Game.Gameplay.TableTennisNightLedger.Trip;

namespace Game.Tests.EditMode
{
    // B-9715: fictional tournament scenario data, all amounts WORKING_VALUE (grosze).
    public sealed class B9715Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Halls = { "HALA-B", "HALA-A", "HALA-EMPTY" };

        [Test]
        public void TypicalScenarioGroupsPaidTripsAndSkipsUnpaidWithCosts()
        {
            var trips = new[]
            {
                new Trip("T-B1", "HALA-B", 200, 120000),
                new Trip("T-A2", "HALA-A", 1500, 50000),
                new Trip("T-A1", "HALA-A", 1300, 80000),
                new Trip("T-UNPAID", "HALA-A", null, 95000),
                new Trip("T-A3", "HALA-A", 1600, 30000)
            };
            var costs = new[]
            {
                new CostEntry("C-1", "T-A1", 25000),
                new CostEntry("C-2", "T-A1", 10000),
                new CostEntry("C-3", "T-A2", 60000),
                new CostEntry("C-4", "T-UNPAID", 40000),
                new CostEntry("C-5", "T-B1", 45000)
            };

            var result = Ledger.Summarize(Pallets, Halls, trips, costs);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Ledger.Outcome.Settled, result.Status);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(3, report.Rows.Count);
            Assert.AreEqual(4, report.PaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidTripCount);
            Assert.AreEqual(1, report.SkippedUnpaidCostCount);
            Assert.AreEqual(280000L, report.TotalRevenueGrosz);
            Assert.AreEqual(140000L, report.TotalCostGrosz);
            Assert.AreEqual(140000L, report.TotalBalanceGrosz);

            var r0 = report.Rows[0];
            Assert.AreEqual("HALA-A", r0.HallId);
            Assert.AreEqual(0L, r0.PaymentDay);
            Assert.AreEqual(0L, r0.DayStartMinute);
            Assert.AreEqual(1440L, r0.DayEndMinute);
            Assert.AreEqual(1, r0.TripCount);
            Assert.AreEqual(80000L, r0.RevenueGrosz);
            Assert.AreEqual(35000L, r0.CostGrosz);
            Assert.AreEqual(45000L, r0.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-A1" }, r0.TripIds);

            var r1 = report.Rows[1];
            Assert.AreEqual("HALA-A", r1.HallId);
            Assert.AreEqual(1L, r1.PaymentDay);
            Assert.AreEqual(1440L, r1.DayStartMinute);
            Assert.AreEqual(2880L, r1.DayEndMinute);
            Assert.AreEqual(2, r1.TripCount);
            Assert.AreEqual(80000L, r1.RevenueGrosz);
            Assert.AreEqual(60000L, r1.CostGrosz);
            Assert.AreEqual(20000L, r1.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-A2", "T-A3" }, r1.TripIds);

            var r2 = report.Rows[2];
            Assert.AreEqual("HALA-B", r2.HallId);
            Assert.AreEqual(0L, r2.PaymentDay);
            Assert.AreEqual(0L, r2.DayStartMinute);
            Assert.AreEqual(1440L, r2.DayEndMinute);
            Assert.AreEqual(1, r2.TripCount);
            Assert.AreEqual(120000L, r2.RevenueGrosz);
            Assert.AreEqual(45000L, r2.CostGrosz);
            Assert.AreEqual(75000L, r2.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-B1" }, r2.TripIds);
        }

        [Test]
        public void MidnightBoundaryAssignsPaymentToNextDay()
        {
            var halls = new[] { "HALA-A" };
            var trips = new[]
            {
                new Trip("T-0", "HALA-A", 0, 10000),
                new Trip("T-1439", "HALA-A", 1439, 20000),
                new Trip("T-1440", "HALA-A", 1440, 30000),
                new Trip("T-2879", "HALA-A", 2879, 40000),
                new Trip("T-2880", "HALA-A", 2880, 50000)
            };
            var costs = new[]
            {
                new CostEntry("C-1439", "T-1439", 5000),
                new CostEntry("C-1440", "T-1440", 35000),
                new CostEntry("C-2880", "T-2880", 10000)
            };

            var result = Ledger.Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(Ledger.Outcome.Settled, result.Status);
            Assert.AreEqual(3, result.Output.Rows.Count);

            var d0 = result.Output.Rows[0];
            Assert.AreEqual(0L, d0.PaymentDay);
            Assert.AreEqual(0L, d0.DayStartMinute);
            Assert.AreEqual(1440L, d0.DayEndMinute);
            Assert.AreEqual(2, d0.TripCount);
            Assert.AreEqual(30000L, d0.RevenueGrosz);
            Assert.AreEqual(5000L, d0.CostGrosz);
            Assert.AreEqual(25000L, d0.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-0", "T-1439" }, d0.TripIds);

            var d1 = result.Output.Rows[1];
            Assert.AreEqual(1L, d1.PaymentDay);
            Assert.AreEqual(1440L, d1.DayStartMinute);
            Assert.AreEqual(2880L, d1.DayEndMinute);
            Assert.AreEqual(2, d1.TripCount);
            Assert.AreEqual(70000L, d1.RevenueGrosz);
            Assert.AreEqual(35000L, d1.CostGrosz);
            Assert.AreEqual(35000L, d1.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-1440", "T-2879" }, d1.TripIds);

            var d2 = result.Output.Rows[2];
            Assert.AreEqual(2L, d2.PaymentDay);
            Assert.AreEqual(2880L, d2.DayStartMinute);
            Assert.AreEqual(4320L, d2.DayEndMinute);
            Assert.AreEqual(1, d2.TripCount);
            Assert.AreEqual(50000L, d2.RevenueGrosz);
            Assert.AreEqual(10000L, d2.CostGrosz);
            Assert.AreEqual(40000L, d2.BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "T-2880" }, d2.TripIds);

            Assert.AreEqual(150000L, result.Output.TotalRevenueGrosz);
            Assert.AreEqual(50000L, result.Output.TotalCostGrosz);
            Assert.AreEqual(100000L, result.Output.TotalBalanceGrosz);
        }

        [Test]
        public void PreservesEventOrderWithinSameMinuteAndOrdersHallsOrdinal()
        {
            var halls = new[] { "hala", "HALA" };
            var trips = new[]
            {
                new Trip("z-first", "hala", 1440, 1000),
                new Trip("a-second", "hala", 1440, 2000),
                new Trip("m-loss", "HALA", 1440, 500)
            };
            var costs = new[]
            {
                new CostEntry("c-loss", "m-loss", 2000)
            };

            var result = Ledger.Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(Ledger.Outcome.Settled, result.Status);
            Assert.AreEqual(2, result.Output.Rows.Count);

            Assert.AreEqual("HALA", result.Output.Rows[0].HallId);
            Assert.AreEqual(-1500L, result.Output.Rows[0].BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "m-loss" }, result.Output.Rows[0].TripIds);

            Assert.AreEqual("hala", result.Output.Rows[1].HallId);
            Assert.AreEqual(3000L, result.Output.Rows[1].BalanceGrosz);
            CollectionAssert.AreEqual(new[] { "z-first", "a-second" }, result.Output.Rows[1].TripIds);

            Assert.AreEqual(3500L, result.Output.TotalRevenueGrosz);
            Assert.AreEqual(2000L, result.Output.TotalCostGrosz);
            Assert.AreEqual(1500L, result.Output.TotalBalanceGrosz);
        }

        [Test]
        public void EmptyAndAllUnpaidInputsProduceZeroTotals()
        {
            var empty = Ledger.Summarize(Pallets, Halls, Array.Empty<Trip>(), Array.Empty<CostEntry>());
            Assert.AreEqual(Ledger.Outcome.Settled, empty.Status);
            Assert.AreEqual(0, empty.Output.Rows.Count);
            Assert.AreEqual(0, empty.Output.PaidTripCount);
            Assert.AreEqual(0, empty.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(0, empty.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(0L, empty.Output.TotalRevenueGrosz);
            Assert.AreEqual(0L, empty.Output.TotalCostGrosz);
            Assert.AreEqual(0L, empty.Output.TotalBalanceGrosz);

            var unpaidTrips = new[]
            {
                new Trip("U-1", "HALA-A", null, 10000),
                new Trip("U-2", "HALA-B", null, 20000)
            };
            var unpaidCosts = new[]
            {
                new CostEntry("CU-1", "U-1", long.MaxValue),
                new CostEntry("CU-2", "U-1", long.MaxValue)
            };

            var onlyUnpaid = Ledger.Summarize(Pallets, Halls, unpaidTrips, unpaidCosts);
            Assert.AreEqual(Ledger.Outcome.Settled, onlyUnpaid.Status);
            Assert.AreEqual(0, onlyUnpaid.Output.Rows.Count);
            Assert.AreEqual(0, onlyUnpaid.Output.PaidTripCount);
            Assert.AreEqual(2, onlyUnpaid.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(2, onlyUnpaid.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(0L, onlyUnpaid.Output.TotalRevenueGrosz);
            Assert.AreEqual(0L, onlyUnpaid.Output.TotalCostGrosz);
            Assert.AreEqual(0L, onlyUnpaid.Output.TotalBalanceGrosz);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = Ledger.Summarize(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(Ledger.Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownBits = Ledger.Summarize((CargoFit.Feature)8, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(Ledger.Outcome.FitBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var incompatibleNone = Ledger.Summarize(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(Ledger.Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRefrig = Ledger.Summarize(CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(Ledger.Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Output);

            var compatibleExtra = Ledger.Summarize(
                Pallets | CargoFit.Feature.Refrigeration,
                Halls,
                Array.Empty<Trip>(),
                Array.Empty<CostEntry>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(Ledger.Outcome.Settled, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndOverflows()
        {
            var validTrips = new[] { new Trip("T-1", "HALA-A", 1440, 1000) };
            var emptyTrips = Array.Empty<Trip>();
            var emptyCosts = Array.Empty<CostEntry>();

            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, null, emptyTrips, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, null, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, emptyTrips, null).Status);
            Assert.IsNull(Ledger.Summarize(Pallets, null, emptyTrips, emptyCosts).Output);

            // Hall IDs
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, new[] { " " }, emptyTrips, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, new[] { " HALA-A" }, emptyTrips, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, new[] { "HALA-A", "HALA-A" }, emptyTrips, emptyCosts).Status);

            // Trip IDs, references, ranges
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-1 ", "HALA-A", 0, 10) }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-1", "HALA-A", 0, 10), new Trip("T-1", "HALA-B", 1, 20) }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-1", "HALA-MISSING", 0, 10) }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-1", "HALA-A", -1, 10) }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-1", "HALA-A", 0, -1) }, emptyCosts).Status);

            // Cost IDs, references, ranges
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, validTrips,
                new[] { new CostEntry(" ", "T-1", 10) }).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, validTrips,
                new[] { new CostEntry("C-1", "T-1", 10), new CostEntry("C-1", "T-1", 20) }).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, validTrips,
                new[] { new CostEntry("C-1", "T-MISSING", 10) }).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, validTrips,
                new[] { new CostEntry("C-1", "T-1", -1) }).Status);

            // Overflows: group revenue, total revenue, group cost, day end
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[]
                {
                    new Trip("T-1", "HALA-A", 10, long.MaxValue),
                    new Trip("T-2", "HALA-A", 20, 1)
                }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[]
                {
                    new Trip("T-1", "HALA-A", 10, long.MaxValue),
                    new Trip("T-2", "HALA-B", 20, 1)
                }, emptyCosts).Status);
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls, validTrips,
                new[]
                {
                    new CostEntry("C-1", "T-1", long.MaxValue),
                    new CostEntry("C-2", "T-1", 1)
                }).Status);

            long maxDayStart = (long.MaxValue / Ledger.MinutesPerDay) * Ledger.MinutesPerDay;
            Assert.AreEqual(Ledger.Outcome.InvalidData, Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-OVER", "HALA-A", maxDayStart, 0) }, emptyCosts).Status);

            var lastSafe = Ledger.Summarize(Pallets, Halls,
                new[] { new Trip("T-SAFE", "HALA-A", maxDayStart - 1, 0) }, emptyCosts);
            Assert.AreEqual(Ledger.Outcome.Settled, lastSafe.Status);
            Assert.AreEqual(maxDayStart, lastSafe.Output.Rows[0].DayEndMinute);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var halls = new[] { "HALA-B", "HALA-A" };
            var trips = new[]
            {
                new Trip("T-2", "HALA-A", 1440, 30000),
                new Trip("T-1", "HALA-A", 1439, 10000),
                new Trip("T-3", "HALA-B", null, 5000)
            };
            var costs = new[]
            {
                new CostEntry("C-1", "T-2", 12000),
                new CostEntry("C-2", "T-3", 4000)
            };

            var origHalls = (string[])halls.Clone();
            var origTrips = (Trip[])trips.Clone();
            var origCosts = (CostEntry[])costs.Clone();

            var first = Ledger.Summarize(Pallets, halls, trips, costs);
            var second = Ledger.Summarize(Pallets, halls, trips, costs);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Rows.Count, second.Output.Rows.Count);
            Assert.AreEqual(first.Output.PaidTripCount, second.Output.PaidTripCount);
            Assert.AreEqual(first.Output.SkippedUnpaidTripCount, second.Output.SkippedUnpaidTripCount);
            Assert.AreEqual(first.Output.SkippedUnpaidCostCount, second.Output.SkippedUnpaidCostCount);
            Assert.AreEqual(first.Output.TotalRevenueGrosz, second.Output.TotalRevenueGrosz);
            Assert.AreEqual(first.Output.TotalCostGrosz, second.Output.TotalCostGrosz);
            Assert.AreEqual(first.Output.TotalBalanceGrosz, second.Output.TotalBalanceGrosz);

            for (int i = 0; i < first.Output.Rows.Count; i++)
            {
                Assert.AreEqual(first.Output.Rows[i].HallId, second.Output.Rows[i].HallId);
                Assert.AreEqual(first.Output.Rows[i].PaymentDay, second.Output.Rows[i].PaymentDay);
                Assert.AreEqual(first.Output.Rows[i].BalanceGrosz, second.Output.Rows[i].BalanceGrosz);
                CollectionAssert.AreEqual(first.Output.Rows[i].TripIds, second.Output.Rows[i].TripIds);
            }

            CollectionAssert.AreEqual(origHalls, halls);
            CollectionAssert.AreEqual(origTrips, trips);
            CollectionAssert.AreEqual(origCosts, costs);
        }
    }
}
