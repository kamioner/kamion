using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillHandoverDelta;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public sealed class B1714Tests
    {
        private const F Cold = F.Refrigeration;
        private static readonly Reading[] A = { new Reading(101, 110, 50), new Reading(100, 101, -17) };
        private static readonly Reading[] B = { new Reading(95, 101, -20) };

        [Test]
        public void EquipmentFirst()
        {
            Assert.That(Check(null, -1, -1, -1, null, null).Status == Verdict.Unknown, Is.True);
            Assert.That(Check(F.None, -1, -1, -1, null, null).Status == Verdict.Incompatible, Is.True);
            Assert.That(Check((F)8, 100, 5, 3, A, B).Status == Verdict.Unknown, Is.True);
        }

        [Test]
        public void LatestAtBothLimits()
        {
            var result = Check(Cold, 100, 5, 3, A, B);
            Assert.That(result.Status == Verdict.Match && result.GapSeconds == 5 && result.DeltaTenthsC == 3, Is.True);
            Assert.That(result.Sender.Value.Second == 100 && result.Receiver.Value.Second == 95, Is.True);
            Assert.That(A[0].Second == 101 && A[1].Second == 100, Is.True);
            Assert.That(Check(Cold, 100, 5, 2, A, B).Status == Verdict.Mismatch, Is.True);
            Assert.That(Check(Cold, 100, 0, 0, B, B).Status == Verdict.Match, Is.True);
        }

        [Test]
        public void ExpiryAndFuture()
        {
            var missing = Check(Cold, 100, 5, 3, new[] { A[0], new Reading(99, 100, -17) }, B);
            Assert.That(missing.Status == Verdict.MissingPair && !missing.Sender.HasValue && missing.Receiver.HasValue, Is.True);
            Assert.That(Check(Cold, 100, 5, 3, A, new Reading[0]).Status == Verdict.MissingPair, Is.True);
            Assert.That(Check(Cold, 100, 5, 3, new[] { B[0], new Reading(99, 100, 7) }, B).Status == Verdict.Match, Is.True);
        }

        [Test]
        public void GapBeforeTemperature()
        {
            var result = Check(Cold, 100, 4, 0, B, new[] { A[1], B[0] });
            Assert.That(result.Status == Verdict.GapExceeded && result.GapSeconds == 5 && !result.DeltaTenthsC.HasValue, Is.True);
        }

        [Test]
        public void InvalidInput()
        {
            Assert.That(Check(Cold, -1, 0, 0, A, B).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, -1, 0, A, B).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 0, -1, A, B).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 0, 0, null, B).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 0, 0, A, new[] { new Reading(-1, 101, 0) }).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 0, 0, A, new[] { new Reading(99, 99, 0) }).Status == Verdict.InvalidInput, Is.True);
        }

        [Test]
        public void TieOrder()
        {
            var other = new Reading(95, 102, 3);
            Assert.That(Check(Cold, 100, 5, 3, new[] { other, B[0] }, A).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 5, 3, new[] { B[0], other }, A).Status == Verdict.InvalidInput, Is.True);
            Assert.That(Check(Cold, 100, 5, 3, new[] { B[0], other, A[1] }, A).Status == Verdict.Match, Is.True);
            Assert.That(Check(Cold, 100, 5, 3, new[] { A[1], other, B[0] }, A).Status == Verdict.Match, Is.True);
        }

        [Test]
        public void WideDifferences()
        {
            var low = new[] { new Reading(0, long.MaxValue, int.MinValue) };
            var high = new[] { new Reading(long.MaxValue - 1, long.MaxValue, int.MaxValue) };
            var result = Check(Cold, long.MaxValue - 1, long.MaxValue, int.MaxValue, low, high);
            Assert.That(result.Status == Verdict.Mismatch && result.DeltaTenthsC == 4294967295L, Is.True);
            Assert.That(result.GapSeconds == long.MaxValue - 1, Is.True);
        }
    }
}
