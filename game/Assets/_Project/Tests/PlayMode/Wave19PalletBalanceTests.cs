using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave19PalletBalanceTests
    {
        // CombinationLabTests coupling check: 100 Hz, observe seconds 20?24.
        const float Dt = 0.01f;
        const int Window = 200;
        // WORKING_VALUE: stationary endpoint speed bound, from ManifestLoad.Still (m/s).
        const double Rest = 0.01;

        [Test]
        public void MovingSamePalletsRearwardTransfersLoadFromKingpinToAxles()
        {
            var previous = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var tare = Measure(CargoPreset.Empty, 0);
                // WORKING_VALUE: fractions of the bay length measured from its front wall.
                var front = Measure(CargoPreset.Cargo24t, 0.35);
                var rear = Measure(CargoPreset.Cargo24t, 0.65);
                Assert.That(rear.mass, Is.EqualTo(front.mass));
                Assert.That(front.mass - tare.mass, Is.EqualTo(24000).Within(1e-6));
                Assert.That(front.pin, Is.GreaterThan(rear.pin));
                Assert.That(rear.pin, Is.GreaterThan(tare.pin));
                Assert.That(rear.axles, Is.GreaterThan(front.axles));
                Assert.That(front.axles, Is.GreaterThan(tare.axles));
            }
            finally { Physics.simulationMode = previous; }
        }

        static (double mass, double pin, double axles) Measure(CargoPreset preset, double fraction)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            VehicleBody truck = null;
            TrailerBody trailer = null;
            try
            {
                // WORKING_VALUE: isolated horizontal pad, dimensions in metres.
                var origin = new Vector3(0, -50, 0);
                floor.transform.position = origin + Vector3.down * 0.5f;
                floor.transform.localScale = new Vector3(60, 1, 60);
                floor.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                truck = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                truck.ResetPose(origin, Quaternion.identity);
                double tractorMass = truck.Model.MassProps.Mass;
                trailer.Initialize(data, CargoPreset.Empty, tractorMass);
                truck.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(truck.Model, origin, Quaternion.identity, out var p, out var q);
                truck.SetPose(p, q);
                var model = trailer.Model;
                CombinationPlacement.Coupled(truck.Model, p, q, model, 0, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                Physics.SyncTransforms();
                truck.Model.InitParking(true);
                truck.Input = new DriverInput { Selector = GearSelector.Drive, ParkingBrake = true };

                // ManifestLoad.TryLoad uses this preset on a parked, coupled combination.
                var combo = truck.Combination;
                trailer.SetCargo(preset, tractorMass, combo);
                if (preset != CargoPreset.Empty)
                {
                    var bay = model.Def.cargoBay;
                    var cargo = trailer.Cargo;
                    cargo.cogZSet = true;
                    cargo.cogZ = bay.frontZ - fraction * bay.length;
                    combo.SetCargo(cargo);
                    trailer.ApplyMassProps();
                }

                void Step()
                {
                    truck.Tick(Dt);
                    Physics.Simulate(Dt);
                }

                for (int i = 0; i < 2000; i++) Step();
                double weight = -model.Mass * Physics.gravity.y;
                // Mean vertical residual = m * delta(vY) / duration. Both endpoints
                // can move by Rest in opposite directions. Allow the same drift
                // between successive windows for each support (WORKING_VALUE).
                double tolerance = model.Mass * 2 * Rest / (Window * Dt);
                double pin = 0, axles = 0;
                Assert.That(Mathf.Abs(trailer.Body.linearVelocity.y), Is.LessThan(Rest));
                for (int w = 0; w < 2; w++)
                {
                    double saddle = 0, wheels = 0;
                    for (int i = 0; i < Window; i++)
                    {
                        Step();
                        saddle += combo.FifthWheel.ForceOnTrailer.y;
                        foreach (var wheel in model.Wheels) wheels += wheel.Fz * wheel.Normal.y;
                    }
                    saddle /= Window;
                    wheels /= Window;
                    double residual = saddle + wheels - weight;
                    Debug.Log(System.FormattableString.Invariant(
                        $"B432 {preset} z={model.Cargo.cogZ:F3}m window={w} mass={model.Mass:F2}kg pin={saddle:F2}N axles={wheels:F2}N weight={weight:F2}N residual={residual:F2}N tolerance={tolerance:F2}N"));
                    Assert.That(combo.FifthWheel.Coupled, Is.True);
                    Assert.That(model.LandingGearLoad, Is.Zero);
                    Assert.That(Mathf.Abs(trailer.Body.linearVelocity.y), Is.LessThan(Rest));
                    Assert.That(saddle + wheels, Is.EqualTo(weight).Within(tolerance));
                    if (w > 0)
                    {
                        Assert.That(saddle, Is.EqualTo(pin).Within(tolerance));
                        Assert.That(wheels, Is.EqualTo(axles).Within(tolerance));
                    }
                    pin = saddle;
                    axles = wheels;
                }
                return (model.Mass, pin, axles);
            }
            finally
            {
                if (truck != null) Object.DestroyImmediate(truck.gameObject);
                if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(floor);
            }
        }
    }
}
