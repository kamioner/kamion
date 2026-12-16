using Game.World.Streaming;
using NUnit.Framework;
using Outcome = Game.World.Streaming.LoadPhaseTrace.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic Maczka replay, including times, distances and IDs.
    public class Wave28B802Tests
    {
        [Test]
        public void Maczka_RepeatedTarget_CancelBeforeActivationThenReady()
        {
            var control = new LoadPhaseTrace();
            var baseline = new System.Collections.Generic.Dictionary<long, LoadPhaseTrace.Operation>();
            var trace = new LoadPhaseTrace();
            var lap = new LapCursor(new[] { "Maczka", "S8", "Maczka", "S8" });
            Assert.IsTrue(lap.TryEnter("Maczka"));
            var first = trace.Begin(1, lap.VisitIndex, lap.NextTileId, "High", 0);
            void Tick(LoadPhaseTrace.Attempt attempt, long ms, float progress, bool activating = false)
            {
                baseline[attempt.Id] = control.Sample(attempt.Id.ToString(), ms, progress, null, activating);
                attempt.Sample(ms, progress, null, activating);
            }

            Tick(first, 0, .4f);
            Tick(first, 40, .4f);
            first.Finish(45, Outcome.Cancelled);
            // The vehicle can reach S8 later via a proximity load.
            Assert.IsTrue(lap.TryEnter("S8"));
            Assert.IsTrue(lap.TryEnter("Maczka"));
            var second = trace.Begin(1, lap.VisitIndex, lap.NextTileId, "High", 50);
            Tick(second, 50, .4f);
            first.Sample(60, 1, activating: true);
            first.Finish(61, Outcome.Ready, 0);
            Tick(second, 70, .4f);
            Tick(second, 80, .9f, true);
            Tick(second, 95, 1, true);
            second.Finish(95, Outcome.Ready, 12.5f);

            Assert.AreNotEqual(first.Id, second.Id);
            Assert.AreEqual(0, first.Visit);
            Assert.AreEqual(2, second.Visit);
            Assert.AreEqual(first.Target, second.Target);
            Assert.AreEqual("High", second.Tier);
            Assert.AreEqual(Outcome.Cancelled, first.State);
            Assert.AreEqual(45, first.EndMs);
            Assert.IsNull(first.Phases.ActivationStartMs);
            Assert.IsNull(first.ReadyDistanceM);
            Assert.AreEqual(Outcome.Ready, second.State);
            Assert.AreEqual(12.5f, second.ReadyDistanceM);
            Assert.AreEqual(15, second.Phases.ActivationMs);
            foreach (var attempt in new[] { first, second })
            {
                var old = baseline[attempt.Id];
                var pause = attempt.Phases.LongestPause.Value;
                Assert.AreEqual(old.LongestPause.Value.DurationMs, pause.DurationMs);
                Assert.AreEqual(LoadPhaseTrace.CounterTrend.Missing, pause.ProcessCounter);
                TestContext.WriteLine($"BEFORE op={attempt.Id} pauseMs={old.LongestPause.Value.DurationMs} activationMs={old.ActivationMs}");
                TestContext.WriteLine(attempt.ToString());
            }
        }
    }
}
