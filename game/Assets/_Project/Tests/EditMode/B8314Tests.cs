using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ArchiveLoopCost;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // Dane kursów: WORKING_VALUE.
    public class B8314Tests
    {
        [Test]
        public void TotalsAreRepeatableAndLeaveLegsInPlace()
        {
            var legs = new[] { new Leg("z", 1200, 40), new Leg("Z", 300, 10) };
            var before = (Leg[])legs.Clone();
            var first = Calculate(Feature.Pallets | Feature.Refrigeration, legs, 601, 1000);
            Assert.AreEqual(Verdict.Compatible, first.Status);
            var cost = first.Cost.Value;
            Assert.AreEqual(1500L, cost.FuelMl);
            Assert.AreEqual(902L, cost.FuelGr);
            Assert.AreEqual(50L, cost.ParkingGr);
            Assert.AreEqual(952L, cost.TotalGr);
            Assert.AreEqual(48L, cost.NetGr);
            Assert.AreEqual(first, Calculate(Feature.Pallets | Feature.Refrigeration, legs, 601, 1000));
            CollectionAssert.AreEqual(before, legs);
        }

        [TestCase(166, 0)]
        [TestCase(167, 1)]
        [TestCase(500, 2)]
        [TestCase(600, 2)]
        public void RoundOnlyOnceAndAllowLoss(int price, int expected)
        {
            var legs = new[] { new Leg("a", 1, 4), new Leg("b", 1, 0), new Leg("c", 1, 3) };
            var cost = Calculate(Feature.Pallets, legs, price, 5).Cost.Value;
            Assert.AreEqual(expected, cost.FuelGr);
            Assert.AreEqual(-2 - expected, cost.NetGr);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)9, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var blocked = Calculate(declared, null, 0, -1);
            Assert.AreEqual(expected, blocked.Status);
            Assert.IsFalse(blocked.Cost.HasValue);
        }

        [Test]
        public void RejectsInvalidManifest()
        {
            var legs = new[] { new Leg("a", 0, 0) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Feature.Pallets, null, 1, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, Array.Empty<Leg>(), 1, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { default(Leg) }, 1, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { new Leg(" ", 1, 0) }, 1, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Feature.Pallets, new[] { legs[0], new Leg("a", 1, 1) }, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, legs, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, legs, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, legs, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, new[] { new Leg("a", -1, 0) }, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Feature.Pallets, new[] { new Leg("a", 0, -1) }, 1, 0));
            Assert.AreEqual(0L, Calculate(Feature.Pallets, legs, 1, 0).Cost.Value.NetGr);
        }

        [Test]
        public void ChecksSumsAndFinalRangeWithoutRejectingWideProduct()
        {
            var full = new Leg("a", long.MaxValue, 0);
            var fee = new Leg("b", 0, long.MaxValue);
            var extra = new Leg("c", 1, 1);
            Assert.AreEqual(long.MaxValue, Calculate(Feature.Pallets, new[] { full }, 1000, 0).Cost.Value.FuelGr);
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, new[] { full, extra }, 1, 0));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, new[] { fee, extra }, 1, 0));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, new[] { full }, 1001, 0));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, new[] { full }, long.MaxValue, 0));
            Assert.Throws<OverflowException>(() => Calculate(Feature.Pallets, new[] { fee, full }, 1000, 0));
        }
    }
}
