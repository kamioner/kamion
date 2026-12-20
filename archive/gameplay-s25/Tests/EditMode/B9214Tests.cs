using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CragCrateRent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional rental terms, continuous simulation minutes and PLN grosze.
    public class B9214Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ChargesEachCrateInIssueOrderAndCapsSeparately()
        {
            var rentals = new[] { new Rental("Z", 0, 40), new Rental("A", 5), new Rental("a", 91, 110) };
            var result = Quote(Pallets, rentals, 102, 10, 30, 200, 450);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var lines = result.Plan.Charges;
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual("Z", lines[0].Id);
            Assert.AreEqual(1, lines[0].Periods);
            Assert.AreEqual(200, lines[0].Grosze);
            Assert.AreEqual(87, lines[1].BillableMinutes);
            Assert.AreEqual(3, lines[1].Periods);
            Assert.AreEqual(450, lines[1].Grosze);
            Assert.AreEqual(1, lines[2].BillableMinutes);
            Assert.AreEqual(850, result.Plan.TotalGrosze);
        }

        [Test]
        public void OneMinuteBeyondFreeTimeAcrossMidnight()
        {
            var rentals = new[] { new Rental("K", 1435) };
            var before = Quote(Pallets, rentals, 1445, 10, 60, 125, 500).Plan;
            var after = Quote(Pallets, rentals, 1446, 10, 60, 125, 500).Plan;
            Assert.AreEqual(0, before.TotalGrosze);
            Assert.AreEqual(0, before.Charges[0].Periods);
            Assert.AreEqual(1, after.Charges[0].BillableMinutes);
            Assert.AreEqual(1, after.Charges[0].Periods);
            Assert.AreEqual(125, after.TotalGrosze);
        }

        [Test]
        public void ChecksPalletsBeforeInspectingData()
        {
            var unknown = Quote(null, null, 0, 0, 0, 0, 0);
            var incompatible = Quote(CargoFit.Feature.None, null, 0, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsBadIdentitiesAndDates()
        {
            void Check(params Rental[] rows) => Quote(Pallets, rows, 5, 0, 1, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentException>(() => Check(default(Rental)));
            Assert.Throws<ArgumentException>(() => Check(new Rental(" ", 0)));
            Assert.Throws<ArgumentException>(() => Check(new Rental("A", 0), new Rental("A", 1)));
            Assert.Throws<ArgumentException>(() => Check(new Rental("A", -1)));
            Assert.Throws<ArgumentException>(() => Check(new Rental("A", 6)));
            Assert.Throws<ArgumentException>(() => Check(new Rental("A", 4, 3)));
        }

        [Test]
        public void RejectsInvalidTermsEvenWithNoRentals()
        {
            var empty = Array.Empty<Rental>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, empty, -1, 0, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, empty, 0, -1, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, empty, 0, 0, 0, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, empty, 0, 0, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, empty, 0, 0, 1, 1, -1));
            Assert.AreEqual(0, Quote(Pallets, empty, 0, 0, 1, 1, 1).Plan.TotalGrosze);
        }

        [Test]
        public void CapsBeforeMultiplicationAndChecksTotal()
        {
            const long max = long.MaxValue;
            var rows = new[] { new Rental("A", 0), new Rental("B", 1) };
            var plan = Quote(Pallets, rows, max, 0, 1, max, 50).Plan;
            Assert.AreEqual(max, plan.Charges[0].Periods);
            Assert.AreEqual(100, plan.TotalGrosze);
            Assert.Throws<OverflowException>(() => Quote(Pallets, rows, max, 0, 1, max, max));
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var rows = new[] { new Rental("Z", 1), new Rental("A", 2, 4) };
            var copy = (Rental[])rows.Clone();
            var first = Quote(Pallets, rows, 32, 0, 30, 10, 100).Plan;
            var second = Quote(Pallets, rows, 32, 0, 30, 10, 100).Plan;
            Assert.AreEqual(30, first.TotalGrosze);
            Assert.AreEqual(first.TotalGrosze, second.TotalGrosze);
            CollectionAssert.AreEqual(first.Charges, second.Charges);
            CollectionAssert.AreEqual(copy, rows);
        }
    }
}
