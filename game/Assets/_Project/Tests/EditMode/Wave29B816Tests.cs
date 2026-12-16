using Game.World.Streaming;
using NUnit.Framework;
using Decision = Game.World.Streaming.PrefetchWindow.Decision;
using Outcome = Game.World.Streaming.LoadPhaseTrace.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route, counters, times, speed and budget.
    public class Wave29B816Tests
    {
        static void Check(LoadPhaseTrace trace, string tier, int expected,
            string direction = "east", string target = "B")
        {
            Decision Before(double m) => PrefetchWindow.Evaluate(m, 20, 800, 200, 500);
            Decision After(double m) => PrefetchWindow.Evaluate(m, 20, 800, 200, 500,
                trace, direction, target, tier);
            Assert.AreEqual(Decision.StartNow, Before(30));
            Assert.AreEqual(Decision.Wait, Before(30.01));
            Assert.AreEqual(Decision.StartNow, After(expected));
            Assert.AreEqual(Decision.Wait, After(expected + .01));
            TestContext.WriteLine($"{direction}/{target}/{tier} speed=20m/s safety=500ms before=30m after={expected}m at40m={Before(40)}->{After(40)}");
        }

        [Test]
        public void ColdThenSlowHighAndFastLow_OnlyMatchingWindowAdvances()
        {
            var trace = new LoadPhaseTrace();
            Check(trace, "High", 30);
            Assert.AreEqual(Decision.Unknown, PrefetchWindow.Evaluate(40, 20, null, null, 500,
                trace, "east", "B", "High"));
            var high = trace.Begin(1, 0, "B", "High", 100, "east");
            high.Sample(2100, .9f, activating: true);
            high.Finish(2600, Outcome.Ready, 10);
            var low = trace.Begin(2, 1, "B", "Low", 3000, "east");
            low.Sample(3200, .9f, activating: true);
            low.Finish(3300, Outcome.Ready, 20);
            TestContext.WriteLine(high.ToString());
            TestContext.WriteLine(low.ToString());
            Check(trace, "High", 60);
            Check(trace, "Low", 30);
            Check(trace, "High", 30, direction: "west");
            Check(trace, "High", 30, target: "C");
            Assert.AreEqual(Decision.StartNow, PrefetchWindow.Evaluate(16, 20, null, null, 500,
                trace, "east", "B", "Low"));
        }

        [TestCase(Outcome.Cancelled)]
        [TestCase(Outcome.Failed)]
        public void InterruptedAfterReadAndIncompleteReadyCannotReplaceHistory(Outcome outcome)
        {
            var trace = new LoadPhaseTrace();
            var first = trace.Begin(1, 0, "B", "High", 0, "east");
            first.Sample(2000, .9f, activating: true);
            first.Finish(2500, Outcome.Ready, 10);
            var next = trace.Begin(2, 0, "B", "High", 3000, "east");
            next.Sample(3100, .4f, 10);
            next.Sample(4000, .4f, 20);
            next.Sample(8000, .9f, activating: true);
            Check(trace, "High", 60);
            next.Finish(9000, outcome);
            next.Finish(9100, Outcome.Ready, 0);
            TestContext.WriteLine(next.ToString());
            Check(trace, "High", 60);
            trace.Begin(3, 0, "B", "High", 9200, "east").Finish(15000, Outcome.Ready, 0);
            Check(trace, "High", 60);
        }
    }
}
