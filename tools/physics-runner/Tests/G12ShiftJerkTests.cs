using System;
using System.Collections.Generic;
using System.Linq;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests;

public class G12ShiftJerkTests
{
    readonly ITestOutputHelper output;
    public G12ShiftJerkTests(ITestOutputHelper output) => this.output = output;

    readonly record struct Sample(double Time, double Accel, int Gear, AmtState State);
    readonly record struct Reading(string Phase, double Time, double Accel, double Jerk);

    // One complete Drive -> shift -> Drive window, including a baseline sample.
    static List<Reading> Measure(List<Sample> window)
    {
        if (window.Count < 2 || window[0].State != AmtState.Drive ||
            window[^1].State != AmtState.Drive || window[0].Gear <= 0 ||
            window[^1].Gear <= window[0].Gear)
            throw new ArgumentException("Missing completed upshift");

        var readings = new List<Reading>();
        for (int i = 1; i < window.Count; i++)
        {
            var current = window[i];
            var previous = window[i - 1];
            double dt = current.Time - previous.Time;
            if (!(dt > 0) || !double.IsFinite(dt))
                throw new ArgumentException("Invalid simulation time");
            double jerk = (current.Accel - previous.Accel) / dt;
            if (!double.IsFinite(jerk)) throw new ArgumentException("Invalid acceleration");
            string phase = current.State switch
            {
                AmtState.ShiftTorqueRamp => "odjęcie",
                AmtState.ShiftNeutral or AmtState.ShiftSync => "przerwa",
                AmtState.ShiftEngage => "załączenie",
                AmtState.Drive when i == window.Count - 1 && previous.State == AmtState.ShiftEngage => "załączenie",
                _ => throw new ArgumentException("Unexpected AMT state")
            };
            readings.Add(new Reading(phase, current.Time, current.Accel, jerk));
        }
        if (!readings.Select(r => r.Phase).Distinct().SequenceEqual(new[] { "odjęcie", "przerwa", "załączenie" }))
            throw new ArgumentException("Incomplete shift");
        return readings;
    }

    static List<Sample> Signal(double slope) => new()
    {
        new(0, 2, 4, AmtState.Drive),
        new(.125, 2 + slope * .125, 4, AmtState.ShiftTorqueRamp),
        new(.375, 2 + slope * .375, 0, AmtState.ShiftNeutral),
        new(.5, 2 + slope * .5, 5, AmtState.ShiftEngage),
        new(1, 2 + slope, 5, AmtState.Drive)
    };

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void DerivativeMatchesSlope(double slope) =>
        Assert.All(Measure(Signal(slope)), r => Assert.Equal(slope, r.Jerk));

    [Fact]
    public void RejectsRepeatedTime()
    {
        var samples = Signal(0);
        samples[2] = samples[2] with { Time = samples[1].Time };
        Assert.Throws<ArgumentException>(() => Measure(samples));
    }

    [Fact]
    public void RejectsUnchangedGear()
    {
        var samples = Signal(0);
        samples[^1] = samples[^1] with { Gear = samples[0].Gear };
        Assert.Throws<ArgumentException>(() => Measure(samples));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("laden40")]
    public void FirstFlatUpshift(string load)
    {
        var sc = Suites.Find("launch_flat_comb@" + load);
        Assert.Equal(0, sc.ground.gradePercent);
        var s = ScenarioRunner.Setup(sc, new RunOptions());
        var driver = ScenarioRunner.CreateDriver(sc, s, out _);
        var amt = s.Combo.Tractor.Amt;
        var window = new List<Sample>();
        double dt = sc.dt;
        double speed = s.Body.Rotation.InverseRotate(s.Body.Velocity).z;
        Sample last = default;
        for (int i = 0; i * dt < sc.duration; i++)
        {
            var input = driver.Update(i * dt, dt, s);
            s.Combo.Step(dt, s.Body.State, s.TrailerBody.State, input, s.Ground);
            ScenarioRunner.StepBodies(s, dt);
            // Same longitudinal speed convention as VehicleModel, sampled after integration.
            double next = s.Body.Rotation.InverseRotate(s.Body.Velocity).z;
            var sample = new Sample((i + 1) * dt, (next - speed) / dt, amt.Gear, amt.State);
            speed = next;
            if (window.Count == 0 && sample.State == AmtState.ShiftTorqueRamp)
                window.Add(last);
            if (window.Count > 0)
            {
                window.Add(sample);
                if (sample.State == AmtState.Drive) break;
            }
            last = sample;
        }

        var readings = Measure(window);
        output.WriteLine($"{load} {window[0].Gear}->{window[^1].Gear} dt={dt} s");
        foreach (var group in readings.GroupBy(r => r.Phase))
        {
            var peak = group.MaxBy(r => Math.Abs(r.Jerk));
            output.WriteLine($"{group.Key} t={group.First().Time:F3}..{group.Last().Time:F3} s " +
                $"a=[{group.Min(r => r.Accel):F3},{group.Max(r => r.Accel):F3}] m/s² " +
                $"peak={peak.Jerk:F3} m/s³ @ {peak.Time:F3} s");
        }
    }
}
