using Game.World.Streaming;
using NUnit.Framework;
using Outcome = Game.World.Streaming.TileRetryGate.Outcome;

namespace Game.Tests
{
    public sealed class S24TileRetryGateTests
    {
        const string A = "dk8-s8-jeroniki", B = "tykocin";
        // WORKING_VALUE: all times in these local fixtures are synthetic seconds.
        double m_Time;
        TileRetryGate m_Gate;

        [SetUp]
        public void SetUp()
        {
            m_Time = 0;
            m_Gate = new TileRetryGate(() => m_Time, 2, 5);
        }

        [Test]
        public void DeadlineFromFailure_AdmitsOnlyOneRequestAtSameInstant()
        {
            Assert.IsTrue(m_Gate.TryBegin(A, true));
            Assert.IsFalse(m_Gate.TryBegin(A, true));
            m_Time = 3;
            m_Gate.Complete(A, Outcome.TransientReadError);
            Assert.IsTrue(m_Gate.TryBegin(B, true));
            m_Gate.Complete(B, Outcome.Success);
            m_Time = 4.99;
            bool early = m_Gate.TryBegin(A, true);
            m_Time = 5;
            bool first = m_Gate.TryBegin(A, true);
            bool second = m_Gate.TryBegin(A, true);
            TestContext.WriteLine($"WORKING_VALUE A@3 error, B@3 granted, A@4.99={early}, A@5={first},{second}");
            Assert.IsFalse(early);
            Assert.IsTrue(first);
            Assert.IsFalse(second);
            m_Gate.Complete(A, Outcome.Success);
        }

        [Test]
        public void RepeatedFailures_UseLastDelayUntilSuccessResetsSchedule()
        {
            Assert.IsTrue(m_Gate.TryBegin(A, true));
            FailAndRetryAfter(2);
            FailAndRetryAfter(5);
            FailAndRetryAfter(5);
            m_Gate.Complete(A, Outcome.Success);
            Assert.IsTrue(m_Gate.TryBegin(A, true));
            FailAndRetryAfter(2);
            m_Gate.Complete(A, Outcome.Success);
        }

        void FailAndRetryAfter(double delay)
        {
            m_Gate.Complete(A, Outcome.TransientReadError);
            m_Time += delay - 1;
            Assert.IsFalse(m_Gate.TryBegin(A, true));
            m_Time++;
            Assert.IsTrue(m_Gate.TryBegin(A, true));
        }

        [TestCase(Outcome.PermanentError)]
        [TestCase(Outcome.MissingRegion)]
        public void PermanentFailure_NeverRetriesWithinCatalogue(Outcome outcome)
        {
            Assert.IsTrue(m_Gate.TryBegin(A, true));
            m_Gate.Complete(A, outcome);
            m_Time = 1000;
            Assert.IsFalse(m_Gate.TryBegin(A, true));
            Assert.IsTrue(m_Gate.TryBegin(B, true));
            m_Gate.Complete(B, Outcome.Success);
        }

        [Test]
        public void CatalogueMiss_DoesNotStartReadOrScheduleRetry()
        {
            Assert.IsFalse(m_Gate.TryBegin(A, false));
            m_Time = 1000;
            Assert.IsFalse(m_Gate.TryBegin(A, false));
            Assert.IsTrue(m_Gate.TryBegin(A, true));
            m_Gate.Complete(A, Outcome.Success);
        }
    }
}
