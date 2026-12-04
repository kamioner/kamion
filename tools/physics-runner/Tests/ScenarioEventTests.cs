using System;
using System.IO;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    public sealed class ScenarioEventTests
    {
        [Theory]
        [InlineData("""[{"t":0.20},{"t":0.10}]""", "events[1]", "precedes events[0]")]
        [InlineData("""[{"t":0.31}]""", "events[0]", "must be in [0, 0.3)")]
        [InlineData("""[{"t":0.30}]""", "events[0]", "must be in [0, 0.3)")]
        [InlineData("""[{"t":0.295}]""", "events[0]", "reachable by the last step")]
        [InlineData("""[{"t":-0.01}]""", "events[0]", "must be in [0, 0.3)")]
        public void InvalidTimelineIdentifiesFileScenarioAndEntry(string events, string entry, string reason)
        {
            WithScenario(events, path =>
            {
                var error = Assert.Throws<FormatException>(() => Scenario.Load(path));
                Assert.Contains(path, error.Message);
                Assert.Contains("scenario 'event-probe'", error.Message);
                Assert.Contains(entry, error.Message);
                Assert.Contains(reason, error.Message);
            });
        }

        [Theory]
        [InlineData(0, 3000, true)]
        [InlineData(3000, 0, false)]
        public void EqualTimesApplyInArrayOrderBeforeTheStep(int first, int second, bool leaks)
        {
            WithScenario($$"""
                [
                    {"t":0.10,"type":"leak","circuit":2,"lpm":{{first}}},
                    {"t":0.10,"type":"leak","circuit":2,"lpm":{{second}}}
                ]
                """, path =>
            {
                var samples = ScenarioRunner.Run(Scenario.Load(path)).Samples;
                Assert.Equal(samples[0].AirRear, samples[9].AirRear);
                if (leaks)
                    Assert.True(samples[10].AirRear < samples[9].AirRear);
                else
                    Assert.Equal(samples[9].AirRear, samples[10].AirRear);
            });
        }

        [Fact]
        public void EventAtLastStepStartIsApplied()
        {
            WithScenario("""[{"t":0.29,"type":"leak","circuit":2,"lpm":3000}]""", path =>
            {
                var samples = ScenarioRunner.Run(Scenario.Load(path)).Samples;
                Assert.Equal(samples[0].AirRear, samples[^2].AirRear);
                Assert.True(samples[^1].AirRear < samples[^2].AirRear);
            });
        }

        static void WithScenario(string events, Action<string> use)
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, $$"""
                    {
                        "id": "event-probe",
                        "diagnosticOnly": true,
                        "dt": 0.01,
                        "duration": 0.30,
                        "driver": {"keys": [{"t": 0}]},
                        "events": {{events}}
                    }
                    """);
                use(path);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
