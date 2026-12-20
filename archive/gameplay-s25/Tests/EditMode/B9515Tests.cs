using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Kind = Game.Gameplay.PotteryRunClosing.Kind;
using Operation = Game.Gameplay.PotteryRunClosing.Operation;
using Outcome = Game.Gameplay.PotteryRunClosing.Outcome;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie pottery workshop settlement (WORKING_VALUE).
    // Minutes are continuous simulation time; amounts are grosze.
    public sealed class B9515Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Shops = { "Hajnowka", "Bielsk" };

        private static Operation Pay(string id, string shop, long grosze, long minute) =>
            new Operation(id, shop, Kind.PaidTrip, grosze, minute);

        private static Operation Refund(string id, string shop, long grosze, long minute, string original) =>
            new Operation(id, shop, Kind.Refund, grosze, minute, original);

        private static Operation[] TypicalJournal() => new[]
        {
            Pay("P-old", "Bielsk", 4000, 100),
            Pay("P-A", "Bielsk", 12500, 2900),
            Pay("P-B", "Hajnowka", 8400, 3000),
            Pay("P-C", "Bielsk", 6100, 3100),
            Refund("R-A", "Bielsk", 2500, 3200, "P-A"),
            Refund("R-old", "Bielsk", 4000, 2880, "P-old")
        };

        [Test]
        public void TypicalDaySumsPaidTripsAndRefundsPerWorkshop()
        {
            var result = PotteryRunClosing.Close(Pallets, 2, Shops, TypicalJournal());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Closed, result.Status);
            Assert.IsNull(result.FailureId);
            Assert.IsNotNull(result.Report);
            Assert.AreEqual(2L, result.Report.Day);
            Assert.AreEqual(27000L, result.Report.PaidGrosze);
            Assert.AreEqual(6500L, result.Report.RefundGrosze);
            Assert.AreEqual(20500L, result.Report.BalanceGrosze);
            Assert.AreEqual(2, result.Report.Workshops.Count);

            var bielsk = result.Report.Workshops[0];
            Assert.AreEqual("Bielsk", bielsk.WorkshopId);
            Assert.AreEqual(18600L, bielsk.PaidGrosze);
            Assert.AreEqual(6500L, bielsk.RefundGrosze);
            Assert.AreEqual(12100L, bielsk.BalanceGrosze);
            CollectionAssert.AreEqual(new[] { "P-A", "P-C" }, bielsk.PaidIds.ToArray());
            CollectionAssert.AreEqual(new[] { "R-old", "R-A" }, bielsk.RefundIds.ToArray());

            var hajnowka = result.Report.Workshops[1];
            Assert.AreEqual("Hajnowka", hajnowka.WorkshopId);
            Assert.AreEqual(8400L, hajnowka.PaidGrosze);
            Assert.AreEqual(0L, hajnowka.RefundGrosze);
            Assert.AreEqual(8400L, hajnowka.BalanceGrosze);
            CollectionAssert.AreEqual(new[] { "P-B" }, hajnowka.PaidIds.ToArray());
            Assert.AreEqual(0, hajnowka.RefundIds.Count);
        }

        [Test]
        public void RefundAfterMidnightLowersNewDayAndMayGoNegative()
        {
            var shops = new[] { "Bielsk" };
            var journal = new[]
            {
                Pay("P1", "Bielsk", 9000, 1439),
                Refund("R1", "Bielsk", 9000, 1440, "P1")
            };

            var day0 = PotteryRunClosing.Close(Pallets, 0, shops, journal);
            Assert.AreEqual(Outcome.Closed, day0.Status);
            Assert.AreEqual(9000L, day0.Report.PaidGrosze);
            Assert.AreEqual(0L, day0.Report.RefundGrosze);
            Assert.AreEqual(9000L, day0.Report.BalanceGrosze);
            CollectionAssert.AreEqual(new[] { "P1" }, day0.Report.Workshops[0].PaidIds.ToArray());
            Assert.AreEqual(0, day0.Report.Workshops[0].RefundIds.Count);

            var day1 = PotteryRunClosing.Close(Pallets, 1, shops, journal);
            Assert.AreEqual(Outcome.Closed, day1.Status);
            Assert.AreEqual(0L, day1.Report.PaidGrosze);
            Assert.AreEqual(9000L, day1.Report.RefundGrosze);
            Assert.AreEqual(-9000L, day1.Report.BalanceGrosze);
            Assert.AreEqual(0, day1.Report.Workshops[0].PaidIds.Count);
            CollectionAssert.AreEqual(new[] { "R1" }, day1.Report.Workshops[0].RefundIds.ToArray());
        }

        [Test]
        public void MidnightMinuteBelongsToTheNewHalfOpenDay()
        {
            var shops = new[] { "Bielsk" };
            var journal = new[] { Pay("P-mid", "Bielsk", 1500, 1440) };

            var day0 = PotteryRunClosing.Close(Pallets, 0, shops, journal);
            Assert.AreEqual(0L, day0.Report.PaidGrosze);
            Assert.AreEqual(0, day0.Report.Workshops[0].PaidIds.Count);

            var day1 = PotteryRunClosing.Close(Pallets, 1, shops, journal);
            Assert.AreEqual(1500L, day1.Report.PaidGrosze);
            CollectionAssert.AreEqual(new[] { "P-mid" }, day1.Report.Workshops[0].PaidIds.ToArray());
        }

        [Test]
        public void SameMinuteTiesBreakByOrdinalId()
        {
            var shops = new[] { "Bielsk" };
            var journal = new[]
            {
                Pay("P-b", "Bielsk", 200, 50),
                Pay("P-a", "Bielsk", 300, 50)
            };

            var result = PotteryRunClosing.Close(Pallets, 0, shops, journal);
            Assert.AreEqual(Outcome.Closed, result.Status);
            Assert.AreEqual(500L, result.Report.PaidGrosze);
            CollectionAssert.AreEqual(new[] { "P-a", "P-b" }, result.Report.Workshops[0].PaidIds.ToArray());
        }

        [Test]
        public void CargoFitVerdictsGateClosing()
        {
            var unknownNull = PotteryRunClosing.Close(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Blocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Report);

            var unknownFlag = PotteryRunClosing.Close((CargoFit.Feature)16, 2, Shops, TypicalJournal());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Report);

            var incompatible = PotteryRunClosing.Close(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatible.MissingFeatures.ToArray());
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
            Assert.IsNull(incompatible.Report);

            var compatible = PotteryRunClosing.Close(
                Pallets | CargoFit.Feature.Refrigeration, 2, Shops, TypicalJournal());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(0, compatible.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Closed, compatible.Status);
            Assert.AreEqual(20500L, compatible.Report.BalanceGrosze);
        }

        [Test]
        public void RejectsInvalidDefinitionsRangesAndReferences()
        {
            var journal = TypicalJournal();

            AssertInvalid(PotteryRunClosing.Close(Pallets, -1, Shops, journal));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, null, journal));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, null));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, new[] { "Bielsk", "Bielsk" }, journal));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, new[] { " Bielsk" }, journal));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[] { Pay("P-A", "Bielsk", 1, 0), Pay("P-A", "Bielsk", 2, 1) }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[] { Pay("P-X", "Nieznana", 100, 10) }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[] { Pay("P-X", "Bielsk", 0, 10) }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[] { Pay("P-X", "Bielsk", 100, -1) }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[]
            {
                Pay("P-X", "Bielsk", 100, 10),
                Refund("R-X", "Bielsk", 50, 20, "brak")
            }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[]
            {
                Pay("P-X", "Bielsk", 100, 10),
                Refund("R-X", "Hajnowka", 50, 20, "P-X")
            }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[]
            {
                new Operation("P-X", "Bielsk", Kind.PaidTrip, 100, 10, "P-X")
            }));
            AssertInvalid(PotteryRunClosing.Close(Pallets, 2, Shops, new[]
            {
                new Operation("P-X", "Bielsk", (Kind)9, 100, 10)
            }));
        }

        [Test]
        public void DistinguishesInfeasibleRefundFromInvalidData()
        {
            var shops = new[] { "Bielsk" };

            var over = PotteryRunClosing.Close(Pallets, 0, shops, new[]
            {
                Pay("P1", "Bielsk", 1000, 10),
                Refund("R1", "Bielsk", 1001, 20, "P1")
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, over.Fit);
            Assert.AreEqual(Outcome.Infeasible, over.Status);
            Assert.AreEqual("R1", over.FailureId);
            Assert.IsNull(over.Report);

            var early = PotteryRunClosing.Close(Pallets, 0, shops, new[]
            {
                Pay("P1", "Bielsk", 1000, 30),
                Refund("R1", "Bielsk", 100, 20, "P1")
            });
            Assert.AreEqual(Outcome.Infeasible, early.Status);
            Assert.AreEqual("R1", early.FailureId);
            Assert.IsNull(early.Report);

            var sameMinute = PotteryRunClosing.Close(Pallets, 0, shops, new[]
            {
                Pay("P1", "Bielsk", 1000, 40),
                Refund("A-refund", "Bielsk", 100, 40, "P1")
            });
            Assert.AreEqual(Outcome.Infeasible, sameMinute.Status);
            Assert.AreEqual("A-refund", sameMinute.FailureId);
        }

        [Test]
        public void RejectsOverflowingWorkshopTotals()
        {
            var shops = new[] { "Bielsk" };
            var overflow = PotteryRunClosing.Close(Pallets, 0, shops, new[]
            {
                Pay("P1", "Bielsk", long.MaxValue, 10),
                Pay("P2", "Bielsk", 1, 11)
            });
            AssertInvalid(overflow);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var shops = (string[])Shops.Clone();
            var journal = TypicalJournal();
            var originalShops = (string[])shops.Clone();
            var originalJournal = (Operation[])journal.Clone();

            var first = PotteryRunClosing.Close(Pallets, 2, shops, journal);
            var second = PotteryRunClosing.Close(Pallets, 2, shops, journal);
            var reversed = journal.Reverse().ToArray();
            var third = PotteryRunClosing.Close(Pallets, 2, shops, reversed);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Report.BalanceGrosze, second.Report.BalanceGrosze);
            Assert.AreEqual(first.Report.PaidGrosze, third.Report.PaidGrosze);
            Assert.AreEqual(first.Report.RefundGrosze, third.Report.RefundGrosze);
            Assert.AreEqual(first.Report.BalanceGrosze, third.Report.BalanceGrosze);
            CollectionAssert.AreEqual(
                first.Report.Workshops[0].PaidIds.ToArray(),
                third.Report.Workshops[0].PaidIds.ToArray());
            CollectionAssert.AreEqual(
                first.Report.Workshops[0].RefundIds.ToArray(),
                third.Report.Workshops[0].RefundIds.ToArray());

            CollectionAssert.AreEqual(originalShops, shops);
            Assert.AreEqual(originalJournal.Length, journal.Length);
            for (int i = 0; i < journal.Length; i++)
            {
                Assert.AreEqual(originalJournal[i].Id, journal[i].Id);
                Assert.AreEqual(originalJournal[i].WorkshopId, journal[i].WorkshopId);
                Assert.AreEqual(originalJournal[i].Type, journal[i].Type);
                Assert.AreEqual(originalJournal[i].AmountGrosze, journal[i].AmountGrosze);
                Assert.AreEqual(originalJournal[i].BookedMinute, journal[i].BookedMinute);
                Assert.AreEqual(originalJournal[i].OriginalId, journal[i].OriginalId);
            }
        }

        private static void AssertInvalid(PotteryRunClosing.CloseResult result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Report);
        }
    }
}
