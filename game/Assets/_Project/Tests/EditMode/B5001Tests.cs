using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RinkDeck;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public class B5001Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(4000, 4000, true, 4, 2, false, 0)]
        [TestCase(4001, 4000, false, 4, 3, false, 7996000)]
        [TestCase(4000, 4001, true, 5, 2, false, 3996000)]
        [TestCase(3000, 4000, true, 2, 3, true, 0)]
        [TestCase(3000, 4000, false, 4, 2, false, 4000000)]
        [TestCase(3001, 4000, true, 4, 2, false, 3996000)]
        [TestCase(1, 1, true, 1, 1, false, 1999999)]
        public void Layout(int width, int length, bool allow, int rows, int columns, bool turned, int waste)
        {
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, width, length, 2000, 1000, allow);
            Assert.AreEqual(Status.Ready, result.Status);
            var plan = result.Layout.Value;
            Assert.AreEqual(rows, plan.Rows);
            Assert.AreEqual(columns, plan.Columns);
            Assert.AreEqual(turned, plan.Rotated);
            Assert.AreEqual(rows * columns, plan.Panels);
            Assert.AreEqual(waste, plan.WasteMm2);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase((CargoFit.Feature)9, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, Status.Incompatible)]
        public void CargoFirst(CargoFit.Feature? declared, Status expected)
        {
            var result = Calculate(declared, 0, 1, 1, 1, true);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Layout);
        }

        [TestCase(0, 1, 1, 1)]
        [TestCase(1, -1, 1, 1)]
        [TestCase(1, 1, int.MinValue, 1)]
        [TestCase(1, 1, 1, 0)]
        public void Invalid(int w, int l, int pw, int pl)
        {
            var result = Calculate(Pallets, w, l, pw, pl, false);
            Assert.AreEqual(Status.InvalidDimensions, result.Status);
            Assert.IsNull(result.Layout);
        }

        [Test]
        public void LargeCountsAndRepeatability()
        {
            const int m = int.MaxValue;
            var first = Calculate(Pallets, m, m, 1, 1, true);
            Assert.AreEqual((long)m * m, first.Layout.Value.Panels);
            Assert.AreEqual(0, first.Layout.Value.WasteMm2);
            Assert.AreEqual(first, Calculate(Pallets, m, m, 1, 1, true));
        }

        [Test]
        public void OnlyFinalWasteMustFit()
        {
            var result = Calculate(Pallets, 2000000000, 2000000000, 1600000000, 1600000000, true);
            Assert.AreEqual(6240000000000000000L, result.Layout.Value.WasteMm2);
            var overflow = Calculate(Pallets, int.MaxValue, int.MaxValue, 2000000000, 2000000000, true);
            Assert.AreEqual(Status.Overflow, overflow.Status);
            Assert.IsNull(overflow.Layout);
        }
    }
}
