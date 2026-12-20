using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReliefMapLedger;

namespace Game.Tests.EditMode
{
    public class B8815Tests
    {
        // WORKING_VALUE: synthetic IDs, timestamps and amounts in PLN grosze.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Trip Pay(string id, long? minute, string client = "A", long amount = 100,
            bool ok = true, string company = "F") => new Trip(id, company, client, ok, minute, amount);

        [Test]
        public void MidnightAndDuplicate()
        {
            var rows = new[] { Pay("3", 1440), Pay("1", 0), Pay("2", 1439),
                Pay("3", 1440), Pay("4", 2880), Pay("5", 2879, amount: 25) };
            var before = Settle(Pallets, "F", 0, rows);
            Assert.AreEqual(200L, before.RevenueGrosze);
            Assert.AreEqual(0, before.Unlocks.Count);
            var day = Settle(Pallets, "F", 1, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, day.Fit);
            Assert.AreEqual(Outcome.Settled, day.Status);
            Assert.AreEqual(125L, day.RevenueGrosze);
            Assert.AreEqual(2, day.PaidTrips);
            Assert.AreEqual(1, day.Unlocks.Count);
            Assert.AreEqual(("A", 1440L), day.Unlocks[0]);
            var later = Settle(Pallets, "F", 2, rows);
            Assert.AreEqual(100L, later.RevenueGrosze);
            Assert.AreEqual(0, later.Unlocks.Count);
        }

        [Test]
        public void ExcludesOtherCompanyFailedUnpaidAndRepeated()
        {
            var day = Settle(Pallets, "F", 0, new[] { Pay("1", 0), Pay("1", 0),
                Pay("2", 1), Pay("3", null), Pay("4", 1, ok: false), Pay("5", 2, company: "f") });
            Assert.AreEqual(200L, day.RevenueGrosze);
            Assert.AreEqual(0, day.Unlocks.Count);
        }

        [Test]
        public void RepeatableOrdinalTiesWithoutInputMutation()
        {
            var rows = new[] { Pay("1", 8, "a"), Pay("2", 3, "a"), Pay("3", 1, "a"),
                Pay("4", 8, "Z"), Pay("5", 7, "Z"), Pay("6", 6, "Z") };
            var copy = (Trip[])rows.Clone();
            var first = Settle(Pallets, "F", 0, rows);
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(copy[i], rows[i]);
            System.Array.Reverse(copy);
            var second = Settle(Pallets, "F", 0, copy);
            Assert.AreEqual(("Z", 8L), first.Unlocks[0]);
            Assert.AreEqual(("a", 8L), first.Unlocks[1]);
            Assert.AreEqual(first.Unlocks[0], second.Unlocks[0]);
            Assert.AreEqual(first.Unlocks[1], second.Unlocks[1]);
            Assert.AreEqual(first.RevenueGrosze, second.RevenueGrosze);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Settle(null, null, -1, null);
            var incompatible = Settle(CargoFit.Feature.None, null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Blocked, incompatible.Status);
        }

        [Test]
        public void RejectsInvalidHistoryAndConflicts()
        {
            foreach (var bad in new[] { Pay(" ", 0), Pay("2", -1), Pay("2", 1, ""),
                Pay("2", 1, company: " "), Pay("2", 1, amount: -1), Pay("2", 1, amount: 0),
                Pay("1", 1440), Pay("1", 0, company: "G"), Pay("1", 0, ok: false),
                Pay("1", 0, "B"), Pay("1", 0, amount: 1) })
            {
                var report = Settle(Pallets, "F", 0, new[] { Pay("1", 0), bad });
                Assert.AreEqual(Outcome.InvalidData, report.Status);
                Assert.AreEqual(0L, report.RevenueGrosze);
            }
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, "F", 0, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, "", 0, new Trip[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, "F", -1, new Trip[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, "F", long.MaxValue, new Trip[0]).Status);
        }

        [Test]
        public void NumericLimitsAndEmptyDay()
        {
            var max = Pay("1", long.MaxValue, amount: long.MaxValue);
            long last = long.MaxValue / 1440;
            Assert.AreEqual(Outcome.Settled, Settle(Pallets, "F", 0, new Trip[0]).Status);
            Assert.AreEqual(long.MaxValue, Settle(Pallets, "F", last, new[] { max }).RevenueGrosze);
            var overflow = Settle(Pallets, "F", last, new[] { max, Pay("2", long.MaxValue) });
            Assert.AreEqual(Outcome.Overflow, overflow.Status);
            Assert.AreEqual(0L, overflow.RevenueGrosze);
            Assert.AreEqual(0, overflow.Unlocks.Count);
        }
    }
}
