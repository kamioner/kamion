using NUnit.Framework;
using P = Game.Gameplay.PalletBalancePoint;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1607Tests
    {
        // WORKING_VALUE: x, y, width, length in mm, mass in kg.
        static P.Item[] Load() => new P.Item[] { new(0, 0, 200, 100, 1), new(200, 100, 400, 300, 3) };

        [Test]
        public void DeclarationGatesCalculation()
        {
            AssertNoPoint(null, Load(), P.Status.Unknown);
            AssertNoPoint((F)9, Load(), P.Status.Unknown);
            AssertNoPoint(F.None, Load(), P.Status.Incompatible);
        }

        static void AssertNoPoint(F? declared, P.Item[] items, P.Status expected, int width = 1000)
        {
            var result = P.Calculate(declared, width, 800, items);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Center, Is.Null);
        }

        [Test]
        public void MirrorReversesOffsetAndKeepsDepth()
        {
            var items = Load();
            var original = P.Calculate(F.Pallets, 1000, 800, items);
            Assert.That(items, Is.EqualTo(Load()));
            Assert.That(original.Status, Is.EqualTo(P.Status.Calculated));
            var center = original.Center.Value;
            Assert.That(center.Xmm, Is.EqualTo(325m));
            Assert.That(center.Ymm, Is.EqualTo(200m));
            Assert.That(center.OffsetMm, Is.EqualTo(-175m));

            var mirror = P.Calculate(F.Pallets, 1000, 800,
                new P.Item[] { new(800, 0, 200, 100, 1), new(400, 100, 400, 300, 3) }).Center.Value;
            Assert.That(mirror.Xmm, Is.EqualTo(675m));
            Assert.That(mirror.Ymm, Is.EqualTo(center.Ymm));
            Assert.That(mirror.OffsetMm, Is.EqualTo(-center.OffsetMm));
        }

        [Test]
        public void EmptyAndInvalidHaveNoCenter()
        {
            AssertNoPoint(F.Pallets, System.Array.Empty<P.Item>(), P.Status.Empty);
            AssertNoPoint(F.Pallets, null, P.Status.Invalid);
            AssertNoPoint(F.Pallets, Load(), P.Status.Invalid, 0);
            var first = Load()[0];
            AssertNoPoint(F.Pallets, new[] { first, first }, P.Status.Invalid);
        }

        [TestCase(-1, 0, 1, 1, 1)]
        [TestCase(0, 0, 1, 0, 1)]
        [TestCase(0, 0, 1, 1, 0)]
        [TestCase(int.MaxValue, 0, 1, 1, 1)]
        public void RejectsInvalidItem(int x, int y, int width, int length, int kg)
        {
            AssertNoPoint(F.Pallets, new[] { new P.Item(x, y, width, length, kg) }, P.Status.Invalid);
        }

        [Test]
        public void TouchingEdgesAndLargeMomentsPreserveHalfMillimeters()
        {
            const int m = int.MaxValue;
            var center = P.Calculate(F.Pallets | F.Refrigeration, m, m,
                new P.Item[] { new(m - 2, m - 1, 1, 1, m), new(m - 1, m - 1, 1, 1, m) }).Center.Value;
            Assert.That(center.Xmm, Is.EqualTo(m - 1m));
            Assert.That(center.Ymm, Is.EqualTo(m - 0.5m));
            Assert.That(center.OffsetMm, Is.EqualTo(m / 2m - 1m));
        }
    }
}
