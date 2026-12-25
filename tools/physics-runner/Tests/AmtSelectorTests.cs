using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

namespace PhysicsRunner.Tests
{
    /// <summary>
    /// A Reverse/Drive request refused at speed must not execute later from the cab's latched selector (B-512).
    /// </summary>
    public class AmtSelectorTests
    {
        static VehicleModel NewModel() => ScenarioRunner.Defs.CreateModel("tractor_4x2_generic", new SolverSettings());

        static void Step(AmtController amt, Engine e, VehicleModel m, DriverInput inp, double v, int n = 1)
        {
            double w = v / m.WheelRadiusRef;
            for (int i = 0; i < n; i++)
                amt.Update(0.01, inp, v, w, e, 18000, 0, m.WheelRadiusRef);
        }

        // WORKING_VALUE: sampled velocities and number of 10 ms ticks.
        [Theory]
        [InlineData(GearSelector.Reverse, 3.0)]
        [InlineData(GearSelector.Drive, -3.0)]
        public void RefusedFromNeutral_DoesNotEngageWhileBrakingToRest(GearSelector target, double speed)
        {
            var m = NewModel();
            var n = new DriverInput { Selector = GearSelector.Neutral, Brake = 1 };
            var request = new DriverInput { Selector = target, Brake = 1 };
            Step(m.Amt, m.Engine, m, n, speed);
            Step(m.Amt, m.Engine, m, request, speed);
            Assert.Equal(0, m.Amt.Gear);
            for (int i = 99; i >= 0; --i)
                Step(m.Amt, m.Engine, m, request, speed * i / 100);
            Assert.Equal(0, m.Amt.Gear);

            Step(m.Amt, m.Engine, m, n, 0);
            Step(m.Amt, m.Engine, m, request, 0);
            Assert.Equal(target == GearSelector.Reverse ? -1 : 1, System.Math.Sign(m.Amt.Gear));
        }

        [Fact]
        public void NeutralThenDrive_WhileRollingForward_ReengagesARoadGear()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(8, true);
            e.Omega = 1400 * MathUtil.RpmToRadS;
            const double v = 15.0;

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive, Throttle = 0.2 }, v);
            Step(amt, e, m, new DriverInput { Selector = GearSelector.Neutral }, v);
            Assert.Equal(0, amt.Gear);

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive, Throttle = 0 }, v, 20);
            Assert.True(amt.Gear > amt.Def.maxLaunchGear,
                $"rolling re-engage picked gear {amt.Gear}; launch gears would over-rev at {v} m/s");
            Assert.NotEqual(AmtState.Idle, amt.State);
        }

        [Fact]
        public void NeutralThenDrive_WithThrottle_DoesNotLaunchInALowGearAtSpeed()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(8, true);
            e.Omega = 1400 * MathUtil.RpmToRadS;
            const double v = 15.0;

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Neutral }, v);
            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive, Throttle = 0.5 }, v, 5);
            Assert.True(amt.Gear > amt.Def.maxLaunchGear,
                $"throttle re-engage picked gear {amt.Gear} at {v} m/s");
        }

        [Fact]
        public void NeutralThenDrive_WhileRollingBackward_StaysNeutral()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(-1, true);
            e.Omega = 1200 * MathUtil.RpmToRadS;

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Neutral }, -8.0);
            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive }, -8.0, 10);
            Assert.Equal(0, amt.Gear);
        }

        [Fact]
        public void ReverseRequestAtSpeed_IsIgnored_AndDoesNotEngageAfterStop()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(8, true);
            e.Omega = 1400 * MathUtil.RpmToRadS;

            var reverse = new DriverInput { Selector = GearSelector.Reverse, Brake = 0.3 };
            Step(amt, e, m, reverse, 15.0);
            Assert.True(amt.Gear > 0, $"R at 15 m/s changed gear to {amt.Gear}");

            Step(amt, e, m, reverse, 0.4, 20);
            Assert.True(amt.Gear > 0, $"stale R engaged reverse after stop: gear {amt.Gear}");
        }

        [Fact]
        public void ReverseRequest_AfterReturningToDrive_EngagesAtStandstill()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(8, true);
            e.Omega = 1400 * MathUtil.RpmToRadS;

            var reverse = new DriverInput { Selector = GearSelector.Reverse, Brake = 1 };
            Step(amt, e, m, reverse, 15.0);
            Step(amt, e, m, reverse, 0.0, 5);
            Assert.True(amt.Gear > 0, "stale R must stay rejected at standstill");

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive, Brake = 1 }, 0.0, 5);
            Step(amt, e, m, reverse, 0.0, 5);
            Assert.True(amt.Gear < 0, $"fresh R at standstill did not engage reverse: gear {amt.Gear}");
        }

        [Fact]
        public void DriveRequestAtSpeed_WhileReversing_DoesNotEngageAfterStop()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(-1, true);
            e.Omega = 1200 * MathUtil.RpmToRadS;

            var drive = new DriverInput { Selector = GearSelector.Drive, Brake = 0.3 };
            Step(amt, e, m, drive, -8.0);
            Assert.True(amt.Gear < 0, $"D while reversing changed gear to {amt.Gear}");

            Step(amt, e, m, drive, -0.4, 20);
            Assert.True(amt.Gear < 0, $"stale D engaged a forward gear after stop: gear {amt.Gear}");
        }

        [Fact]
        public void Standstill_DriveAndReverse_StillEngage()
        {
            var m = NewModel();
            var amt = m.Amt;
            var e = m.Engine;
            amt.ForceState(0, false);

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Drive }, 0.0, 5);
            Assert.InRange(amt.Gear, 1, amt.Def.maxLaunchGear);

            Step(amt, e, m, new DriverInput { Selector = GearSelector.Neutral }, 0.0, 2);
            Step(amt, e, m, new DriverInput { Selector = GearSelector.Reverse }, 0.0, 5);
            Assert.Equal(-1, amt.Gear);
        }
    }
}
