using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using L = Game.Gameplay.CratePickupCap.Limit;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1906Tests
    {
        [TestCase(null, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase((F)8, V.Unknown)]
        public void ChecksDeclarationBeforeArithmetic(F? declared, V expected)
        {
            var result = CratePickupCap.Calculate(declared, long.MaxValue, 50, 10, 23, 1400, 2);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.FullPallets);
            Assert.IsNull(result.RemainingCrates);
            Assert.AreEqual(L.None, result.Binding);
        }

        [TestCase(23, 1400, 2, 2, 3, L.Stock | L.Mass | L.Slots)]
        [TestCase(9, 1400, 2, 0, 9, L.Stock)]
        [TestCase(23, 199, 2, 0, 23, L.Mass)]
        [TestCase(33, 2100, 1, 1, 23, L.Slots)]
        [TestCase(33, 1399, 1, 1, 23, L.Mass | L.Slots)]
        [TestCase(0, 0, 0, 0, 0, L.Stock | L.Mass | L.Slots)]
        public void CountsWholePallets(long stock, long grams, long slots, long count, long left, L limits)
        {
            var result = CratePickupCap.Calculate(F.Pallets, 200, 50, 10, stock, grams, slots);
            Assert.AreEqual(V.Compatible, result.Status);
            Assert.AreEqual(count, result.FullPallets);
            Assert.AreEqual(left, result.RemainingCrates);
            Assert.AreEqual(limits, result.Binding);
        }

        [TestCase(-1, 1, 1, 1, 1, 1)]
        [TestCase(0, 0, 1, 1, 1, 1)]
        [TestCase(0, 1, 0, 1, 1, 1)]
        [TestCase(0, 1, 1, -1, 1, 1)]
        [TestCase(0, 1, 1, 1, -1, 1)]
        [TestCase(0, 1, 1, 1, 1, -1)]
        public void RejectsInvalidInputs(int tare, int unit, int size, int stock, int mass, int slots)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CratePickupCap.Calculate(F.Pallets, tare, unit, size, stock, mass, slots));
        }

        [TestCase(long.MaxValue, 1, 1)]
        [TestCase(0, long.MaxValue, 2)]
        public void RejectsOverflow(long tare, long unit, long size)
        {
            Assert.Throws<OverflowException>(() =>
                CratePickupCap.Calculate(F.Pallets, tare, unit, size, 1, 1, 1));
        }
    }
}
