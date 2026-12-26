using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Start queue of the loading screen (also run without Unity: tools/startup-runner).</summary>
    public class StartupQueueTests
    {
        readonly List<string> m_Log = new List<string>();
        readonly List<StartupRecord> m_Records = new List<StartupRecord>();

        [SetUp] public void SetUp() { m_Log.Clear(); m_Records.Clear(); StartupPrepared.Clear(); }
        [TearDown] public void TearDown() => StartupPrepared.Clear();

        StartupStep Step(string id, Func<double, double> poll, bool required = true, double weight = 1, double limit = 10) =>
            new StartupStep(id, id.ToUpperInvariant(), weight, limit, required, () => m_Log.Add("begin " + id), poll);

        StartupQueue Queue(params StartupStep[] steps) => new StartupQueue(steps, m_Records.Add);

        [Test]
        public void Steps_RunInOrder_OnePerFrame_AndLabelComesBeforeTheWork()
        {
            var q = Queue(Step("a", _ => 1), Step("b", _ => 1));
            Assert.AreEqual("A", q.Label);
            q.Tick(0);
            CollectionAssert.AreEqual(new[] { "begin a" }, m_Log, "one step per frame");
            Assert.AreEqual("B", q.Label, "the text of b is on screen before b may block a frame");
            q.Tick(0.1);
            CollectionAssert.AreEqual(new[] { "begin a", "begin b" }, m_Log);
            Assert.AreEqual(StartupState.Running, q.State);
            Assert.Less(q.Progress, 1);
            Assert.AreEqual(StartupState.Done, q.Tick(0.2));
            Assert.AreEqual(1, q.Progress);
            Assert.AreEqual(StartupState.Done, q.Tick(0.3), "stays finished");
            Assert.AreEqual(2, m_Log.Count);
        }

        [Test]
        public void Progress_IsWeighted_AndNeverGoesBack()
        {
            double p = 0.5;
            var q = Queue(Step("a", _ => p, weight: 3), Step("b", _ => 0.5, weight: 1));
            q.Tick(0);
            Assert.AreEqual(0.375, q.Progress, 1e-9);
            p = 0.2; q.Tick(0.1);
            Assert.AreEqual(0.375, q.Progress, 1e-9, "a step that reports less does not move the bar back");
            p = double.NaN; q.Tick(0.2);
            Assert.AreEqual(0.375, q.Progress, 1e-9);
            p = 1; q.Tick(0.3);
            Assert.AreEqual(0.75, q.Progress, 1e-9);
            q.Tick(0.4);
            Assert.AreEqual(0.875, q.Progress, 1e-9);
        }

        [Test]
        public void LongFrame_IsChargedToTheStepThatCausedIt()
        {
            var q = Queue(Step("fast", _ => 1), Step("freeze", _ => 1), Step("last", _ => 1));
            q.Tick(0);
            q.Tick(0.016);   // freeze works here ...
            q.Tick(2.016);   // ... and its frame took 2 s
            q.Tick(2.032);
            Assert.AreEqual(3, m_Records.Count);
            Assert.AreEqual(16, m_Records[0].WorstFrameMs, 0.01);
            Assert.AreEqual("freeze", m_Records[1].Id);
            Assert.AreEqual(2000, m_Records[1].WorstFrameMs, 0.01);
            Assert.AreEqual(2.0, m_Records[1].Seconds, 1e-6);
            Assert.AreEqual(16, m_Records[2].WorstFrameMs, 0.01);
            Assert.AreEqual(2000, q.WorstFrameMs, 0.01);
        }

        [Test]
        public void RequiredStep_Exception_StopsTheStart()
        {
            var q = Queue(Step("a", _ => throw new InvalidDataException("bad\nfile")), Step("b", _ => 1));
            Assert.AreEqual(StartupState.Failed, q.Tick(0));
            Assert.AreEqual("a", q.FailedStep);
            Assert.IsInstanceOf<InvalidDataException>(q.Error);
            Assert.AreEqual(StartupOutcome.Failed, m_Records[0].Outcome);
            StringAssert.DoesNotContain("\n", m_Records[0].ToString());
            q.Tick(1);
            CollectionAssert.AreEqual(new[] { "begin a" }, m_Log, "nothing runs after a failure");
            Assert.Less(q.Progress, 1);
        }

        [Test]
        public void RequiredStep_BeginException_StopsTheStart()
        {
            var q = Queue(new StartupStep("a", "", 1, 10, true, () => throw new InvalidOperationException("x"), _ => 1));
            Assert.AreEqual(StartupState.Failed, q.Tick(0));
            Assert.AreEqual("a", q.FailedStep);
        }

        [Test]
        public void RequiredStep_FailsOnlyWithoutProgress()
        {
            double p = 0;
            var q = Queue(Step("slow", _ => p, limit: 3));
            double t = 0;
            for (int i = 0; i < 20; i++, t += 0.9) { p += 0.01; Assert.AreEqual(StartupState.Running, q.Tick(t), "slow disk, still moving"); }
            for (int i = 0; i < 3; i++, t += 0.9) Assert.AreEqual(StartupState.Running, q.Tick(t));
            Assert.AreEqual(StartupState.Failed, q.Tick(t));
            Assert.IsInstanceOf<TimeoutException>(q.Error);
        }

        [Test]
        public void OneFrozenFrame_NeverFailsTheStart()
        {
            double p = 0;
            var q = Queue(Step("a", _ => p, limit: 5));
            q.Tick(0);
            Assert.AreEqual(StartupState.Running, q.Tick(600), "PC slept for ten minutes");
            p = 1; q.Tick(600.1);
            Assert.AreEqual(StartupState.Done, q.Tick(600.2));
        }

        [Test]
        public void OptionalStep_LimitOrException_IsSkipped()
        {
            double p = 0;
            var q = Queue(Step("tiles", _ => p += 0.001, required: false, limit: 2),
                          Step("extra", _ => throw new IOException("x"), required: false), Step("end", _ => 1));
            double t = 0;
            while (q.Tick(t) == StartupState.Running && t < 60) t += 0.5;
            Assert.AreEqual(StartupState.Done, q.State);
            Assert.AreEqual(StartupOutcome.Skipped, m_Records[0].Outcome, "total limit although it was moving");
            Assert.AreEqual(StartupOutcome.Skipped, m_Records[1].Outcome);
            Assert.AreEqual(StartupOutcome.Ok, m_Records[2].Outcome);
            Assert.Less(t, 5);
        }

        [Test]
        public void ClockGoingBack_DoesNotBreakTimes()
        {
            var q = Queue(Step("a", s => s >= 1 ? 1 : 0));
            q.Tick(10); q.Tick(5);
            Assert.AreEqual(0, q.ElapsedS, 1e-9);
            q.Tick(11);
            Assert.AreEqual(StartupState.Done, q.Tick(11.1));
            Assert.AreEqual(1.1, q.ElapsedS, 1e-6);
        }

        [Test]
        public void RecordLine_IsReadableForScripts()
        {
            var r = new StartupRecord { Id = "scena", StartS = 0.5, Seconds = 1.25, Frames = 70, WorstFrameMs = 18.4, Outcome = StartupOutcome.Ok };
            Assert.AreEqual("[STARTUP] stage=scena start=0.50s took=1.25s frames=70 worst=18ms result=ok", r.ToString());
        }

        [Test]
        public void SteadyFrames_NeedsAnUnbrokenRun()
        {
            var s = new SteadyFrames(3, 50);
            Assert.Less(s.Add(10), 1);
            Assert.Less(s.Add(10), 1);
            Assert.AreEqual(0, s.Add(300), "a hitch starts the run again");
            s.Add(10); s.Add(50);
            Assert.AreEqual(1, s.Add(10));
        }

        [Test]
        public void Tally_CountsLongFrames()
        {
            var t = new StartupFrameTally();
            foreach (double ms in new[] { 16.0, 60, 120, 50, 100 }) t.Add(ms);
            Assert.AreEqual("[STARTUP] after-reveal seconds=0.3 frames=5 worst=120ms over50=3 over100=1", t.ToString());
        }

        [Test]
        public void Prepared_ReturnsOnlyTheRightType_UntilCleared()
        {
            StartupPrepared.Put("x", "text");
            StartupPrepared.Put("none", null);
            Assert.AreEqual(1, StartupPrepared.Count);
            Assert.IsTrue(StartupPrepared.TryGet("x", out string s));
            Assert.AreEqual("text", s);
            Assert.IsFalse(StartupPrepared.TryGet("x", out Version _));
            Assert.IsFalse(StartupPrepared.TryGet(null, out string _));
            StartupPrepared.Clear();
            Assert.IsFalse(StartupPrepared.TryGet("x", out s));
        }

        [Test]
        public void WrongSteps_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new StartupQueue(new StartupStep[0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartupStep("a", "", 0, 1, true, null, _ => 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartupStep("a", "", 1, 0, true, null, _ => 1));
            Assert.Throws<ArgumentNullException>(() => new StartupStep("a", "", 1, 1, true, null, null));
        }
    }
}
