using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FoldCrateAging;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs, customers and simulation minutes.
    public class B6314Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsOpenCratesInOrdinalOrderWithoutChangingHistory()
        {
            var loans = new[] {
                new Loan("b", "Z", 1, 8, 15), new Loan("A", "Z", 0, 4),
                new Loan("c", "a", 10, 12), new Loan("d", "Z", 2, 20),
                new Loan("e", "X", 11, 12), new Loan("f", "X", 2, 5, 10)
            };
            var original = (Loan[])loans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = At(Pallets | CargoFit.Feature.Refrigeration, 10, loans);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                var rows = result.Customers;
                Assert.AreEqual(2, rows.Count);
                Assert.AreEqual("Z", rows[0].CustomerId);
                Assert.AreEqual(3, rows[0].Open.Count);
                Assert.AreEqual("A", rows[0].Open[0].CrateId);
                Assert.AreEqual("b", rows[0].Open[1].CrateId);
                Assert.AreEqual(2, rows[0].OverdueCount);
                Assert.AreEqual(6, rows[0].LongestDelayMinutes);
                Assert.AreEqual("a", rows[1].CustomerId);
                Assert.AreEqual(0, rows[1].OverdueCount);
                Assert.AreEqual(0, rows[1].LongestDelayMinutes);
                CollectionAssert.AreEqual(original, loans);
                Array.Reverse(loans);
                Array.Reverse(original);
            }
        }

        [Test]
        public void DueMinuteFutureReturnAndImmediateReissue()
        {
            var loans = new[] { new Loan("A", "Y", 9, 12, 11), new Loan("A", "X", 2, 7, 9) };
            Assert.IsEmpty(At(Pallets, 1, loans).Customers);
            Assert.AreEqual(0, At(Pallets, 7, loans).Customers[0].OverdueCount);
            var row = At(Pallets, 8, loans).Customers[0];
            Assert.AreEqual("X", row.CustomerId);
            Assert.AreEqual(1, row.LongestDelayMinutes);
            var next = At(Pallets, 9, loans).Customers;
            Assert.AreEqual(1, next.Count);
            Assert.AreEqual("Y", next[0].CustomerId);
            Assert.AreEqual(0, next[0].OverdueCount);
            Assert.IsEmpty(At(Pallets, 11, loans).Customers);
        }

        [Test]
        public void MaximumMinuteDoesNotCloseUnreturnedCrate()
        {
            var loans = new[] { new Loan("A", "X", 0, 1) };
            Assert.AreEqual(long.MaxValue - 1, At(Pallets, long.MaxValue, loans).Customers[0].LongestDelayMinutes);
            Assert.IsEmpty(At(Pallets, 0, Array.Empty<Loan>()).Customers);
        }

        [Test]
        public void CargoVerdictPrecedesHistory()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = At(feature, 0, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Customers);
            }
        }

        [Test]
        public void RejectsInvalidIdsRangesDuplicatesAndOverlaps()
        {
            Assert.Throws<ArgumentNullException>(() => At(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => At(Pallets, -1, Array.Empty<Loan>()));
            foreach (var loan in new[] { default(Loan), new Loan(" ", "X", 0, 1), new Loan("A", "", 0, 1) })
                Assert.Throws<ArgumentException>(() => At(Pallets, 0, new[] { loan }));
            foreach (var loan in new[] { new Loan("A", "X", -1, 1), new Loan("A", "X", 1, 1),
                new Loan("A", "X", 1, 2, 1), new Loan("A", "X", 2, 4, 1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => At(Pallets, 0, new[] { loan }));
            var first = new Loan("A", "X", 1, 3, 5);
            foreach (var other in new[] { first, new Loan("A", "Y", 4, 6), new Loan("A", "Y", 0, 1) })
                Assert.Throws<ArgumentException>(() => At(Pallets, 0, new[] { other, first }));
        }
    }
}
