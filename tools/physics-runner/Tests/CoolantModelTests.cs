using System;
using Game.Controls;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests;

public sealed class CoolantModelTests
{
    // WORKING_VALUE: nominal ambient from CabDisplaySource, used here as a cold-soak start.
    private const double AmbientC = 7.0;
    private readonly ITestOutputHelper output;

    public CoolantModelTests(ITestOutputHelper output) => this.output = output;

    [Theory]
    [InlineData(0.0, 86.0)]
    [InlineData(1.0, 94.0)]
    public void RegulatedEquilibriumAtLoadEndpoints(double load, double equilibriumC)
    {
        Assert.Equal(equilibriumC, CoolantModel.Step(equilibriumC, 1, true, load, AmbientC));
        double fromBelow = CoolantModel.Step(equilibriumC - 1, 1, true, load, AmbientC);
        double fromAbove = CoolantModel.Step(equilibriumC + 1, 1, true, load, AmbientC);
        Assert.True(fromBelow > equilibriumC - 1 && fromBelow < equilibriumC);
        Assert.True(fromAbove < equilibriumC + 1 && fromAbove > equilibriumC);
    }

    [Theory]
    [InlineData(0.0, 86.0, 999)]
    [InlineData(1.0, 94.0, 333)]
    public void ColdStartReachesRegulationWithoutWarning(double load, double equilibriumC, int expectedThermostatS)
    {
        double tempC = AmbientC;
        int thermostatS = 0;
        for (int second = 1; second <= 1800; second++)
        {
            double nextC = CoolantModel.Step(tempC, 1, true, load, AmbientC);
            Assert.InRange(nextC, tempC, equilibriumC);
            Assert.False(ShowsWarning(nextC));
            if (thermostatS == 0 && nextC >= CoolantModel.ThermostatC)
                thermostatS = second;
            tempC = nextC;
            if (second % 60 == 0)
                output.WriteLine(FormattableString.Invariant($"warmup,{load},{second},{tempC:R}"));
        }

        Assert.Equal(expectedThermostatS, thermostatS);
        Assert.Equal(equilibriumC, tempC, 5);
        output.WriteLine(FormattableString.Invariant($"thermostat,{load},{thermostatS}"));
    }

    [Fact]
    public void EngineOffCoolsFromFullLoadEquilibriumToAmbient()
    {
        double tempC = 94;
        for (int second = 1; second <= 6 * 3600; second++)
        {
            double nextC = CoolantModel.Step(tempC, 1, false, 0, AmbientC);
            Assert.InRange(nextC, AmbientC, tempC);
            tempC = nextC;
            if (second % 600 == 0)
                output.WriteLine(FormattableString.Invariant($"cooldown,0,{second},{tempC:R}"));
        }
        Assert.Equal(AmbientC + (94 - AmbientC) * Math.Exp(-6), tempC, 8);
    }

    [Fact]
    public void WarningBoundaryIsInclusiveAndRunningEngineCoolsBelowIt()
    {
        // CabDisplayState carries a float. Use adjacent display values at the threshold.
        Assert.Equal(105.0, CoolantModel.WarnC);
        float at = (float)CoolantModel.WarnC;
        float below = MathF.BitDecrement(at);
        float above = MathF.BitIncrement(at);
        Assert.False(ShowsWarning(below));
        Assert.True(ShowsWarning(at));
        Assert.True(ShowsWarning(above));

        double nextC = CoolantModel.Step(at, 1, true, 1, AmbientC);
        Assert.InRange(nextC, 94, below);
        Assert.False(ShowsWarning(nextC));
        output.WriteLine(FormattableString.Invariant($"boundary,{below:R},{at:R},{above:R},{nextC:R}"));
    }

    // Same conversion and comparison as CabDisplaySource and ClusterLayout.
    private static bool ShowsWarning(double tempC) => (float)tempC >= (float)CoolantModel.WarnC;
}
