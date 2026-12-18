using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardCaseDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic club IDs and amounts in grosze.
    public class B6015Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DifferentRatesConserveEachClubAndTrip()
        {
            var issues = new[] { new Issue("X", "Z", 301), new Issue("x", "A", 500),
                new Issue("Y", "Z", 799) };
            var scans = new[] { "x", "q", "Y", "q", "Y", "b", "x" };
            var before = Settle(Pallets, issues, Array.Empty<string>());
            Assert.AreEqual(1600L, before.RetainedGrosze);
            Assert.AreEqual(0L, before.RefundedGrosze);
            var original = (string[])scans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = Settle(Pallets | CargoFit.Feature.Refrigeration, issues, scans);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
                Assert.AreEqual(2, r.Clubs.Count);
                Assert.AreEqual("Z", r.Clubs[0].ClubId);
                Assert.AreEqual(799L, r.Clubs[0].RefundedGrosze);
                Assert.AreEqual(301L, r.Clubs[0].RetainedGrosze);
                Assert.AreEqual("A", r.Clubs[1].ClubId);
                Assert.AreEqual(500L, r.Clubs[1].RefundedGrosze);
                Assert.AreEqual(0L, r.Clubs[1].RetainedGrosze);
                foreach (var club in r.Clubs)
                    Assert.AreEqual(club.IssuedGrosze, club.RefundedGrosze + club.RetainedGrosze);
                Assert.AreEqual(1600L, r.IssuedGrosze);
                Assert.AreEqual(1299L, r.RefundedGrosze);
                Assert.AreEqual(301L, r.RetainedGrosze);
                CollectionAssert.AreEqual(new[] { "q", "b" }, r.ForeignIds);
                CollectionAssert.AreEqual(new[] { "q", "Y", "x" }, r.DuplicateIds);
            }
            CollectionAssert.AreEqual(original, scans);
            CollectionAssert.AreEqual(new[] { new Issue("X", "Z", 301), new Issue("x", "A", 500),
                new Issue("Y", "Z", 799) }, issues);
        }

        [Test]
        public void MaximumRefundOnlyOnce()
        {
            var r = Settle(Pallets, new[] { new Issue("M", "A", long.MaxValue),
                new Issue("N", "A", 0) }, new[] { "M", "M" });
            Assert.AreEqual(long.MaxValue, r.RefundedGrosze);
            Assert.AreEqual(0L, r.RetainedGrosze);
            CollectionAssert.AreEqual(new[] { "M" }, r.DuplicateIds);
        }

        [Test]
        public void RejectsInvalidInputAndTripOverflow()
        {
            var empty = Array.Empty<string>();
            var one = new Issue("X", "A", 1);
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, new[] { one }, null));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { default(Issue) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { new Issue("X", " ", 1) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { one, new Issue("X", "B", 2) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { one }, new[] { "X", "" }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { new Issue("X", "A", -1) }, empty));
            Assert.Throws<OverflowException>(() => Settle(Pallets, new[] { one, new Issue("Y", "B", long.MaxValue) }, empty));
        }

        [Test]
        public void BlockedCoursesSkipInput()
        {
            Assert.AreEqual(CargoFit.Verdict.Unknown, Settle(null, null, null).Verdict);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Settle((CargoFit.Feature)9, null, null).Verdict);
            var r = Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Verdict);
            Assert.AreEqual(0, r.Clubs.Count);
            Assert.AreEqual(0L, r.IssuedGrosze);
            Assert.AreEqual(0, r.ForeignIds.Count);
            Assert.AreEqual(0, r.DuplicateIds.Count);
        }
    }
}
