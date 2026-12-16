using System.Collections;
using System.IO;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficMetricsTests
    {
        const int Seed = 125; // WORKING_VALUE, synthetic blocked inlet
        TrafficFixture fixture;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (fixture != null) yield return fixture.Close();
            fixture = null;
        }

        [UnityTest]
        public IEnumerator BlockedInletAB()
        {
            fixture = new TrafficFixture(TrafficFixture.Layout.TilePair, Seed);
            yield return null;
            var off = Trial(false);
            yield return null;
            var on = Trial(true);
            Assert.AreEqual(0, off.Refused);
            Assert.AreEqual(0, off.Steps);
            Assert.AreEqual(2, on.Refused);
            Assert.AreEqual(2, on.Steps);
            Assert.AreEqual(-1, on.PoolPeakBytes);
            Debug.Log($"TrafficMetricsTests seed={Seed} blocked-inlet OK, corner UNVERIFIED");
        }

        static TrafficMetrics.Sample Trial(bool enabled)
        {
            var demand = new TrafficDemand(TrafficDemand.Area.City);
            System.Func<bool> blocked = () => false;
            // WORKING_VALUE: 10 game seconds per demand update at 360 attempts/hour.
            var trial = new TrafficMetrics(Seed, enabled, 1, () =>
                demand.Step(10, TrafficDemand.Phase.MorningPeak, blocked));
            trial.Step();
            trial.Step();
            if (enabled) trial.Observe(0, -1, demand.Refused);
            var sample = trial.EndFrame(Profiler.GetTotalAllocatedMemoryLong());
            Assert.AreEqual(demand.Refused, sample.Refused);
            Assert.IsFalse(trial.WithinAiBudget(true));
            using var csv = new StringWriter();
            trial.WriteCsv(csv);
            Debug.Log(csv.ToString());
            return sample;
        }

        [Test]
        public void FramesKeepPeaksResetDeltasAndRejectOverflow()
        {
            var trial = new TrafficMetrics(Seed, true, 2, () => { });
            trial.Step();
            trial.Observe(1, 100, 1);
            trial.Step();
            trial.Observe(2, 80, 2);
            var first = trial.EndFrame(200);
            Assert.AreEqual(2, first.ActivePeak);
            Assert.AreEqual(100, first.PoolPeakBytes);
            Assert.AreEqual(3, first.Refused);
            Assert.IsFalse(trial.WithinAiBudget(false));
            var second = trial.EndFrame(200);
            Assert.AreEqual(0, second.Refused);
            Assert.AreEqual(0, second.CpuTicks);
            Assert.AreEqual(-1, second.PoolPeakBytes);
            Assert.IsFalse(trial.WithinAiBudget(true));
            Assert.Throws<System.InvalidOperationException>(() => trial.Step());
        }
    }
}
