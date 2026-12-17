using System;
using System.Linq;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.ChillTraceGaps;

namespace Game.Tests.EditMode
{
    public sealed class B1707Tests
    {
        const Feature Cold = Feature.Refrigeration;

        [Test]
        public void DeclarationGatesCalculationBeforeValidation()
        {
            var unknown = Find(null, -1, 0, 0, null);
            var incompatible = Find(Feature.None, -1, 0, 0, null);
            Assert.That(unknown.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(incompatible.Status, Is.EqualTo(Verdict.Incompatible));
            Assert.That(unknown.Gaps, Is.Empty);
            Assert.That(incompatible.Gaps, Is.Empty);
        }

        [Test]
        public void MergesOverlapAndTouchWithoutReorderingHistory()
        {
            CheckGaps(new[] { 30, 8, 12, 17, 12, 40 }, new Gap(22, 30), new Gap(35, 40));
            CheckGaps(new[] { 10, 15, 20, 25, 30, 35 });
        }

        [Test]
        public void EmptyHistoryAndExpiryAtStart()
        {
            CheckGaps(Array.Empty<int>(), new Gap(10, 40));
            CheckGaps(new[] { 5, 39 }, new Gap(10, 39));
        }

        static void CheckGaps(int[] times, params Gap[] expected)
        {
            var samples = times.Select(t => new Sample(t, -15)).ToArray();
            var copy = samples.ToArray();
            var result = Find(Cold, 10, 40, 5, samples);
            Assert.That(result.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Gaps, Is.EqualTo(expected));
            Assert.That(samples, Is.EqualTo(copy));
        }

        [Test]
        public void ClipsExpiryBeforeOverflow()
        {
            var result = Find(Cold, long.MaxValue - 1, long.MaxValue, 5,
                new[] { new Sample(long.MaxValue - 1, 0) });
            Assert.That(result.Gaps, Is.Empty);
        }

        [Test]
        public void RejectsInvalidWindowValidityAndHistory()
        {
            var empty = Array.Empty<Sample>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Cold, -1, 1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Cold, 1, 1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Cold, 2, 1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Cold, 0, 1, 0, empty));
            Assert.Throws<ArgumentNullException>(() => Find(Cold, 0, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Find(Cold, 0, 1, 1, new[] { new Sample(-1, 0) }));
        }
    }
}
