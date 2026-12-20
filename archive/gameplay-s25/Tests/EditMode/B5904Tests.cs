using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeReserveClock;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B5904Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Check(Snapshot s, long free, long reserved, long issued,
            params (int, Refusal)[] refused)
        {
            Assert.AreEqual(free, s.Free);
            Assert.AreEqual(reserved, s.Reserved);
            Assert.AreEqual(issued, s.Issued);
            CollectionAssert.AreEqual(refused, s.Refusals);
        }

        [Test]
        public void ExpireBeforePickupAndImmediatelyReuseStock()
        {
            var log = new[] { new Entry("Z", 1439, 8, 1440), new Entry("Z", 1440, 8),
                new Entry("A", 1440, 8, 1450), new Entry("A", 1449, 8) };
            var before = Replay(Pallets, 8, 1439, log);
            Assert.AreEqual(CargoFit.Verdict.Compatible, before.Status);
            Check(before.Result, 0, 8, 0);
            Check(Replay(Pallets, 8, 1440, log).Result, 0, 8, 0, (1, Refusal.Inactive));
            Check(Replay(Pallets, 8, 1450, log).Result, 0, 0, 8, (1, Refusal.Inactive));
        }

        [Test]
        public void QueryAloneReleasesTiedDeadlinesAndKeepsLaterHold()
        {
            var log = new[] { new Entry("a", 0, 2, 6), new Entry("A", 1, 3, 5),
                new Entry("B", 2, 4, 5) };
            Check(Replay(Pallets, 10, 5, log).Result, 8, 2, 0);
        }

        [Test]
        public void RefusedOperationsAreAtomicAndRepeatable()
        {
            var log = new[] { new Entry("Z", 0, 5, 3), new Entry("A", 0, 2, 4),
                new Entry("Z", 1, 4), new Entry("Z", 1, 6), new Entry("Z", 1, 5),
                new Entry("Z", 1, 5) };
            var copy = (Entry[])log.Clone();
            for (int i = 0; i < 2; i++)
                Check(Replay(Pallets, 6, 1, log).Result, 1, 0, 5,
                    (1, Refusal.InsufficientStock), (2, Refusal.QuantityMismatch),
                    (3, Refusal.QuantityMismatch), (5, Refusal.Inactive));
            CollectionAssert.AreEqual(copy, log);
        }

        [Test]
        public void MaximumValuesDoNotWrap()
        {
            const long max = long.MaxValue;
            var log = new[] { new Entry("X", 0, max, max), new Entry("Y", 1, 1, max) };
            Check(Replay(Pallets, max, max, log).Result, max, 0, 0, (1, Refusal.InsufficientStock));
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (CargoFit.Feature? feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Replay(feature, -1, -1, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Result);
            }
            var incompatible = Replay(CargoFit.Feature.None, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidInputIsNotARefusal()
        {
            var empty = Array.Empty<Entry>();
            Check(Replay(Pallets, 0, 0, empty).Result, 0, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, 1, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Pallets, -1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(Pallets, 1, -1, empty));
            foreach (var log in new[]
            {
                new[] { new Entry(null, 0, 1) },
                new[] { new Entry(" ", 0, 1, 2) },
                new[] { new Entry("X", -1, 1) },
                new[] { new Entry("X", 0, 0, 2) },
                new[] { new Entry("X", 0, -1) },
                new[] { new Entry("X", 1, 1, 1) },
                new[] { new Entry("X", 0, 1, 1), new Entry("X", 1, 1, 2) },
                new[] { new Entry("X", 1, 1, 2), new Entry("X", 0, 1) }
            })
                Assert.Throws<ArgumentException>(() => Replay(Pallets, 1, 0, log));
        }
    }
}
