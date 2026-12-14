using Game.World.Streaming;
using NUnit.Framework;
using static Game.World.Streaming.PrefetchWindow;

namespace Game.Tests
{
    public class S24PrefetchWindowTests
    {
        // P1 measurements keyed by run ID. All synthetic travel and margin inputs are WORKING_VALUE.
        [TestCase("s8-clear-run", 120773, 554, 121327, Decision.StartNow)]
        [TestCase("tykocin-overcast-run", 1336, 469, 1805, Decision.Wait)]
        public void ReplayP1(string runId, int loadMs, int activationMs, int thresholdMs, Decision expected)
        {
            const double speedMps = 10;
            Assert.AreEqual(expected, Evaluate(100, speedMps, loadMs, activationMs, 0));

            Decision At(int etaMs, int safetyMs) =>
                Evaluate(etaMs / 100.0, speedMps, loadMs, activationMs, safetyMs);

            Assert.AreEqual(Decision.StartNow, At(thresholdMs - 1, 0));
            Assert.AreEqual(Decision.StartNow, At(thresholdMs, 0));
            Assert.AreEqual(Decision.Wait, At(thresholdMs + 1, 0));
            Assert.AreEqual(Decision.StartNow, At(thresholdMs + 1, 1));
            TestContext.WriteLine($"{runId} ETA=10000 ms {expected}, ETA={thresholdMs} ms StartNow, +1 ms Wait, +1 ms safety StartNow");
        }

        [Test]
        public void StopAtSeamAndIncompleteSamples()
        {
            Assert.AreEqual(Decision.Stopped, Evaluate(0, 0, 1336, 469, 0));
            Assert.AreEqual(Decision.Unknown, Evaluate(100, 10, null, null, 0));
            Assert.AreEqual(Decision.Unknown, Evaluate(100, 10, null, 469, 0));
            Assert.AreEqual(Decision.Unknown, Evaluate(100, 10, 1336, null, 0));
        }
    }
}
