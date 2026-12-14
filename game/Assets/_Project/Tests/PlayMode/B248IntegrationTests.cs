using System;
using System.IO;
using System.Reflection;
using Game.Controls;
using Game.Gameplay;
using Game.UI.CabDisplays;
using Game.UI.Driving;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class B248IntegrationTests
    {
        const float Dt = 0.01f;
        SimulationMode previous;
        GameObject ramp;
        VehicleBody truck;
        TrailerBody trailer;
        DrivingHud hud;
        CabDisplaySource cab;
        CabDisplayState display;

        [SetUp]
        public void SetUp()
        {
            previous = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            // Isolated DrivingLab slab as in CombinationLabTests, long enough for the 240 s descent.
            var slope = Quaternion.Euler(Mathf.Atan(0.07f) * Mathf.Rad2Deg, 0, 0);
            var origin = Vector3.down * 500;
            ramp = new GameObject("B248 dry descent");
            ramp.transform.SetPositionAndRotation(origin + slope * new Vector3(0, -0.5f, 1500), slope);
            ramp.AddComponent<BoxCollider>().size = new Vector3(500, 1, 4000);
            ramp.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            var data = VehicleDataAsset.LoadDefault();
            var mats = GrayboxMaterials.CreateRuntime();
            truck = GrayboxTractorBuilder.Build(data, null, mats);
            trailer = GrayboxTrailerBuilder.Build(data, null, mats);
            truck.ResetPose(origin, slope);
            trailer.Initialize(data, CargoPreset.Gross40t, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            CombinationPlacement.Tractor(truck.Model, origin, slope, out var p, out var q);
            truck.SetPose(p, q);
            CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0, out var tp, out var tq);
            trailer.SetPose(tp, tq);
            truck.Model.EnduranceBrakesEnabled = false;
            truck.SetMoving(40f / 3.6f, 0);
            Physics.SyncTransforms();
            cab = new CabDisplaySource();
            hud = DrivingHud.Create(null, new DrivingHudContext { Vehicle = truck }, overlay: true);
            hud.OverrideDesktop(true);
        }

        [TearDown]
        public void TearDown()
        {
            Physics.simulationMode = previous;
            if (hud) Object.DestroyImmediate(hud.gameObject);
            if (truck) Object.DestroyImmediate(truck.gameObject);
            if (trailer) Object.DestroyImmediate(trailer.gameObject);
            if (ramp) Object.DestroyImmediate(ramp);
        }

        static FieldInfo Cache(string name) =>
            typeof(DrivingHud).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo Low = Cache("m_DLastLow"), Front = Cache("m_DLastAir1"), Rear = Cache("m_DLastAir2");

        void CheckDisplays(double time)
        {
            var a = truck.Model.Air;
            cab.Sample(truck.Model, trailer.Model, true, null, truck.transform, null, time, ref display);
            hud.RefreshNow();
            if (display.AirLowWarning != a.LowPressureWarning || (bool)Low.GetValue(hud) != a.LowPressureWarning ||
                display.AirCircuit1Bar != (float)a.Front || display.AirCircuit2Bar != (float)a.Rear ||
                (int)Front.GetValue(hud) != Mathf.RoundToInt((float)a.Front * 10) ||
                (int)Rear.GetValue(hud) != Mathf.RoundToInt((float)a.Rear * 10))
                Assert.Fail($"Air display mismatch at {time:F2} s");
        }

        void Step(DriverInput input)
        {
            truck.Input = input;
            truck.Tick(Dt);
            Physics.Simulate(Dt);
        }

        [Test]
        public void ParkTrailerAloneChangesWarning()
        {
            var a = truck.Model.Air;
            double full = a.ParkTrailer;
            for (int i = 0; i < 3; i++)
            {
                a.ParkTrailer = i == 1 ? 0 : full;
                Step(new DriverInput { Selector = GearSelector.Neutral });
                Assert.Greater(Math.Min(a.Front, a.Rear), truck.Model.Def.air.lowPressureWarningBar);
                Assert.AreEqual(i == 1, a.LowPressureWarning);
                CheckDisplays((i + 1) * Dt);
            }
        }

        // Mirrors SpeedHoldDriver and downhill_7pct_air_recovery_{control,pumping}.json.
        static DriverInput Input(int tick, double speed, bool pumping, ref double integral)
        {
            if (tick >= 24000)
                return new DriverInput { Selector = GearSelector.Neutral,
                    Brake = tick < 24700 || tick >= 68700 ? 1 : 0,
                    ParkingBrake = tick >= 24600 && tick < 66700 };
            double error = 40 / 3.6 - Math.Abs(speed);
            integral = MathUtil.Clamp(integral + error * 0.01, -5, 10);
            double throttle = MathUtil.Clamp01(0.25 * error + 0.06 * integral);
            double brake = MathUtil.Clamp01(-0.15 * (error + 0.5));
            if (brake > 0)
            {
                throttle = 0;
                integral = Math.Min(0, integral);
                if (pumping) brake = tick % 400 < 200 ? 0.6 : 0;
            }
            return new DriverInput { Selector = GearSelector.Drive, Throttle = throttle, Brake = brake };
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AirRecovery(bool pumping)
        {
            string scenario = pumping ? "pumping" : "control";
            var path = Path.Combine(Application.temporaryCachePath, $"B248-{scenario}-{Guid.NewGuid():N}.csv");
            Debug.Log(path);
            using var csv = new StreamWriter(path);
            csv.WriteLine("time_s,air_front_bar,air_rear_bar,park_trailer_bar,low_air_warning,speed_kmh,second_stop_m");
            double integral = 0, first = -1, lastClear = -1, distance = 0;
            bool low = false;
            Vector3 start = default;
            for (int i = 0; i < 69700; i++)
            {
                double speed = truck.Model.SpeedForward;
                if (i == 68700)
                {
                    Assert.That(speed * 3.6, Is.InRange(40d, 42d)); // WORKING_VALUE from scenario
                    start = truck.Body.position;
                }
                Step(Input(i, speed, pumping, ref integral));
                double t = (i + 1) * 0.01;
                var a = truck.Model.Air;
                CheckDisplays(t);
                if (!low && a.LowPressureWarning && first < 0) first = t;
                if (low && !a.LowPressureWarning) lastClear = t;
                low = a.LowPressureWarning;
                if (i >= 68700) distance = Vector3.Distance(start, truck.Body.position);
                csv.WriteLine(FormattableString.Invariant($"{t:F2},{a.Front:F6},{a.Rear:F6},{a.ParkTrailer:F6},{(low ? 1 : 0)},{truck.Model.SpeedForward * 3.6:F4},{distance:F4}"));
            }
            Debug.Log($"B248 pumping={pumping} first={first} clear={lastClear} stop={distance}");
            Assert.IsFalse(low);
            if (pumping)
            {
                Assert.That(first, Is.InRange(0.01, 240d));
                Assert.That(lastClear, Is.InRange(247d, 667d));
            }
            else Assert.AreEqual(-1d, first);
            Assert.Less(Math.Abs(truck.Model.SpeedForward), 0.05);
            Assert.That(distance, Is.InRange(5d, 25d)); // WORKING_VALUE
        }
    }
}
