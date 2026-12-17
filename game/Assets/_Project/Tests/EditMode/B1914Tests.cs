using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.CrateDetourValue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE scenarios
    public class B1914Tests
    {
        [TestCase(102, 1)]
        [TestCase(101, 0)]
        [TestCase(100, -1)]
        public void HalfGroszRoundsUpBeforeComputingNet(int refund, int expected)
        {
            var r = Evaluate(F.Pallets, refund, 100, 1, 500);
            Assert.AreEqual(V.Compatible, r.Status);
            Assert.AreEqual(1L, r.FuelCostGr);
            Assert.AreEqual(101L, r.MinimumRefundGr);
            Assert.AreEqual(expected, r.NetGr);
        }

        [Test]
        public void UnavailableOrMissingPalletsSuppressAllAmounts()
        {
            foreach (int refund in new[] { 102, 101, 100 })
            {
                AssertUnavailable(Evaluate(null, refund, 100, 1, 500), V.Unknown);
                AssertUnavailable(Evaluate(F.None, refund, 100, 1, 500), V.Incompatible);
            }
            AssertUnavailable(Evaluate((F)9, -1, 0, 0, 0), V.Unknown);
        }

        private static void AssertUnavailable(Result r, V expected)
        {
            Assert.AreEqual(expected, r.Status);
            Assert.IsNull(r.FuelCostGr);
            Assert.IsNull(r.MinimumRefundGr);
            Assert.IsNull(r.NetGr);
        }

        [Test]
        public void RoundsTotalFuelAndAllowsLargeRepresentableCosts()
        {
            Assert.AreEqual(0L, Evaluate(F.Pallets | F.Refrigeration, 0, 0, 1, 499).NetGr);
            Assert.AreEqual(-2L, Evaluate(F.Pallets, 0, 0, 3, 500).NetGr);
            Assert.AreEqual(-long.MaxValue, Evaluate(F.Pallets, 0, 0, long.MaxValue, 1000).NetGr);
        }

        [TestCase(-1, 0, 0, 0)]
        [TestCase(0, -1, 0, 0)]
        [TestCase(0, 0, -1, 0)]
        [TestCase(0, 0, 0, -1)]
        public void RejectsNegativeInputs(int refund, int fee, int ml, int price)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, refund, fee, ml, price));
        }

        [Test]
        public void RejectsOverflow()
        {
            Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, 0, long.MaxValue, 1, 500));
            Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, 0, 0, long.MaxValue, 1001));
            Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, 0, 0, long.MaxValue, long.MaxValue));
        }
    }
}
