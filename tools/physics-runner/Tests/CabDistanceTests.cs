using System;
using Game.UI.CabDisplays;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests;

public sealed class CabDistanceTests
{
    private const double SolverStep = 0.01;
    private readonly ITestOutputHelper output;
    private readonly AnalyticGround ground = new(0, SurfaceProps.FromName("dry_asphalt"));

    public CabDistanceTests(ITestOutputHelper output) => this.output = output;

    [Fact]
    public void AccelerationAndCruise_CompareReadCadencesOnTheSameSolver()
    {
        var model = NewModel();
        var solverRate = new Readout(model);
        var view20Hz = new Readout(model);
        var view5Hz = new Readout(model);
        double referenceMetres = 0;
        for (int step = 1; step <= 800; step++)
        {
            double speed = Math.Min(20, step * 0.05);
            Advance(model, speed);
            referenceMetres += speed * SolverStep;
            solverRate.Sample(model);
            if (step % 5 == 0) view20Hz.Sample(model);
            if (step % 20 == 0)
            {
                view5Hz.Sample(model);
                output.WriteLine(FormattableString.Invariant(
                    $"B167,drive,{model.Time:F2},{referenceMetres:F6},{solverRate.Metres:F6},{view20Hz.Metres:F6},{view5Hz.Metres:F6}"));
            }
        }

        // The discrete solver profile is a 4 s ramp to 20 m/s followed by 4 s at 20 m/s.
        Assert.Equal(120.1, referenceMetres, 8);
        solverRate.AssertTotals(referenceMetres, 7.90);
        // Current right-endpoint sampling adds 0.4 m / 1.9 m on the ramp at the slower cadences.
        view20Hz.AssertTotals(referenceMetres + 0.4, 7.90);
        view5Hz.AssertTotals(referenceMetres + 1.9, 8.00);
        output.WriteLine(FormattableString.Invariant(
            $"B167,driving_seconds,{solverRate.DrivingSeconds:F2},{view20Hz.DrivingSeconds:F2},{view5Hz.DrivingSeconds:F2}"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void ReverseCountsPositiveDistanceAndPausedReadsAddNothing(int readEvery)
    {
        var model = NewModel();
        var view = new Readout(model);
        AdvanceAndRead(model, view, -4, 200, readEvery);
        Assert.Equal(-14.4f, view.SpeedKmh);
        view.AssertTotals(8, 2);
        LogEdge("reverse", readEvery, model, view);

        // Consecutive display reads keep seeing the last, nonzero solver speed during pause.
        for (int read = 0; read < 10; read++) view.Sample(model);
        view.AssertTotals(8, 2);
        LogEdge("pause", readEvery, model, view);

        AdvanceAndRead(model, view, -4, 100, readEvery);
        view.AssertTotals(12, 3);
        LogEdge("resume", readEvery, model, view);
    }

    [Fact]
    public void GapInDisplayReads_AccountsForOneSecondThenResumesAtTheNewRead()
    {
        var model = NewModel();
        var continuous = new Readout(model);
        var interrupted = new Readout(model);
        AdvanceAndRead(model, continuous, 20, 250, 1);
        interrupted.Sample(model);
        continuous.AssertTotals(50, 2.5);
        interrupted.AssertTotals(20, 1);
        LogEdge("gap_continuous", 1, model, continuous);
        LogEdge("gap_interrupted", 250, model, interrupted);

        AdvanceAndRead(model, continuous, 20, 20, 1);
        interrupted.Sample(model);
        continuous.AssertTotals(54, 2.7);
        interrupted.AssertTotals(24, 1.2);
        LogEdge("after_gap_continuous", 1, model, continuous);
        LogEdge("after_gap_interrupted", 20, model, interrupted);
    }

    [Fact]
    public void SolverTimeResetKeepsTotalsButNewDisplaySourceStartsFresh()
    {
        var model = NewModel();
        var view = new Readout(model);
        AdvanceAndRead(model, view, 8, 200, 20);
        view.AssertTotals(16, 2);
        LogEdge("before_reset", 20, model, view);

        var restartedModel = NewModel();
        view.Sample(restartedModel);
        view.AssertTotals(16, 2);
        LogEdge("clock_reset", 20, restartedModel, view);

        AdvanceAndRead(restartedModel, view, 8, 60, 20);
        view.AssertTotals(20.8, 2.6);
        LogEdge("after_clock_reset", 20, restartedModel, view);

        var restartedView = new Readout(restartedModel);
        restartedView.AssertTotals(0, 0);
        LogEdge("new_source", 20, restartedModel, restartedView);
        AdvanceAndRead(restartedModel, restartedView, 8, 20, 20);
        restartedView.AssertTotals(1.6, 0.2);
        LogEdge("after_new_source", 20, restartedModel, restartedView);
    }

    private static VehicleModel NewModel() =>
        ScenarioRunner.Defs.CreateModel("tractor_4x2_generic", new SolverSettings());

    private void Advance(VehicleModel model, double speed)
    {
        var chassis = new ChassisState { Rotation = Quat.Identity, LinearVelocity = new Vec3(0, 0, speed) };
        var input = new DriverInput { Selector = GearSelector.Neutral };
        model.Step(SolverStep, chassis, input, ground);
    }

    private void AdvanceAndRead(VehicleModel model, Readout view, double speed, int steps, int readEvery)
    {
        for (int step = 1; step <= steps; step++)
        {
            Advance(model, speed);
            if (step % readEvery == 0) view.Sample(model);
        }
    }

    private void LogEdge(string phase, int readEvery, VehicleModel model, Readout view) =>
        output.WriteLine(FormattableString.Invariant(
            $"B167,{phase},{readEvery},{model.Time:F2},{view.Metres:F6},{view.DrivingSeconds:F6}"));

    private sealed class Readout
    {
        private readonly CabDisplaySource source = new() { ClockOverride = () => 720 };
        private readonly double initialOdometerKm;
        private CabDisplayState display;

        public Readout(VehicleModel model)
        {
            initialOdometerKm = source.OdometerKm;
            Sample(model);
        }

        public double Metres => display.TripKm * 1000;
        public double DrivingSeconds => source.DrivingSeconds;
        public float SpeedKmh => display.SpeedKmh;

        public void Sample(VehicleModel model) =>
            source.Sample(model, null, false, null, null, null, model.Time, ref display);

        public void AssertTotals(double metres, double seconds)
        {
            Assert.Equal(metres, Metres, 7);
            Assert.Equal(metres, (display.OdometerKm - initialOdometerKm) * 1000, 4);
            Assert.Equal(seconds, DrivingSeconds, 7);
        }
    }
}
