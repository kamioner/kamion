using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleChairLift;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional hall lift limits, pallet masses and identifiers.
    public class B9609Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private const long LimitG = 800000L;
        private const int Places = 2;

        private static Pallet[] TypicalQueue()
        {
            return new[]
            {
                new Pallet("KRZ-A", 320000L),
                new Pallet("KRZ-B", 410000L),
                new Pallet("KRZ-C", 250000L),
                new Pallet("KRZ-D", 180000L),
                new Pallet("KRZ-E", 500000L)
            };
        }

        [Test]
        public void TypicalQueueSplitsIntoMaximalConsecutiveTrips()
        {
            var queue = TypicalQueue();
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var response = Schedule(Pallets | Feature.Refrigeration, LimitG, Places, queue);
                Assert.AreEqual(Verdict.Compatible, response.Status);
                var plan = response.Result;
                Assert.IsNull(plan.FirstImpossible);
                Assert.AreEqual(3, plan.Trips.Count);
                CollectionAssert.AreEqual(new[] { "KRZ-A", "KRZ-B" }, plan.Trips[0].PalletIds);
                CollectionAssert.AreEqual(new[] { "KRZ-C", "KRZ-D" }, plan.Trips[1].PalletIds);
                CollectionAssert.AreEqual(new[] { "KRZ-E" }, plan.Trips[2].PalletIds);
                Assert.AreEqual(730000L, plan.Trips[0].MassG);
                Assert.AreEqual(430000L, plan.Trips[1].MassG);
                Assert.AreEqual(500000L, plan.Trips[2].MassG);
                Assert.AreEqual(2, plan.Trips[0].Places);
                Assert.AreEqual(2, plan.Trips[1].Places);
                Assert.AreEqual(1, plan.Trips[2].Places);
                CollectionAssert.AreEqual(original, queue);
            }
        }

        [Test]
        public void ExactEmptyLiftLimitFitsAlone()
        {
            var plan = Schedule(Pallets, LimitG, 1, new[] { new Pallet("KRZ-X", LimitG) }).Result;
            Assert.IsNull(plan.FirstImpossible);
            Assert.AreEqual(1, plan.Trips.Count);
            CollectionAssert.AreEqual(new[] { "KRZ-X" }, plan.Trips[0].PalletIds);
            Assert.AreEqual(LimitG, plan.Trips[0].MassG);
        }

        [Test]
        public void OnePalletExceedsEmptyLiftLimit()
        {
            var queue = new[] { new Pallet("KRZ-X", LimitG + 1L) };
            var plan = Schedule(Pallets, LimitG, Places, queue).Result;
            Assert.AreEqual(0, plan.Trips.Count);
            Assert.IsTrue(plan.FirstImpossible.HasValue);
            Assert.AreEqual("KRZ-X", plan.FirstImpossible.Value.Id);
            Assert.AreEqual(LimitG + 1L, plan.FirstImpossible.Value.MassG);
        }

        [Test]
        public void FirstImpossibleKeepsFeasiblePrefixAndQueueOrder()
        {
            var queue = new[]
            {
                new Pallet("KRZ-A", 320000L),
                new Pallet("KRZ-B", 410000L),
                new Pallet("KRZ-Z", LimitG + 1L),
                new Pallet("KRZ-C", 100000L)
            };
            var plan = Schedule(Pallets, LimitG, Places, queue).Result;
            Assert.AreEqual(1, plan.Trips.Count);
            CollectionAssert.AreEqual(new[] { "KRZ-A", "KRZ-B" }, plan.Trips[0].PalletIds);
            Assert.AreEqual("KRZ-Z", plan.FirstImpossible.Value.Id);
        }

        [Test]
        public void PlacesSplitEvenWhenMassWouldFit()
        {
            var queue = new[]
            {
                new Pallet("p1", 100000L),
                new Pallet("p2", 100000L),
                new Pallet("p3", 100000L)
            };
            var plan = Schedule(Pallets, LimitG, 2, queue).Result;
            Assert.AreEqual(2, plan.Trips.Count);
            CollectionAssert.AreEqual(new[] { "p1", "p2" }, plan.Trips[0].PalletIds);
            CollectionAssert.AreEqual(new[] { "p3" }, plan.Trips[1].PalletIds);
        }

        [Test]
        public void EmptyQueueHasNoTrips()
        {
            var plan = Schedule(Pallets, LimitG, Places, Array.Empty<Pallet>()).Result;
            Assert.AreEqual(0, plan.Trips.Count);
            Assert.IsNull(plan.FirstImpossible);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Schedule(null, 0, 0, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var unknownFlag = Schedule((Feature)8, 0, 0, null);
            Assert.AreEqual(Verdict.Unknown, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Result);
            var blocked = Schedule(Feature.None, 0, 0, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
            var loose = Schedule(Feature.LooseBulk, 0, 0, null);
            Assert.AreEqual(Verdict.Incompatible, loose.Status);
            Assert.IsNull(loose.Result);
        }

        [Test]
        public void RejectsInvalidQueueAndLimits()
        {
            var ok = new[] { new Pallet("KRZ-A", 1L) };
            Assert.Throws<ArgumentNullException>(() => Schedule(Pallets, LimitG, Places, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, 0L, Places, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, -1L, Places, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, LimitG, 0, ok));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, LimitG, -1, ok));
            Assert.Throws<ArgumentException>(() => Schedule(Pallets, LimitG, Places, new[] { new Pallet(null, 1L) }));
            Assert.Throws<ArgumentException>(() => Schedule(Pallets, LimitG, Places, new[] { new Pallet(" ", 1L) }));
            Assert.Throws<ArgumentException>(() => Schedule(Pallets, LimitG, Places, new[] { new Pallet(" KRZ-A", 1L) }));
            Assert.Throws<ArgumentException>(() => Schedule(Pallets, LimitG, Places,
                new[] { new Pallet("KRZ-A", 1L), new Pallet("KRZ-A", 2L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, LimitG, Places, new[] { new Pallet("KRZ-A", 0L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, LimitG, Places, new[] { new Pallet("KRZ-A", -1L) }));
        }

        [Test]
        public void RejectsBadIdEvenAfterImpossiblePallet()
        {
            var queue = new[] { new Pallet("KRZ-Z", LimitG + 1L), new Pallet(" ", 1L) };
            Assert.Throws<ArgumentException>(() => Schedule(Pallets, LimitG, Places, queue));
        }

        [Test]
        public void SplitsBeforeMassSumWouldOverflow()
        {
            var queue = new[] { new Pallet("x", long.MaxValue), new Pallet("y", 1L) };
            var plan = Schedule(Pallets, long.MaxValue, int.MaxValue, queue).Result;
            Assert.IsNull(plan.FirstImpossible);
            Assert.AreEqual(2, plan.Trips.Count);
            Assert.AreEqual(long.MaxValue, plan.Trips[0].MassG);
            Assert.AreEqual(1L, plan.Trips[1].MassG);
        }
    }
}
