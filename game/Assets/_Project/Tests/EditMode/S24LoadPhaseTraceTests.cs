using Game.World.Streaming;
using NUnit.Framework;
using Trend = Game.World.Streaming.LoadPhaseTrace.CounterTrend;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, times, progress and process counters are synthetic.
    public class S24LoadPhaseTraceTests
    {
        [Test]
        public void ParallelReads_SeparateActivationFromConfirmedLoadPauses()
        {
            var trace = new LoadPhaseTrace();
            var a = trace.Sample("maczka-1", 0, .2f, 100);
            var b = trace.Sample("other-1", 0, .9f, 100);
            trace.Sample("maczka-1", 5, .2f, 100);
            trace.Sample("maczka-1", 6, .5f, 100);
            trace.Sample("other-1", 10, .9f, 100);
            trace.Sample("other-1", 11, .9f, 110, true);
            trace.Sample("maczka-1", 26, .5f, 150);
            trace.Sample("maczka-1", 27, .9f, 150);
            trace.Sample("maczka-1", 30, .9f, 150, true);
            trace.Sample("other-1", 80, 1, 200, true);
            trace.Sample("maczka-1", 90, 1, 200, true);

            var first = a.LongestPause.Value;
            var second = b.LongestPause.Value;
            Assert.AreEqual(6, first.StartMs);
            Assert.AreEqual(26, first.EndMs);
            Assert.AreEqual(Trend.Growing, first.ProcessCounter);
            Assert.AreEqual(0, second.StartMs);
            Assert.AreEqual(10, second.EndMs);
            Assert.AreEqual(Trend.Flat, second.ProcessCounter);
            Assert.AreEqual(60, a.ActivationMs);
            Assert.AreEqual(69, b.ActivationMs);
        }

        [Test]
        public void MissingMiddleSample_DoesNotProveFlatCounter()
        {
            var trace = new LoadPhaseTrace();
            var a = trace.Sample("a", 0, 0, 100);
            trace.Sample("a", 4, 0, null);
            trace.Sample("a", 8, 0, 100);
            Assert.AreEqual(Trend.Missing, a.LongestPause.Value.ProcessCounter);
            Assert.AreEqual(8, a.LongestPause.Value.DurationMs);
        }

        [Test]
        public void ResetObservedByOtherId_MasksApparentGrowthUntilProgressChanges()
        {
            var trace = new LoadPhaseTrace();
            var a = trace.Sample("a", 0, 0, 100);
            trace.Sample("b", 1, .3f, 2);
            trace.Sample("a", 5, 0, 110);
            Assert.AreEqual(Trend.Reset, a.LongestPause.Value.ProcessCounter);
            trace.Sample("a", 6, .4f, 110);
            trace.Sample("a", 12, .4f, 110);
            Assert.AreEqual(Trend.Flat, a.LongestPause.Value.ProcessCounter);
            Assert.AreEqual(6, a.LongestPause.Value.DurationMs);
        }

        [Test]
        public void ActivationBoundaryAlone_DoesNotConfirmPause()
        {
            var trace = new LoadPhaseTrace();
            var a = trace.Sample("a", 0, .9f, null);
            trace.Sample("a", 100, .9f, null, true);
            Assert.IsNull(a.LongestPause);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => trace.Sample("b", 99, 0, null));
        }
    }
}
