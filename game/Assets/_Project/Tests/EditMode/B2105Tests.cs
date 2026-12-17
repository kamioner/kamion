using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using D = Game.Gameplay.DockTransferSplit.Departure;
using static Game.Gameplay.DockTransferSplit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs, minutes, counts and limits.
    public sealed class B2105Tests
    {
        [Test]
        public void OrdersAndConserves()
        {
            var trips = new[] {
                new D("A", "X", 11, 4), new D("a", "X", 10, 3), new D("Z", "X", 10, 2),
                new D("early", "X", 9, 9), new D("other", "x", 10, 9),
                new D("end", "X", 12, 9), new D("full", "X", 10, 0)
            };
            var original = (D[])trips.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = Split(11, "X", 10, F.Pallets, trips, 12);
                Assert.AreEqual(V.Compatible, r.Status);
                Assert.AreEqual(3, r.Allocations.Count);
                Assert.AreEqual("Z", r.Allocations[0].Trip.TripId);
                Assert.AreEqual("a", r.Allocations[1].Trip.TripId);
                Assert.AreEqual("A", r.Allocations[2].Trip.TripId);
                Assert.AreEqual(2L, r.Allocations[0].Pallets);
                Assert.AreEqual(3L, r.Allocations[1].Pallets);
                Assert.AreEqual(4L, r.Allocations[2].Pallets);
                Assert.AreEqual(2L, r.Remaining);
                long total = r.Remaining;
                foreach (var item in r.Allocations) total = checked(total + item.Pallets);
                Assert.AreEqual(11L, total);
                for (int j = 0; j < trips.Length; j++) Assert.AreEqual(original[j], trips[j]);
                Array.Reverse(trips);
                Array.Reverse(original);
            }
        }

        [Test]
        public void KeepsVerdictsAndRemainders()
        {
            var trips = new[] { new D("T", "X", 10, 3) };
            void CheckEmpty(F? feature, V expected, long end)
            {
                var result = Split(2, "X", 10, feature, trips, end);
                Assert.AreEqual(expected, result.Status);
                Assert.AreEqual(0, result.Allocations.Count);
                Assert.AreEqual(2L, result.Remaining);
            }
            CheckEmpty(null, V.Unknown, 11);
            CheckEmpty(F.None, V.Incompatible, 11);
            CheckEmpty(F.Pallets, V.Compatible, 10);
            trips[0] = new D("T", "X", 10, 0);
            CheckEmpty(F.Pallets, V.Compatible, 11);
        }

        [Test]
        public void BoundsByBatchWithoutOverflow()
        {
            var trips = new[] { new D("B", "X", long.MaxValue, long.MaxValue),
                                new D("A", "X", 0, 1) };
            var r = Split(long.MaxValue, "X", 0, F.Pallets, trips);
            Assert.AreEqual(0L, r.Remaining);
            Assert.AreEqual(long.MaxValue - 1, r.Allocations[1].Pallets);
            Assert.AreEqual(0, Split(0, "X", 0, F.Pallets, trips).Allocations.Count);
        }

        [Test]
        public void RejectsBadInput()
        {
            var t = new D("A", "X", 0, 1);
            Assert.Throws<ArgumentNullException>(() => Split(1, "X", 0, F.Pallets, null));
            Assert.Throws<ArgumentException>(() => Split(1, "X", 0, F.Pallets, new[] { t, t }));
            Assert.Throws<ArgumentException>(() => Split(1, "X", 0, F.Pallets, new[] { default(D) }));
            Assert.Throws<ArgumentException>(() => Split(1, "X", 0, F.Pallets, new[] { new D("A", "X", 0, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Split(-1, "X", 0, F.Pallets, new[] { t }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Split(1, "X", 2, F.Pallets, new[] { t }, 1));
        }
    }
}
