using System;
using System.Collections.Generic;
using Game.Gameplay.Traffic;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave27B711Tests
    {
        // WORKING_VALUE: all fixture IDs, distances, speeds, durations and step counts.
        // S is local to each approach. West and East both start at their entry line.
        const int Tail = 1, West = 10, East = 20;
        TrafficTick traffic;
        Wave27WaitCycle detector;
        readonly Wave27WaitCycle.Decision[] decisions = new Wave27WaitCycle.Decision[3];
        readonly List<int[]> reports = new List<int[]>();
        double elapsed;
        int? eastBlocker;
        bool eastWants, westMoves;

        [SetUp]
        public void Setup() => StartTrial(false);

        void StartTrial(bool reverse)
        {
            reports.Clear();
            eastBlocker = West;
            eastWants = true;
            westMoves = false;
            traffic = new TrafficTick(3, 0.25);
            traffic.Register(new TrafficTick.Agent(reverse ? East : West, 5, 0));
            traffic.Register(new TrafficTick.Agent(reverse ? West : East, 5, 0));
            traffic.Register(new TrafficTick.Agent(Tail, 0, 0));
            detector = new Wave27WaitCycle(traffic, 1);
        }

        double Request(ReadOnlySpan<TrafficTick.Agent> agents, int i) =>
            agents[i].Id == East && !eastWants ? 0 : 2;

        double Resolve(ReadOnlySpan<TrafficTick.Agent> agents, ReadOnlySpan<double> requests, int i)
        {
            // Both approaches yield to the opposite request for the single lane.
            // Keep the stale blocker even on release to exercise progress detection.
            int id = agents[i].Id;
            int? blocker = id == Tail ? West : id == West ? East : eastBlocker;
            decisions[i] = new Wave27WaitCycle.Decision(requests[i], blocker);
            return id == West && westMoves ? requests[i] : 0;
        }

        void Advance(int steps, bool paused = false)
        {
            for (int i = 0; i < steps; i++)
            {
                traffic.Step(paused, Request, Resolve);
                detector.Observe(decisions, (ids, seconds) =>
                {
                    reports.Add(ids.ToArray());
                    elapsed = seconds;
                });
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpposingRequestsReportOnceWithoutTail(bool reverse)
        {
            StartTrial(reverse);
            Advance(3);
            Advance(8, true);
            Assert.IsEmpty(reports);
            Advance(1);
            Assert.AreEqual(1, reports.Count);
            CollectionAssert.AreEqual(new[] { West, East }, reports[0]);
            Assert.AreEqual(1.0, elapsed);
            Advance(8);
            Assert.AreEqual(1, reports.Count);
        }

        [Test]
        public void ExternalHoldAfterShortYieldEndsChain()
        {
            Advance(3);
            eastBlocker = null;
            Advance(8);
            Assert.IsEmpty(reports);
        }

        [Test]
        public void NoIntentBreaksCycleDespiteStaleBlocker()
        {
            eastWants = false;
            Advance(8);
            Assert.IsEmpty(reports);
        }

        [Test]
        public void ForwardProgressRestartsTimerAndRearmsReport()
        {
            Advance(4);
            Assert.AreEqual(1, reports.Count);
            westMoves = true;
            Advance(1);
            Assert.AreEqual(5.5, traffic.Agents[1].S);
            westMoves = false;
            Advance(3);
            Assert.AreEqual(1, reports.Count);
            Advance(1);
            Assert.AreEqual(2, reports.Count);
            Assert.AreEqual(1.0, elapsed);
        }

        [Test]
        public void ChangedBlockerStartsNewThreeVehicleCycle()
        {
            Advance(3);
            eastBlocker = Tail;
            Advance(3);
            Assert.IsEmpty(reports);
            Advance(1);
            Assert.AreEqual(1, reports.Count);
            CollectionAssert.AreEqual(new[] { Tail, West, East }, reports[0]);
        }
    }
}
