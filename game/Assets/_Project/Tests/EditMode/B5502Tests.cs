using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests
{
    // WORKING_VALUE: sample dimensions in mm.
    public sealed class B5502Tests
    {
        [TestCase(120, 230, 10, 15, true)]
        [TestCase(110, 215, 0, 0, true)]
        [TestCase(109, 300, -1, 85, false)]
        [TestCase(300, 214, 190, -1, false)]
        [TestCase(215, 110, 105, -105, false)]
        [TestCase(100, 200, -10, -15, false)]
        public void ChecksFixedAxes(int w, int h, int x, int y, bool fits)
        {
            var result = GlassArtBorder.Check(Feature.Pallets | Feature.Refrigeration,
                (100, 200), (3, 7, 4, 11), (w, h));
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(x, result.Result.Value.HorizontalClearanceMm);
            Assert.AreEqual(y, result.Result.Value.VerticalClearanceMm);
            Assert.AreEqual(fits, result.Result.Value.Fits);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)16, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void RequiresPallets(Feature? declared, Verdict expected)
        {
            var result = GlassArtBorder.Check(declared, (1, 1), default, (1, 1));
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [TestCase(0, 1, 0, 0, 0, 0, 1, 1)]
        [TestCase(1, -1, 0, 0, 0, 0, 1, 1)]
        [TestCase(1, 1, -1, 0, 0, 0, 1, 1)]
        [TestCase(1, 1, 0, -1, 0, 0, 1, 1)]
        [TestCase(1, 1, 0, 0, -1, 0, 1, 1)]
        [TestCase(1, 1, 0, 0, 0, -1, 1, 1)]
        [TestCase(1, 1, 0, 0, 0, 0, -1, 1)]
        [TestCase(1, 1, 0, 0, 0, 0, 1, 0)]
        public void RejectsInvalidGeometry(int w, int h, int l, int r, int t, int b, int ow, int oh)
        {
            var result = GlassArtBorder.Check(Feature.Pallets, (w, h), (l, r, t, b), (ow, oh));
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void LargeEdgesKeepTheirSign()
        {
            const int m = int.MaxValue;
            var result = GlassArtBorder.Check(Feature.Pallets, (m, m), (m, m, m, m), (1, 1));
            Assert.AreEqual(1 - 3L * m, result.Result.Value.HorizontalClearanceMm);
            Assert.AreEqual(1 - 3L * m, result.Result.Value.VerticalClearanceMm);
            Assert.IsFalse(result.Result.Value.Fits);
        }

        [Test]
        public void ZeroEdgesAreRepeatable()
        {
            var first = GlassArtBorder.Check(Feature.Pallets, (1, 1), default, (1, 1));
            Assert.IsTrue(first.Result.Value.Fits);
            Assert.AreEqual(first, GlassArtBorder.Check(Feature.Pallets, (1, 1), default, (1, 1)));
        }
    }
}
