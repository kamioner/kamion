using System;
using System.Linq;
using Game.Controls;
using Game.UI.CabDisplays;
using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;
using Xunit.Abstractions;

namespace PhysicsRunner.Tests
{
    public class CabFuelTests
    {
        readonly ITestOutputHelper output;

        public CabFuelTests(ITestOutputHelper output) => this.output = output;

        // Prescribed speed and gear (dynamometer replay), sampled at 100 Hz for one minute.
        [Theory]
        [InlineData("idle", 0.0, 0, 0.0, 0, false)]
        [InlineData("engine_brake", 15.0, 9, 0.0, 1, true)]
        [InlineData("overrun", 15.0, 9, 0.0, 0, true)]
        [InlineData("drive", 15.0, 9, 0.55, 0, false)]
        public void TripCounter_ReplaysFuelAndDistance(string scenario, double speed, int gear,
            double throttle, int brakeLever, bool expectedCut)
        {
            const double dt = 0.01;
            const int steps = 6000;
            var model = ScenarioRunner.Defs.CreateModel("tractor_4x2_generic", new SolverSettings());
            var ground = new AnalyticGround(0, SurfaceProps.FromName("dry_asphalt"));
            var chassis = new ChassisState { Rotation = Quat.Identity, LinearVelocity = new Vec3(0, 0, speed) };
            var input = new DriverInput
            {
                Selector = gear == 0 ? GearSelector.Neutral : GearSelector.Drive,
                Throttle = throttle,
                RetarderLever = brakeLever
            };
            var source = new CabDisplaySource { ClockOverride = () => 720 };
            var display = new CabDisplayState();
            double initialFuel = source.FuelLitres, initialScr = source.ScrFluidLitres, initialOdo = source.OdometerKm;
            double peakTorque = model.Engine.Def.torqueCurveNm.Max();
            double expectedLitres = 0;
            double initialRpm = 0;

            source.Sample(model, null, false, null, null, null, 0, ref display);
            Assert.Equal(0, source.TripFuelLitres);
            for (int step = 1; step <= steps; step++)
            {
                model.InitializeMoving(speed, gear);
                if (gear == 0) model.Engine.Omega = model.Engine.IdleOmega;
                if (step == 1) initialRpm = model.Engine.Rpm;
                model.Step(dt, chassis, input, ground);
                source.Sample(model, null, false, null, null, null, step * dt, ref display);

                double load = Math.Clamp(model.EngineTorque / peakTorque, 0.05, 1);
                double bsfc = 198 * (1 + 0.45 * Math.Pow(1 - load, 2));
                double powerKw = model.EngineTorque * model.Engine.Omega / 1000;
                if (!expectedCut)
                    expectedLitres += Math.Max(2.4, powerKw * bsfc / 835) * dt / 3600;
            }

            output.WriteLine(FormattableString.Invariant(
                $"B142,{scenario},{steps * dt:F2},{speed:F2},{gear},{throttle:F2},{brakeLever},{initialRpm:F3},{model.Engine.LastLoad:F6},{model.Engine.EngineBrakeTorque:F3},{source.TripFuelLitres:F9},{source.FuelLitres:F9},{source.ScrFluidLitres:F9},{display.TripKm:F6},{display.OdometerKm:F6},{display.AvgConsumption:F6},{display.RangeKm:F6}"));
            Assert.Equal(expectedCut, model.Engine.FuelCutActive);
            if (brakeLever != 0) Assert.True(model.Engine.EngineBrakeTorque > 0);
            if (expectedCut) Assert.Equal(0, model.Engine.LastLoad);
            if (throttle > 0) Assert.True(expectedLitres > FuelFlowModel.IdleLitresPerHour / 60);
            Assert.Equal(expectedLitres, source.TripFuelLitres, 8);
            Assert.Equal(initialFuel - expectedLitres, source.FuelLitres, 8);
            Assert.Equal(initialScr - expectedLitres * CabDisplaySource.ScrFluidShare, source.ScrFluidLitres, 8);
            Assert.Equal((float)source.FuelLitres, display.FuelLitres);
            Assert.Equal(display.TripKm, speed * steps * dt / 1000, 8);
            Assert.Equal(initialOdo + display.TripKm, display.OdometerKm, 7);
            if (speed == 0)
                Assert.True(float.IsNaN(display.AvgConsumption));
            else
                Assert.Equal((float)(expectedLitres / display.TripKm * 100), display.AvgConsumption, 5);
        }

        [Fact]
        public void EngineFuelCut_ReleasesNearIdleAndWhenFuellingResumes()
        {
            const double dt = 0.01;
            var engine = ScenarioRunner.Defs.CreateModel("tractor_4x2_generic", new SolverSettings()).Engine;
            engine.Omega = (engine.Def.idleRpm + 101) * MathUtil.RpmToRadS;
            engine.ComputeTorque(0, 0, dt);
            Assert.True(engine.FuelCutActive);

            engine.Omega = (engine.Def.idleRpm + 99) * MathUtil.RpmToRadS;
            engine.ComputeTorque(0, 0, dt);
            Assert.False(engine.FuelCutActive);

            engine.Omega = 1400 * MathUtil.RpmToRadS;
            engine.UpdateEngineBrake(1, dt);
            engine.ComputeTorque(0, 0, dt);
            Assert.True(engine.FuelCutActive);
            engine.ComputeTorque(0, 1500 * MathUtil.RpmToRadS, dt);
            Assert.True(engine.LastLoad > 0);
            Assert.False(engine.FuelCutActive);

            engine.ComputeTorque(0, 0, dt);
            engine.Stalled = true;
            engine.ComputeTorque(0, 0, dt);
            Assert.False(engine.FuelCutActive);
        }
    }
}
