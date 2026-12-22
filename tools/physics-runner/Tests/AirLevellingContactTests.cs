using Game.Vehicle.Physics;
using PhysicsRunner.Sim;
using Xunit;

/// <summary>
/// One airborne wheel must not be treated as a ride-height sample. Full droop makes
/// Compression ≈ −0.5·travel, the axle mean goes negative, and levelling dumps bellows
/// pressure on the side that is still loaded.
/// </summary>
public class AirLevellingContactTests
{
    sealed class HalfGround : IGroundQuery
    {
        readonly IGroundQuery _inner;
        readonly double _minX;
        public HalfGround(IGroundQuery inner, double minX) { _inner = inner; _minX = minX; }
        public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
        {
            if (origin.x > _minX) { hit = default; return false; }
            return _inner.Raycast(origin, direction, maxDistance, out hit);
        }
    }

    static SimContext Settled()
    {
        var s = ScenarioRunner.Setup(Suites.Find("park_flat_5min_comb@empty"), new RunOptions());
        var brake = new DriverInput { Brake = 1, ParkingBrake = true };
        for (int i = 0; i < 500; i++)
        {
            s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, brake, s.Ground);
            ScenarioRunner.StepBodies(s, 0.01);
        }
        return s;
    }

    static void Hold(SimContext s, IGroundQuery ground, int steps)
    {
        var brake = new DriverInput { Brake = 1, ParkingBrake = true };
        for (int i = 0; i < steps; i++)
            s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, brake, ground);
    }

    [Fact]
    public void OneUnsupportedWheelDoesNotDumpAirPreload()
    {
        var both = Settled();
        double tractor0 = both.Combo.Tractor.Wheels[both.Combo.Tractor.Group.LeftOf(1)].Preload;
        double trailer0 = both.Combo.Trailer.Wheels[both.Combo.Trailer.Group.LeftOf(0)].Preload;
        Hold(both, both.Ground, 800);
        double tractorBoth = both.Combo.Tractor.Wheels[both.Combo.Tractor.Group.LeftOf(1)].Preload;
        double trailerBoth = both.Combo.Trailer.Wheels[both.Combo.Trailer.Group.LeftOf(0)].Preload;
        Assert.InRange(tractorBoth, tractor0 * 0.98, tractor0 * 1.02);
        Assert.InRange(trailerBoth, trailer0 * 0.98, trailer0 * 1.02);

        var half = Settled();
        var missRight = new HalfGround(half.Ground, 0.2);
        Hold(half, missRight, 800);
        var rearL = half.Combo.Tractor.Wheels[half.Combo.Tractor.Group.LeftOf(1)];
        var rearR = half.Combo.Tractor.Wheels[half.Combo.Tractor.Group.RightOf(1)];
        var trL = half.Combo.Trailer.Wheels[half.Combo.Trailer.Group.LeftOf(0)];
        var trR = half.Combo.Trailer.Wheels[half.Combo.Trailer.Group.RightOf(0)];
        Assert.True(rearL.Contact, "tractor rear left stays on the ground");
        Assert.False(rearR.Contact, "tractor rear right rays miss");
        Assert.True(trL.Contact, "trailer axle 1 left stays on the ground");
        Assert.False(trR.Contact, "trailer axle 1 right rays miss");
        Assert.InRange(rearL.Preload, tractor0 * 0.98, tractor0 * 1.02);
        Assert.InRange(trL.Preload, trailer0 * 0.98, trailer0 * 1.02);
    }
}
