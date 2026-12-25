using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

public class CabDirectionTests
{
    // WORKING_VALUE: samples of a refused button press, a stop and a fresh press.
    [Theory]
    [InlineData(GearSelector.Drive, GearSelector.Reverse, 3.0)]
    [InlineData(GearSelector.Reverse, GearSelector.Drive, -3.0)]
    public void RefusalDoesNotLatch_RepeatWorksWithoutNeutral(GearSelector current, GearSelector target, double speed)
    {
        var m = ScenarioRunner.Defs.CreateModel("tractor_4x2_generic", new SolverSettings());
        m.Amt.ForceState(current == GearSelector.Drive ? 2 : -1, false);
        void Tick(double v)
        {
            var input = new DriverInput { Selector = current, Brake = 1 };
            m.Amt.Update(0.01, input, v, v / m.WheelRadiusRef, m.Engine, 40000, 0, m.WheelRadiusRef);
        }
        var original = current;
        current = AmtController.CabSelector(current, target, speed);
        Assert.Equal(original, current);
        Tick(speed);
        Tick(0);
        current = AmtController.CabSelector(current, target, 0);
        Tick(0);
        Assert.Equal(target, current);
        Assert.Equal(target == GearSelector.Reverse ? -1 : 1, System.Math.Sign(m.Amt.Gear));
    }

    [Fact]
    public void RollingDriveFromNeutral_RemainsAvailable()
    {
        Assert.Equal(GearSelector.Drive, AmtController.CabSelector(GearSelector.Neutral, GearSelector.Drive, 15));
        Assert.Equal(GearSelector.Neutral, AmtController.CabSelector(GearSelector.Neutral, GearSelector.Drive, -3));
        Assert.Equal(GearSelector.Neutral, AmtController.CabSelector(GearSelector.Neutral, GearSelector.Reverse, 3));
    }
}
