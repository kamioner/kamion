using System.Collections;
using System.Reflection;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using PhysicsRunner.Sim;
using UnityEngine;
using Xunit;

// Supply only the hit returned by the engine. Cache and friction are production code.
namespace UnityEngine
{
    public class Collider
    {
        public GroundSurface Surface;
        public bool TryGetComponent(out GroundSurface surface) => (surface = Surface) != null;
    }
    public struct RaycastHit { public Collider collider; public Vec3 point, normal; public float distance; }
    public enum QueryTriggerInteraction { Ignore }
    public static class LayerMask { public static int NameToLayer(string name) => -1; }
    public static class Physics
    {
        public const int DefaultRaycastLayers = -1;
        public static Collider Current;
        public static bool Raycast(Vec3 p, Vec3 d, out RaycastHit hit, float distance, int mask, QueryTriggerInteraction mode)
        {
            hit = new RaycastHit { collider = Current };
            return true;
        }
    }
    public static class Conversion
    {
        public static Vec3 ToUnity(this Vec3 v) => v;
        public static Vec3 ToCore(this Vec3 v) => v;
    }
}
namespace Game.Core { public static class RoadWetness { public static float Value; } }
namespace Game.Vehicle.Runtime { public class GroundSurface { public SurfaceKind kind; } }

public class GroundAndReleaseTests
{
    [Fact]
    public void StreamedCollidersAndRain()
    {
        var query = new UnityGroundQuery(-1);
        double Grip()
        {
            Assert.True(query.Raycast(default, default, 1, out var hit));
            return hit.FrictionScale;
        }
        Physics.Current = new Collider();
        Game.Core.RoadWetness.Value = 0;
        Assert.Equal(1, Grip());
        Game.Core.RoadWetness.Value = 1;
        Assert.Equal(0.625, Grip());
        for (int i = 0; i < 1000; i++)
        {
            Physics.Current = new Collider { Surface = new GroundSurface { kind = SurfaceKind.Gravel } };
            Assert.Equal(0.7, Grip());
        }
        var cache = (IDictionary)typeof(UnityGroundQuery).GetField("m_Cache",
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(query);
        Assert.InRange(cache.Count, 1, 64);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0.2, 0.1, false)]
    [InlineData(0.1, 0.2, false)]
    [InlineData(-0.15, 0.15, false)]
    [InlineData(5, 5, false)]
    public void Release(double truck, double trailer, bool allowed)
    {
        var s = ScenarioRunner.Setup(Suites.Find("park_flat_5min_comb@laden40"), new RunOptions());
        var a = s.Body.State;
        var b = s.TrailerBody.State;
        a.LinearVelocity = new Vec3(truck, 0, 0);
        b.LinearVelocity = new Vec3(trailer, 0, 0);
        s.Combo.Trailer.SetLandingGear(true);
        s.Combo.Step(0.01, a, b, default, s.Ground);
        Assert.Equal(allowed, s.Combo.CanReleaseAtSpeed);
        Assert.Equal(allowed, s.Combo.Uncouple());
        Assert.Equal(!allowed, s.Combo.Coupled);
    }

    [Fact]
    public void RaisedLegsAtRestAreNotASpeedRefusal()
    {
        var s = ScenarioRunner.Setup(Suites.Find("park_flat_5min_comb@laden40"), new RunOptions());
        s.Combo.Trailer.SetLandingGear(false);
        s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, default, s.Ground);
        Assert.False(s.Combo.Uncouple());
        Assert.True(s.Combo.CanReleaseAtSpeed);
        Assert.True(s.Combo.Coupled);
    }

    [Fact]
    public void CaptureClearsParkValveInSameStep()
    {
        var s = ScenarioRunner.Setup(Suites.Find("park_flat_5min_comb@laden40"), new RunOptions());
        s.Combo.SetCoupledStatic(false);
        Assert.False(s.Combo.Coupled);
        Assert.True(s.Combo.Trailer.Brakes.ParkValveApplied);

        s.Combo.CouplingArmed = true;
        s.Combo.Step(0.01, s.Body.State, s.TrailerBody.State, default, s.Ground);

        Assert.True(s.Combo.Coupled);
        Assert.False(s.Combo.CouplingArmed);
        Assert.False(s.Combo.Trailer.Brakes.ParkValveApplied);
    }
}
