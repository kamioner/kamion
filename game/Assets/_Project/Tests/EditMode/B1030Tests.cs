using Game.Controls;
using NUnit.Framework;

namespace Game.Tests
{
    public class B1030Tests
    {
        // WORKING_VALUE
        [TestCase(9, 1, 6, 3, -5)]
        [TestCase(9, 1, 1, 9, 0)]
        [TestCase(6, 3, 9, 1, 5)]
        public void ComparesIndependentRanges(float high, float low, float first, float last, float delta)
        {
            AxisCalibrator axis = default;
            axis.Observe(high);
            axis.Observe(low);
            var before = axis;
            axis.Reset();
            axis.Observe(first);
            axis.Observe(last);

            Assert.IsTrue(PedalRangeChange.TryCompare(before, axis, out var change));
            axis.Reset();
            Assert.AreEqual(low, change.BeforeMin);
            Assert.AreEqual(high, change.BeforeMax);
            Assert.AreEqual(System.Math.Min(first, last), change.AfterMin);
            Assert.AreEqual(System.Math.Max(first, last), change.AfterMax);
            Assert.AreEqual(delta, change.SpanDelta);
        }

        [Test]
        public void EmptySeriesOnEitherSidePreventsComparison()
        {
            AxisCalibrator axis = default;
            axis.Observe(4);
            var sample = axis;
            axis.Reset();
            Assert.IsFalse(PedalRangeChange.TryCompare(axis, sample, out _));
            Assert.IsFalse(PedalRangeChange.TryCompare(sample, axis, out _));
        }

        [Test]
        public void SingleSampleHasZeroSpan()
        {
            AxisCalibrator axis = default;
            axis.Observe(4);
            var before = axis;
            axis.Reset();
            axis.Observe(7);
            Assert.IsTrue(PedalRangeChange.TryCompare(before, axis, out var pair));
            Assert.AreEqual(0f, pair.SpanDelta);

            axis.Reset();
            axis.Observe(9);
            axis.Observe(1);
            before = axis;
            axis.Reset();
            axis.Observe(0);
            Assert.IsTrue(PedalRangeChange.TryCompare(before, axis, out var change));
            Assert.AreEqual(-8f, change.SpanDelta);
        }
    }
}
