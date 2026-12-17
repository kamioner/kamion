using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class B1509Tests
    {
        // WORKING_VALUE: synthetic dimensions in metres.
        readonly (string, double, double)[] rigs =
            { ("long", 17, 2.5), ("short", 11, 2.5), ("wide", 11, 2.51) };
        readonly (string, double, double)[] bays = { ("L", 17.5, 3), ("S", 11.5, 3) };
        readonly string[] closed = { "L", "L" };
        const double Margin = 0.5;

        [Test]
        public void ExactFitLosesLastBayWhileShortRigRetainsOneAndWideHadNone()
        {
            var originalRigs = rigs.Clone();
            var originalBays = bays.Clone();
            var originalClosed = closed.Clone();
            Assert.IsTrue(TruckBayFit.Fits(17.5, 3, 17, 2.5, Margin));
            var rows = BayClosureImpact.Evaluate(rigs, bays, closed, Margin);
            var expected = new[] { ("long", 1, 0, true), ("short", 2, 1, false), ("wide", 0, 0, false) };
            Assert.AreEqual(expected.Length, rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                Assert.AreEqual(expected[i], (r.RigId, r.Before, r.After, r.LostLastOption));
            }
            Assert.AreEqual(originalRigs, rigs);
            Assert.AreEqual(originalBays, bays);
            Assert.AreEqual(originalClosed, closed);
        }

        [Test]
        public void ClosingAllDiffersFromNoClosuresAndEmptyInventory()
        {
            var none = Array.Empty<string>();
            Assert.IsTrue(BayClosureImpact.Evaluate(rigs, bays, new[] { "S", "L" }, Margin)[1].LostLastOption);
            Assert.AreEqual(2, BayClosureImpact.Evaluate(rigs, bays, none, Margin)[1].After);
            var empty = Array.Empty<(string, double, double)>();
            Assert.IsFalse(BayClosureImpact.Evaluate(rigs, empty, none, 0)[0].LostLastOption);
        }

        [Test]
        public void RejectsMissingCollectionsAndInvalidIds()
        {
            Assert.Throws<ArgumentNullException>(() => BayClosureImpact.Evaluate(null, bays, closed, Margin));
            Assert.Throws<ArgumentNullException>(() => BayClosureImpact.Evaluate(rigs, null, closed, Margin));
            Assert.Throws<ArgumentNullException>(() => BayClosureImpact.Evaluate(rigs, bays, null, Margin));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(rigs, bays, new[] { "l" }, Margin));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(new[] { rigs[0], rigs[0] }, bays, closed, Margin));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(rigs, new[] { bays[0], bays[0] }, closed, Margin));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(new[] { (" ", 1d, 1d) }, bays, closed, Margin));
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(0d)]
        public void OnlyMarginMayBeZero(double value)
        {
            if (value != 0)
                Assert.Throws<ArgumentOutOfRangeException>(() => BayClosureImpact.Evaluate(rigs, bays, closed, value));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(new[] { ("r", value, 1d) }, bays, closed, Margin));
            Assert.Throws<ArgumentException>(() => BayClosureImpact.Evaluate(rigs, new[] { ("L", 1d, value) }, closed, Margin));
        }
    }
}
