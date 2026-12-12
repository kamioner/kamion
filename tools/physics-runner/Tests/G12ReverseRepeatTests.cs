using System;
using System.Linq;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class G12ReverseRepeatTests
    {
        readonly ITestOutputHelper output;
        public G12ReverseRepeatTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData("empty")]
        [InlineData("laden40")]
        public void ReverseAfterForwardMatchesFreshRun(string variant)
        {
            string id = "reverse_grade6pct_comb@" + variant;
            var ramp = Suites.Find(id);
            var fresh = ScenarioRunner.Run(ramp);

            // Exercise the same PI driver type uphill. Reverse-only checks do not apply here.
            var uphill = Suites.Find(id);
            uphill.driver.selector = "D";
            var forward = ScenarioRunner.Run(uphill);
            Assert.False(forward.NanDetected);
            Assert.Contains(forward.Samples, s => s.Gear > 0 && s.SpeedFwd > 0);

            var repeat = ScenarioRunner.Run(ramp);
            Assert.NotSame(fresh.Driver, repeat.Driver);
            Assert.Equal(fresh.Dt, fresh.SampleDt);
            Assert.NotEmpty(fresh.Samples);
            for (int i = 0; i < fresh.Samples.Count; i++)
            {
                Assert.True(i < repeat.Samples.Count, $"Missing step {i + 1}");
                var a = fresh.Samples[i];
                var b = repeat.Samples[i];
                double expected = a.SpeedFwd * 3.6, actual = b.SpeedFwd * 3.6;
                // tests/golden/tolerances.json: speed_kmh absolute + relative.
                // Pedal commands expose PI state from the first update (same-process replay).
                if (a.T != b.T || a.ThrottleIn != b.ThrottleIn || a.BrakeIn != b.BrakeIn ||
                    a.Gear != b.Gear || !double.IsFinite(expected) || !double.IsFinite(actual) ||
                    Math.Sign(expected) != Math.Sign(actual) ||
                    Math.Abs(actual - expected) > 0.5 + 0.01 * Math.Abs(expected) ||
                    (a.T >= 8 && (actual >= 0 || b.Gear >= 0)))
                    Assert.Fail($"Step {i + 1}, t={a.T:R}/{b.T:R}, fresh/repeat: " +
                        $"throttle={a.ThrottleIn:R}/{b.ThrottleIn:R}, brake={a.BrakeIn:R}/{b.BrakeIn:R}, " +
                        $"gear={a.Gear}/{b.Gear}, km/h={expected:R}/{actual:R}");
                if (i == 0 || i == fresh.Samples.Count - 1 || (a.T >= 8 && fresh.Samples[i - 1].T < 8))
                    output.WriteLine($"Step {i + 1}, t={a.T}, throttle={a.ThrottleIn}, brake={a.BrakeIn}, gear={a.Gear}, km/h={expected:R}/{actual:R}");
            }
            Assert.True(repeat.Samples.Count == fresh.Samples.Count, $"Extra step {fresh.Samples.Count + 1}");
            foreach (var run in new[] { fresh, repeat })
                Assert.True(run.Passed, string.Join(Environment.NewLine, run.Checks.Where(c => !c.Passed)));
        }
    }
}
