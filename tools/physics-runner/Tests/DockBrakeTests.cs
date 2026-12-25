using System;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

public class DockBrakeTests
{
    readonly ITestOutputHelper output;
    public DockBrakeTests(ITestOutputHelper output) => this.output = output;

    // WORKING_VALUE: throttle, target speed and test durations. Compare identical approaches.
    [Theory]
    [InlineData(GearSelector.Reverse)]
    [InlineData(GearSelector.Drive)]
    public void LightBrakeReducesCrawlDistance(GearSelector selector)
    {
        double Roll(bool brake)
        {
            var s = ScenarioRunner.Setup(Suites.Find("park_flat_5min_comb@laden40"), new RunOptions());
            var m = s.Combo.Tractor;
            void Tick(DriverInput input)
            {
                s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, input, s.Ground);
                ScenarioRunner.StepBodies(s, 0.01);
            }
            var run = new DriverInput { Selector = selector, Throttle = 0.3 };
            for (int i = 0; i < 1000 && Math.Abs(m.SpeedForward) < 0.55; ++i) Tick(run);
            Assert.InRange(Math.Abs(m.SpeedForward), 0.55, 1.0);
            Assert.Equal(selector == GearSelector.Reverse ? -1 : 1, Math.Sign(m.SpeedForward));
            var start = s.Body.Position;
            var input = new DriverInput { Selector = selector, Brake = brake ? m.Def.brakes.blendingPedalTravel * 2 / 3 : 0 };
            double maxDemand = 0;
            for (int i = 0; i < 100; ++i)
            {
                Tick(input);
                Assert.True(Math.Abs(m.SpeedForward) < 1.0);
                Assert.Equal(0, m.RetarderCommand);
                Assert.Equal(0, m.EngineBrakeCommand);
                maxDemand = Math.Max(maxDemand, m.BrakeDemand);
            }
            double distance = Math.Abs(Vec3.Dot(s.Body.Position - start, s.Body.State.Rotation * Vec3.Forward));
            output.WriteLine($"{selector} pedal={input.Brake:F2} serviceMax={maxDemand:F3} distance={distance:F6} m v={m.SpeedForward:F5} m/s");
            return distance;
        }

        double coast = Roll(false);
        double braked = Roll(true);
        Assert.True(braked < coast, $"braked={braked:R} coast={coast:R}");
    }
}
