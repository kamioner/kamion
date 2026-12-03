using System;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Controls;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Stage 2 PlayMode validation of the two-body adapter (tractor + semi-trailer as two PhysX Rigidbodies, the
    /// fifth wheel solved by the core's <see cref="CombinationModel"/>, no PhysX joint). Script simulation mode at
    /// exactly 0.01 s, geometry built per test 500 m below the scene. Reference values: the .NET runner
    /// (docs/PHYSICS_VALIDATION.md §3, run stage2-final).
    /// </summary>
    public class CombinationLabTests
    {
        const float Dt = 0.01f;
        static readonly Vector3 O = new Vector3(0f, -500f, 0f);
        SimulationMode m_PrevMode;
        GameObject m_World;
        VehicleBody m_Body;
        TrailerBody m_Trailer;

        [SetUp]
        public void SetUp()
        {
            m_PrevMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            m_World = new GameObject("TestWorld");
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Body != null) Object.DestroyImmediate(m_Body.gameObject);
            if (m_Trailer != null) Object.DestroyImmediate(m_Trailer.gameObject);
            Object.DestroyImmediate(m_World);
            Physics.simulationMode = m_PrevMode;
        }

        // ------------------------------------------------------------------ helpers

        GameObject Box(string name, Vector3 center, Vector3 size, Quaternion rot, SurfaceKind kind = SurfaceKind.DryAsphalt)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(m_World.transform, false);
            go.transform.SetPositionAndRotation(O + center, rot);
            go.transform.localScale = size;
            go.AddComponent<GroundSurface>().kind = kind;
            return go;
        }

        void Flat(SurfaceKind kind = SurfaceKind.DryAsphalt, float size = 900f) =>
            Box("Flat", new Vector3(0, -0.5f, 0), new Vector3(size, 1, size), Quaternion.identity, kind);

        /// <summary>Slab rising toward +Z at the given grade; returns the slope rotation.</summary>
        Quaternion Slope(float grade, float length = 400f)
        {
            var slope = Quaternion.Euler(-Mathf.Atan(grade) * Mathf.Rad2Deg, 0, 0);
            Box("Slope", slope * new Vector3(0, -0.5f, 0), new Vector3(120, 1, length), slope);
            return slope;
        }

        /// <summary>Coupled combination at static equilibrium, tractor origin at pos (on the ground).</summary>
        void SpawnCoupled(Vector3 pos, Quaternion rot, CargoPreset cargo, bool parked, float articulationDeg = 0f)
        {
            Build();
            m_Body.ResetPose(O + pos, rot);
            m_Trailer.Initialize(m_Body.Data, cargo, m_Body.Model.MassProps.Mass);
            m_Body.ConnectTrailer(m_Trailer, true);
            CombinationPlacement.Tractor(m_Body.Model, O + pos, rot, out Vector3 vp, out Quaternion vq);
            m_Body.SetPose(vp, vq);
            CombinationPlacement.Coupled(m_Body.Model, vp, vq, m_Trailer.Model, articulationDeg, out Vector3 tp, out Quaternion tq);
            m_Trailer.SetPose(tp, tq);
            Finish(parked);
        }

        /// <summary>Trailer parked on its legs (kingpin above kingpinGround, heading north) and the tractor aligned with
        /// its jaw <paramref name="gap"/> metres ahead of the kingpin (runner couple_uncouple: trailerGap 2.0).</summary>
        void SpawnParkedTrailer(Vector3 kingpinGround, CargoPreset cargo, float gap)
        {
            Build();
            float jaw = (float)m_Body.Model.Def.fifthWheel.position.z;
            m_Body.ResetPose(O + kingpinGround + new Vector3(0, 0, gap - jaw), Quaternion.identity);
            m_Trailer.Initialize(m_Body.Data, cargo, m_Body.Model.MassProps.Mass);
            m_Body.ConnectTrailer(m_Trailer, false);
            CombinationPlacement.Parked(m_Trailer.Model, O + kingpinGround, Quaternion.identity, out Vector3 tp, out Quaternion tq);
            m_Trailer.SetPose(tp, tq);
            Finish(false);
        }

        void Build()
        {
            Physics.SyncTransforms();
            var data = VehicleDataAsset.LoadDefault();
            var mats = GrayboxMaterials.CreateRuntime();
            m_Body = GrayboxTractorBuilder.Build(data, null, mats);
            m_Trailer = GrayboxTrailerBuilder.Build(data, null, mats);
        }

        void Finish(bool parked)
        {
            Physics.SyncTransforms();
            m_Body.Model.InitParking(parked);
            m_Body.Input = new DriverInput { Selector = GearSelector.Drive, ParkingBrake = parked };
        }

        void Step(int n, Action perStep = null)
        {
            var vis = m_Body.GetComponent<VehicleVisuals>();
            var tvis = m_Trailer.GetComponent<TrailerVisuals>();
            for (int i = 0; i < n; i++)
            {
                perStep?.Invoke();
                m_Body.Tick(Dt);
                Physics.Simulate(Dt);
                vis.Capture(Dt);
                tvis.Capture(Dt);
            }
        }

        void SetInput(float throttle, float brake, float steer, GearSelector sel, bool park = false)
        {
            var inp = m_Body.Input;
            inp.Throttle = throttle; inp.Brake = brake; inp.Steer = steer; inp.Selector = sel; inp.ParkingBrake = park;
            m_Body.Input = inp;
        }

        double ForwardKmh => m_Body.Model.SpeedForward * 3.6;
        FifthWheel Fw => m_Body.Combination.FifthWheel;
        double ArticulationDeg => Fw.Articulation * MathUtil.Rad2Deg;

        // ------------------------------------------------------------------ tests

        [Test]
        public void MassProperties_Trailer_IncludeCargo()
        {
            Flat();
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Gross40t, true);
            var mp = m_Trailer.Model.MassProps;
            Assert.AreEqual(mp.Mass, m_Trailer.Body.mass, 1.0, "trailer Rigidbody mass = definition + cargo");
            Assert.AreEqual(40000.0, m_Body.Model.MassProps.Mass + mp.Mass, 1.0, "40 t preset = 40.0 t gross combination mass");
            Assert.IsFalse(m_Trailer.Body.automaticInertiaTensor);
            Assert.IsTrue(m_Body.Coupled);
            // ADR 0165: the solver couples the bodies; PhysX tractor-trailer contacts are ignored (runner parity).
            Assert.IsTrue(m_Body.IsCollisionIgnored(m_Trailer), "tractor-trailer collider pairs ignored");
        }

        /// <summary>Runner couple_uncouple@laden40: reverse at idle creep into the braked 40 t trailer on its legs, the jaw locks, legs up, drive off.</summary>
        [TestCase(CargoPreset.Gross40t, TestName = "Coupling_UnderLoad_40t_SmoothAndKingpinLoadStatic")]
        [TestCase(CargoPreset.Empty, TestName = "Coupling_Empty_SmoothAndKingpinLoadStatic")]
        public void Coupling(CargoPreset cargo)
        {
            Flat();
            SpawnParkedTrailer(new Vector3(0, 0, 0), cargo, 2.0f);
            var c = m_Body.Combination;
            double maxDv = 0, maxLong = 0, maxErrAfter = 0;
            Vector3 vA = m_Body.Body.linearVelocity, vB = m_Trailer.Body.linearVelocity;
            double t = 0, kpSum = 0; int kpN = 0;
            for (int i = 0; i < 2600; i++)
            {
                t = i * Dt;
                if (t < 1.0) SetInput(0, 1, 0, GearSelector.Reverse);
                else if (t < 6.0) SetInput(0.05f, 0, 0, GearSelector.Reverse);
                else if (t < 7.0) SetInput(0, 1, 0, GearSelector.Reverse);
                else if (t < 17.0) SetInput(0, 1, 0, GearSelector.Drive);
                else SetInput(0.25f, 0, 0, GearSelector.Drive);
                if (i == 50) c.CouplingArmed = true;
                if (i == 800) m_Trailer.Model.LandingGearDown = false;
                Step(1);
                Vector3 a = m_Body.Body.linearVelocity, b = m_Trailer.Body.linearVelocity;
                maxDv = Math.Max(maxDv, Math.Max((a - vA).magnitude, (b - vB).magnitude));
                vA = a; vB = b;
                if (t >= 2 && t <= 8) maxLong = Math.Max(maxLong, Math.Abs(Fw.KingpinLoadLocal.z));
                if (Fw.Coupled && Fw.SinceCoupled > 1.0) maxErrAfter = Math.Max(maxErrAfter, Fw.PositionError);
                if (t >= 20 && t <= 24) { kpSum += Fw.KingpinLoadLocal.y; kpN++; }
            }
            double kpRatio = kpSum / Math.Max(1, kpN) / c.StaticKingpinLoad;
            Debug.Log($"[TEST] coupling {cargo}: events {Fw.CouplingEvents}, kingpin load / static {kpRatio:F3}, coupling bump max |Fx| {maxLong / 1000:F1} kN, " +
                      $"max |dv| per step {maxDv:F3} m/s, max kingpin error after engagement {maxErrAfter * 1000:F3} mm, speed {ForwardKmh:F1} km/h, gear {m_Body.Model.Amt.Gear}");
            Assert.AreEqual(1, Fw.CouplingEvents, "jaw locks once");
            Assert.IsTrue(m_Body.Coupled);
            Assert.That(kpRatio, Is.InRange(0.9, 1.1), "kingpin load after raising the legs = static nose load (runner check)");
            Assert.Less(maxLong / 1000, 150.0, "coupling bump ≤ 150 kN (runner check, compliant jaw engagement)");
            Assert.Less(maxDv, 0.35, "no solver explosion: |Δv| per step < 0.35 m/s");
            Assert.Less(maxErrAfter, 0.005, "kingpin position error < 5 mm once engaged (runner ≤ 0.16 mm)");
            Assert.Greater(ForwardKmh, 3.0, "combination drives off after coupling");
        }

        [TestCase(0f, TestName = "Standstill_12pct_40t_Uphill_ParkingBrake_60s_NoDrift")]
        [TestCase(180f, TestName = "Standstill_12pct_40t_Downhill_ParkingBrake_60s_NoDrift")]
        public void Standstill_12pct_40t(float yaw)
        {
            var slope = Slope(0.12f);
            var rot = slope * Quaternion.Euler(0, yaw, 0);
            SpawnCoupled(Vector3.zero, rot, CargoPreset.Gross40t, true);
            SetInput(0, 0, 0, GearSelector.Neutral, park: true);
            Step(300); // 3 s settle
            Vector3 a0 = m_Body.Body.worldCenterOfMass, b0 = m_Trailer.Body.worldCenterOfMass;
            Step(6000);
            float maxV = 0f;
            for (int i = 0; i < 100; i++) { Step(1); maxV = Mathf.Max(maxV, m_Body.Body.linearVelocity.magnitude, m_Trailer.Body.linearVelocity.magnitude); }
            float dA = (m_Body.Body.worldCenterOfMass - a0).magnitude, dB = (m_Trailer.Body.worldCenterOfMass - b0).magnitude;
            Debug.Log($"[TEST] 12 % 40 t yaw {yaw}: drift tractor {dA * 1000:F2} mm, trailer {dB * 1000:F2} mm over 61 s, end |v| {maxV * 1000:F3} mm/s, " +
                      $"park {m_Body.Model.ParkingBrakeState:F2}, articulation {ArticulationDeg:F3}°, kingpin err {Fw.PositionError * 1000:F3} mm");
            Assert.Less(dA, 0.01f, "tractor drift < 1 cm over 60 s");
            Assert.Less(dB, 0.01f, "trailer drift < 1 cm over 60 s");
            Assert.Less(maxV, 0.005f, "no creep or oscillation at the end");
        }

        /// <summary>Runner launch_6pct_uphill_comb@laden40: 2 s on the service brake, then full throttle; hill-start aid holds.</summary>
        [Test]
        public void HillStart_6pct_40t_NoRollback()
        {
            var slope = Slope(0.06f, 500f);
            SpawnCoupled(slope * new Vector3(0, 0, -150f), slope, CargoPreset.Gross40t, false); // on the slope plane
            // Runner frame: position along the slope; rollback = most negative displacement after the brake release.
            Vector3 fwd = slope * Vector3.forward;
            SetInput(0, 1, 0, GearSelector.Drive);
            Step(200);
            Vector3 p0 = m_Body.Body.position;
            double rollback = 0, t15 = double.NaN;
            int shifts0 = m_Body.Model.Amt.ShiftCount;
            for (int i = 0; i < 3000; i++)
            {
                SetInput(1, 0, 0, GearSelector.Drive);
                Step(1);
                double s = Vector3.Dot(m_Body.Body.position - p0, fwd);
                rollback = Math.Min(rollback, s);
                if (double.IsNaN(t15) && ForwardKmh >= 15) t15 = (i + 1) * Dt;
            }
            int shifts = m_Body.Model.Amt.ShiftCount - shifts0;
            Debug.Log($"[TEST] hill start 6 % 40 t: rollback {-rollback * 1000:F1} mm, 0-15 km/h {t15:F2} s (runner 4.84 s, ADR 0134), speed after 30 s {ForwardKmh:F1} km/h, " +
                      $"gear {m_Body.Model.Amt.Gear}, shifts {shifts}, clutch {m_Body.Model.Amt.ClutchTempC:F0} °C");
            Assert.Less(-rollback, 0.05, "rollback < 5 cm (runner 2.3 mm)");
            Assert.IsFalse(double.IsNaN(t15), "reaches 15 km/h within 30 s");
            // Reference = runner launch_6pct_uphill_comb@laden40 after ADR 0134 (4.84 s; was 4.5 s). Tolerance kept at the old
            // absolute ±0.45 s (not widened).
            Assert.AreEqual(4.84, t15, 0.45, "0-15 km/h within ±0.45 s of the runner (4.84 s, ADR 0134)");
            Assert.LessOrEqual(shifts, 14, "no gear hunting (runner limit 14 shifts)");
        }

#if UNITY_EDITOR
        [Test]
        public void HillRamp_40t_KeepsWheelContactAcrossColliderStrips()
        {
            var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/_Project/Environment/DrivingLab/HillRampCollider.asset");
            Assert.IsNotNull(mesh);
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            float longestEdge = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                for (int j = 0; j < 3; j++)
                    longestEdge = Mathf.Max(longestEdge,
                        Vector3.Distance(vertices[triangles[i + j]], vertices[triangles[i + (j + 1) % 3]]));
            }
            Assert.That(longestEdge, NUnit.Framework.Is.InRange(0.01f, 50f), "maximum collider triangle edge (m)");

            var collider = m_World.AddComponent<MeshCollider>();
            m_World.transform.position = O;
            collider.sharedMesh = mesh;
            m_World.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;

            const float grade = DrivingLabLayout.HillGrade;
            float seam = DrivingLabLayout.HillLength * 0.5f;
            float start = seam - 15f;
            var slope = Quaternion.Euler(-Mathf.Atan(grade) * Mathf.Rad2Deg, 0, 0);
            SpawnCoupled(new Vector3(0, grade * start, start), slope, CargoPreset.Gross40t, false);
            var tractorBoxes = m_Body.GetComponentsInChildren<BoxCollider>();
            var trailerBoxes = m_Trailer.GetComponentsInChildren<BoxCollider>();
            Assert.IsNotEmpty(tractorBoxes);
            Assert.IsNotEmpty(trailerBoxes);
            Vector3 normal = slope * Vector3.up;
            float minClearance = float.PositiveInfinity;
            void CheckClearance(BoxCollider[] boxes)
            {
                foreach (var box in boxes)
                {
                    var t = box.transform;
                    Vector3 half = box.size * 0.5f;
                    float clearance = Vector3.Dot(t.TransformPoint(box.center) - O, normal)
                        - Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.right * half.x), normal))
                        - Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.up * half.y), normal))
                        - Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.forward * half.z), normal));
                    Assert.GreaterOrEqual(clearance, -0.01f, box.name);
                    minClearance = Mathf.Min(minClearance, clearance);
                }
            }

            SetInput(0, 1, 0, GearSelector.Drive);
            Step(200);
            AssertWheelContact(m_Body.Model.Wheels, grade);
            AssertWheelContact(m_Trailer.Model.Wheels, grade);
            CheckClearance(tractorBoxes);
            CheckClearance(trailerBoxes);

            SetInput(1, 0, 0, GearSelector.Drive);
            double rearContact = start;
            for (int i = 0; i < 2000 && rearContact <= seam; i++)
            {
                Step(1);
                AssertWheelContact(m_Body.Model.Wheels, grade);
                rearContact = AssertWheelContact(m_Trailer.Model.Wheels, grade);
                CheckClearance(tractorBoxes);
                CheckClearance(trailerBoxes);
            }
            Assert.Greater(rearContact, seam, "the last trailer wheel must cross the centre strip boundary");
            Debug.Log($"[TEST] HillRamp: {triangles.Length / 3} triangles, maximum edge {longestEdge:F3} m, " +
                      $"last trailer wheel at {rearContact:F3} m after crossing the boundary at {seam:F1} m, " +
                      $"minimum chassis collider clearance {minClearance:F3} m");
        }

        static double AssertWheelContact(WheelState[] wheels, float grade)
        {
            double rearContact = double.PositiveInfinity;
            foreach (var wheel in wheels)
            {
                Assert.IsTrue(wheel.Contact, wheel.Name);
                Assert.Greater(wheel.Fz, 0, wheel.Name);
                Assert.AreEqual(O.y + grade * wheel.ContactPoint.z, wheel.ContactPoint.y, 0.005, wheel.Name);
                rearContact = Math.Min(rearContact, wheel.ContactPoint.z);
            }
            return rearContact;
        }
#endif

        /// <summary>Runner brake_80_0_dry_abs_comb: 80 km/h in 11th, coast 0.5 s, full service brake, ABS on.</summary>
        [TestCase(CargoPreset.Empty, 39.0, TestName = "Brake_80_0_Dry_Abs_Empty_WithinTenPercentOfRunner")]
        [TestCase(CargoPreset.Gross40t, 40.5, TestName = "Brake_80_0_Dry_Abs_40t_WithinTenPercentOfRunner")]
        public void Brake_80_0_Dry_Abs(CargoPreset cargo, double runnerMetres)
        {
            Flat();
            SpawnCoupled(new Vector3(0, 0, -300f), Quaternion.identity, cargo, false);
            m_Body.SetMoving(80f / 3.6f, 11);
            Physics.SyncTransforms();
            SetInput(0, 0, 0, GearSelector.Drive);
            Step(50);
            Vector3 p0 = m_Body.Body.position;
            double dist = double.NaN, maxArt = 0, maxLat = 0;
            bool absSeen = false;
            for (int i = 0; i < 2000; i++)
            {
                SetInput(0, 1, 0, GearSelector.Drive);
                Step(1);
                absSeen |= m_Body.Model.Air.AbsAnyActive || m_Trailer.Model.Brakes.AbsAnyActive;
                maxArt = Math.Max(maxArt, Math.Abs(ArticulationDeg));
                maxLat = Math.Max(maxLat, Math.Abs(m_Body.Body.position.x - O.x));
                if (Math.Abs(m_Body.Model.SpeedForward) < 0.05) { dist = (m_Body.Body.position - p0).magnitude; break; }
            }
            Debug.Log($"[TEST] 80-0 dry ABS {cargo}: {dist:F2} m vs runner {runnerMetres:F1} m ({(dist / runnerMetres - 1) * 100:F1} %), ABS active {absSeen}, " +
                      $"max articulation {maxArt:F2}°, lateral deviation {maxLat:F2} m");
            Assert.IsFalse(double.IsNaN(dist), "combination must stop");
            Assert.AreEqual(runnerMetres, dist, runnerMetres * 0.10, "stop distance within ±10 % of the runner");
            Assert.Less(maxArt, 3.0, "straight-line stop, no trailer swing");
        }

        // B-079 r2: reproduce the runner start and braking commands through the PhysX adapter.
        [TestCase("wet_noabs", SurfaceKind.WetAsphalt, false, false)]
        [TestCase("wet_noabs", SurfaceKind.WetAsphalt, false, true)]
        [TestCase("wet_abs", SurfaceKind.WetAsphalt, true, false)]
        [TestCase("wet_abs", SurfaceKind.WetAsphalt, true, true)]
        [TestCase("gravel_lab", SurfaceKind.Gravel, true, false)]
        [TestCase("gravel_lab", SurfaceKind.Gravel, true, true)]
        [TestCase("grass_lab", SurfaceKind.Grass, true, false)]
        [TestCase("grass_lab", SurfaceKind.Grass, true, true)]
        public void B079_BrakeComparison(string scenario, SurfaceKind surface, bool absEnabled, bool autopilot)
        {
            Flat(surface);
            SpawnCoupled(new Vector3(0, 0, -300f), Quaternion.identity, CargoPreset.Gross40t, false);
            var tractor = m_Body.Model;
            var trailer = m_Trailer.Model;
            tractor.Air.AbsEnabled = absEnabled;
            trailer.Brakes.AbsEnabled = absEnabled;
            m_Body.SetMoving(80f / 3.6f, 11);
            Physics.SyncTransforms();
            SetInput(0, 0, 0, GearSelector.Drive);
            Step(50);

            var pilot = new StraightRunPilot
            {
                Wheelbase = tractor.Def.axles[0].positionZ - tractor.Def.axles[1].positionZ,
                MaxRoadWheelAngle = tractor.Steering.MaxAngle,
            };
            if (autopilot)
            {
                Vector3 p = m_Body.Body.position;
                Vector3 f = m_Body.Body.rotation * Vector3.forward;
                pilot.BeginBraking(p.x, p.z, f.x, f.z, Dt, tractor.SpeedForward);
            }

            string directory = Environment.GetEnvironmentVariable("KAMION_B079_PLAYER_CSV");
            if (string.IsNullOrEmpty(directory))
                directory = Path.Combine(Application.persistentDataPath, "b079-brake");
            Directory.CreateDirectory(directory);
            string driver = autopilot ? "pilot" : "timeline";
            string path = Path.Combine(directory, $"{scenario}_{driver}@laden40.csv");
            var csv = new StringBuilder("t,x,y,z,v_fwd,brake_in,platform");
            for (int i = 0; i < tractor.Wheels.Length; i++) csv.Append($",tractor_{i}_slip");
            for (int i = 0; i < trailer.Wheels.Length; i++) csv.Append($",trailer_{i}_slip");
            csv.AppendLine();

            void Record(int step)
            {
                Vector3 p = m_Body.Body.position;
                csv.Append(FormattableString.Invariant(
                    $"{step / 100.0:F2},{p.x:R},{p.y:R},{p.z:R},{tractor.SpeedForward:R},{m_Body.Input.Brake:R},{Application.platform}"));
                foreach (var wheel in tractor.Wheels)
                    csv.Append(FormattableString.Invariant($",{wheel.SlipRatio:R}"));
                foreach (var wheel in trailer.Wheels)
                    csv.Append(FormattableString.Invariant($",{wheel.SlipRatio:R}"));
                csv.AppendLine();
            }

            Assert.AreEqual(40000.0, tractor.MassProps.Mass + trailer.MassProps.Mass, 1.0);
            Assert.AreEqual(4, tractor.Settings.substeps);
            foreach (var wheel in tractor.Wheels)
                Assert.IsTrue(wheel.Contact && wheel.SurfaceId == (int)surface, wheel.Name);
            foreach (var wheel in trailer.Wheels)
                Assert.IsTrue(wheel.Contact && wheel.SurfaceId == (int)surface, wheel.Name);
            Record(50);
            bool stopped = false;
            for (int step = 51; step <= 2000; step++)
            {
                if (autopilot)
                {
                    Vector3 p = m_Body.Body.position;
                    Vector3 f = m_Body.Body.rotation * Vector3.forward;
                    var input = new DriverInput();
                    pilot.Step(Dt, p.x, p.z, f.x, f.z, tractor.SpeedForward, ref input);
                    m_Body.Input = input;
                }
                else SetInput(0, 1, 0, GearSelector.Drive);
                Step(1);
                Record(step);
                if (Math.Abs(tractor.SpeedForward) < 0.05)
                {
                    stopped = true;
                    break;
                }
            }
            File.WriteAllText(path, csv.ToString());
            Debug.Log($"[B079] {Application.platform}: {path}");
            Assert.IsTrue(stopped, "The combination must stop within the scenario duration.");
        }

        /// <summary>
        /// ADR 0082 (owner recording 2026-11-10, 108-114 s: 90 -> 94 km/h at full throttle while changing lanes): the
        /// speed limiter holds the set speed in the two-body Unity adapter too, straight and through lane changes, on
        /// asphalt and with the wheels on grass (wheel spin must not carry the vehicle past the limiter).
        /// </summary>
        [TestCase(SurfaceKind.DryAsphalt, CargoPreset.Empty, TestName = "SpeedLimiter_FullThrottle_LaneChanges_Asphalt_Empty")]
        [TestCase(SurfaceKind.DryAsphalt, CargoPreset.Gross40t, TestName = "SpeedLimiter_FullThrottle_LaneChanges_Asphalt_40t")]
        [TestCase(SurfaceKind.Grass, CargoPreset.Empty, TestName = "SpeedLimiter_FullThrottle_LaneChanges_Grass_Empty")]
        public void SpeedLimiter_FullThrottle_LaneChanges(SurfaceKind surface, CargoPreset cargo)
        {
            Flat(surface, 2600f);
            SpawnCoupled(new Vector3(0, 0, -1200f), Quaternion.identity, cargo, false);
            m_Body.SetMoving(88f / 3.6f, 11);
            Physics.SyncTransforms();
            double maxStraight = 0, maxSwerve = 0, maxGround = 0, endKmh = 0;
            for (int i = 0; i < 3600; i++)
            {
                float t = i * Dt;
                // 0-14 s straight, then 4 s-period lane changes (about 2.5 m/s2 lateral at 90 km/h).
                float steer = t < 14f ? 0f : 0.02f * Mathf.Sin(2f * Mathf.PI * (t - 14f) / 4f);
                SetInput(1, 0, steer, GearSelector.Drive);
                Step(1);
                double v = ForwardKmh;
                if (t < 14f) maxStraight = Math.Max(maxStraight, v); else maxSwerve = Math.Max(maxSwerve, v);
                maxGround = Math.Max(maxGround, m_Body.Body.linearVelocity.magnitude * 3.6);
                endKmh = v;
            }
            double lim = m_Body.Model.Def.driveline.speedLimiterKmh;
            Debug.Log($"[TEST] limiter {surface} {cargo}: max straight {maxStraight:F2}, max in lane changes {maxSwerve:F2}, max ground speed {maxGround:F2}, end {endKmh:F2} km/h (set {lim:F0})");
            Assert.LessOrEqual(maxStraight, lim + 0.5, "limiter, straight");
            Assert.LessOrEqual(maxSwerve, lim + 0.5, "limiter, lane changes");
            Assert.LessOrEqual(maxGround, lim + 1.0, "ground speed of the tractor body");
        }

        /// <summary>Runner jackknife_wet_curve_noabs@empty: R120 at 60 km/h on wet asphalt, EBS fault (no ABS, no load
        /// sensing), half pedal at 6 s with the steering held: the light drive axle locks and the combination folds.</summary>
        [Test]
        public void Jackknife_Wet_NoAbs_IsPossible()
        {
            Flat(SurfaceKind.WetAsphalt);
            const float R = 120f;
            var center = new Vector3(-R, 0f, 0f);
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Empty, false);
            var m = m_Body.Model; var tb = m_Trailer.Model.Brakes;
            m.Air.AbsEnabled = false; m.Air.LoadSensingEnabled = false;
            tb.AbsEnabled = false; tb.LoadSensingEnabled = false;
            m_Body.SetMoving(60f / 3.6f, 0);
            Physics.SyncTransforms();
            var ap = new AutopilotDriverInput { CircleCenter = O + center, Radius = R, Clockwise = false, TargetSpeedKmh = 60f, LookAhead = 18f, Enabled = true };
            var intent = new DriverIntent();
            float held = 0f;
            double maxArt = 0; bool finite = true;
            for (int i = 0; i < 1400; i++)
            {
                float t = i * Dt;
                ap.Sample(Dt, new VehicleFeedback { Position = m_Body.Body.position, Forward = m_Body.transform.forward, ForwardSpeed = (float)m.SpeedForward }, ref intent);
                if (t < 6f) { held = intent.Steer; SetInput(intent.Throttle, intent.Brake, intent.Steer, GearSelector.Drive); }
                else SetInput(0, 0.5f, held, GearSelector.Drive);
                Step(1);
                if (t >= 6f) maxArt = Math.Max(maxArt, Math.Abs(ArticulationDeg));
                finite &= !float.IsNaN(m_Body.Body.position.x) && !float.IsNaN(m_Trailer.Body.position.x);
            }
            Debug.Log($"[TEST] jackknife wet no ABS (empty): max articulation {maxArt:F1}° (runner 81.4°), steer held {held:F3}, end speed {ForwardKmh:F1} km/h");
            Assert.IsTrue(finite, "no NaN");
            Assert.GreaterOrEqual(maxArt, 30.0, "jackknife must be possible (runner check ≥ 30°)");
        }

        [Test]
        public void LandingFromHalfMetre_Laden40_DampsFirstRebound()
        {
            Flat();
            SpawnCoupled(new Vector3(0, 0.5f, 0), Quaternion.identity, CargoPreset.Gross40t, false);
            var height = new double[600];
            int landing = -1, relaunchSteps = 0;
            bool previousAir = true;
            double maxError = 0;
            double maxPenetration = 0;
            for (int i = 0; i < height.Length; i++)
            {
                Step(1);
                var a = m_Body.Body;
                var b = m_Trailer.Body;
                // Mass-weighted height relative to the test origin. Gravity cancels in the energy ratio.
                height[i] = a.mass * (double)(a.worldCenterOfMass.y - O.y) + b.mass * (double)(b.worldCenterOfMass.y - O.y);
                bool air = !Array.Exists(m_Body.Model.Wheels, w => w.Contact) &&
                           !Array.Exists(m_Trailer.Model.Wheels, w => w.Contact) &&
                           m_Body.RoadContactForce.SqrMagnitude == 0 && m_Trailer.RoadContactForce.SqrMagnitude == 0;
                if (landing < 0 && !air) landing = i;
                if (landing >= 0 && air && previousAir) relaunchSteps++;
                previousAir = air;
                maxError = Math.Max(maxError, Fw.PositionError);
                maxPenetration = Math.Max(maxPenetration, Math.Max(m_Body.RoadContactPenetration, m_Trailer.RoadContactPenetration));
            }

            Assert.That(landing, NUnit.Framework.Is.InRange(20, height.Length - 1), "initial ballistic drop");
            int bottom = landing;
            for (int i = landing; i <= Math.Min(landing + 150, height.Length - 1); i++)
                if (height[i] < height[bottom]) bottom = i;
            double apex = height[bottom], settled = height[height.Length - 1];
            for (int i = bottom; i <= Math.Min(bottom + 150, height.Length - 1); i++)
                apex = Math.Max(apex, height[i]);
            double rebound = (apex - settled) / (height[0] - settled);
            Debug.Log(FormattableString.Invariant($"[B-077] drop 0.5 m, 40 t: rebound={rebound:P1}, relaunch={relaunchSteps * Dt:F2} s, kingpin error={maxError * 1000:F2} mm"));
            Assert.Greater(height[0], settled, "landing ends below the initial height");
            Assert.LessOrEqual(rebound, 0.45, "ADR 0228 energy returned at the first rebound");
            Assert.LessOrEqual(relaunchSteps, 10, "ADR 0228 relaunch at most 0.10 s");
            Assert.LessOrEqual(maxPenetration, 0.05, "ADR 0165 body penetration");
            Assert.LessOrEqual(maxError, 0.015, "ADR 0228 kingpin error for the drop");
        }

        [Test]
        public void TrailerSideContact_PropagatesWrench_AndClearsOnTeleport()
        {
            Flat();
            SpawnParkedTrailer(new Vector3(0, 0, -20), CargoPreset.Gross40t, 3f);
            m_Trailer.SetPose(O + new Vector3(0, 1.24f, -20), Quaternion.Euler(0, 0, 90));
            Physics.SyncTransforms();
            Step(1);
            Vec3 force = m_Trailer.RoadContactForce, torque = m_Trailer.RoadContactTorque;
            Assert.Greater(force.y, 0, "side contact supports the trailer");
            Assert.Greater(torque.Magnitude, 0, "side contact acts off-centre");
            Step(1);
            Assert.AreEqual(force, m_Body.Combination.ExternalTrailerForce);
            Assert.AreEqual(torque, m_Body.Combination.ExternalTrailerTorque);

            m_Trailer.SetPose(O + new Vector3(0, 5, -20), Quaternion.identity);
            Physics.SyncTransforms();
            Step(1);
            Assert.AreEqual(Vec3.Zero, m_Body.Combination.ExternalTrailerForce);
            Assert.AreEqual(Vec3.Zero, m_Body.Combination.ExternalTrailerTorque);
        }

        [Test]
        public void VerticalFaceOfTaggedKerb_RemainsSolidForBody()
        {
            Flat();
            Box("Barrier", new Vector3(0, 2.5f, 8), new Vector3(8, 5, 0.5f), Quaternion.identity);
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Gross40t, false);
            m_Body.SetMoving(5f, 0);
            Step(110);

            // The nose hits well before the tractor origin can reach the barrier.
            Assert.Less(m_Body.Body.position.z, 7.5f - (float)m_Body.Model.Def.axles[0].positionZ);
        }

        /// <summary>Adapter reproduction of jackknife_fold_120_reverse_comb@laden40 (ADR 0228).</summary>
        [Test]
        public void Jackknife_Reverse40t_ReachesCabContact()
        {
            Flat();
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Gross40t, false, 30f);
            Assert.IsTrue(m_Body.IsCollisionIgnored(m_Trailer), "PhysX must not duplicate the core body contact");

            var csv = new StringBuilder("t,articulation_deg,coupling_force_kn,coupling_pen_m,fifth_wheel_err_mm,delta_v_step_ms\n");
            double maxArt = 0, maxPen = 0, maxErr = 0, maxDv = 0;
            int contactSteps = 0;
            for (int i = 0; i < 1400; i++)
            {
                bool reversing = i >= 100 && i < 900;
                SetInput(reversing ? 0.3f : 0f, reversing ? 0f : 1f, i >= 100 ? 1f : 0f, GearSelector.Reverse);
                var previous = m_Body.Body.linearVelocity;
                Step(1);
                double dv = (m_Body.Body.linearVelocity - previous).magnitude;
                double force = Fw.ContactForceOnTrailer.Magnitude;
                if (force > 0) contactSteps++;
                maxArt = Math.Max(maxArt, Math.Abs(ArticulationDeg));
                maxPen = Math.Max(maxPen, Fw.ContactPenetration);
                maxErr = Math.Max(maxErr, Fw.PositionError);
                maxDv = Math.Max(maxDv, dv);
                csv.AppendFormat(CultureInfo.InvariantCulture, "{0:F2},{1:F4},{2:F4},{3:F5},{4:F4},{5:F5}\n",
                    m_Body.Model.Time, ArticulationDeg, force / 1000, Fw.ContactPenetration, Fw.PositionError * 1000, dv);
            }

            string dir = Environment.GetEnvironmentVariable("KAMION_PHYSICS_TEST_OUTPUT") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "artifacts", "physics", "unity-kerb"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "jackknife_fold_120_reverse_laden40.csv"), csv.ToString());
            double firstContact = CouplingContact.FirstContactArticulationDeg(m_Body.Model.Def, m_Trailer.Model.Def);
            Assert.GreaterOrEqual(contactSteps * Dt, 1, "sustained cab contact");
            Assert.That(maxArt, NUnit.Framework.Is.InRange(firstContact, firstContact + 2.5), "geometric folding limit");
            Assert.LessOrEqual(maxPen, 0.07, "body overlap");
            Assert.LessOrEqual(maxErr, 0.005, "kingpin error");
            Assert.LessOrEqual(maxDv, 0.35, "velocity change per step");
        }

        /// <summary>Reversing with the trailer: straight (stays straight), then steering (articulation grows smoothly),
        /// then counter-steering (it comes back); never past the soft 90° stop, no jumps, kingpin error stays small.</summary>
        [Test]
        public void Reversing_ArticulationStaysSane()
        {
            Flat();
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Empty, false);
            double maxStraight = 0, maxArt = 0, maxStep = 0, maxErr = 0, prev = 0, peakAfterSteer = 0, endArt = 0;
            float maxSpeed = 0f;
            for (int i = 0; i < 3600; i++)
            {
                float t = i * Dt;
                float steer = t < 12f ? 0f : t < 20f ? 0.25f : -0.5f;
                double e = -5.0 - ForwardKmh; // target 5 km/h backwards
                SetInput(Mathf.Clamp01((float)-e * 0.08f), e > 1.5 ? Mathf.Clamp01((float)e * 0.1f) : 0f, steer, GearSelector.Reverse);
                Step(1);
                double a = ArticulationDeg;
                if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(a - prev));
                prev = a;
                if (t < 12f) maxStraight = Math.Max(maxStraight, Math.Abs(a));
                if (t >= 12f && t < 20f) peakAfterSteer = Math.Max(peakAfterSteer, Math.Abs(a));
                maxArt = Math.Max(maxArt, Math.Abs(a));
                maxErr = Math.Max(maxErr, Fw.PositionError);
                maxSpeed = Mathf.Max(maxSpeed, m_Body.Body.linearVelocity.magnitude, m_Trailer.Body.linearVelocity.magnitude);
                endArt = a;
            }
            Debug.Log($"[TEST] reversing: straight max {maxStraight:F2}°, after steering {peakAfterSteer:F1}°, after counter-steer end {endArt:F1}°, " +
                      $"overall max {maxArt:F1}°, max change per step {maxStep:F3}°, max kingpin error {maxErr * 1000:F2} mm, max speed {maxSpeed:F2} m/s");
            Assert.Less(maxStraight, 2.0, "straight reversing stays straight");
            Assert.Greater(peakAfterSteer, 5.0, "steering while reversing folds the trailer");
            Assert.Less(Math.Abs(endArt), peakAfterSteer, "counter-steering reduces the articulation");
            Assert.Less(maxArt, 95.0, "never past the soft 90° cab-contact stop");
            Assert.Less(maxStep, 1.0, "no articulation jumps (< 1° per 10 ms step)");
            Assert.Less(maxErr, 0.005, "kingpin error < 5 mm");
            Assert.Less(maxSpeed, 3.0f, "no runaway speeds");
        }

        /// <summary>Runner downhill_7pct_typeIIA@laden40 (R13 Type-II(A)): 40 t down 7 % with brake cruise at 30 km/h —
        /// engine brake + retarder hold the speed, the service brake stays off.</summary>
        [Test]
        public void Descent_7pct_40t_BrakeCruise30_NoServiceBrake()
        {
            var slope = Slope(0.07f, 760f);
            var downhill = slope * Quaternion.Euler(0f, 180f, 0f);
            SpawnCoupled(slope * new Vector3(0, 0, 300f), downhill, CargoPreset.Gross40t, false);
            m_Body.SetMoving(30f / 3.6f, 0);
            Physics.SyncTransforms();
            double sum = 0, vMin = 1e9, vMax = 0, maxService = 0, maxRet = 0; int n = 0;
            for (int i = 0; i < 5000; i++)
            {
                var inp = m_Body.Input;
                inp.Throttle = 0; inp.Brake = 0; inp.Steer = 0; inp.Selector = GearSelector.Drive; inp.ParkingBrake = false;
                inp.BrakeCruiseKmh = 30; inp.RetarderLever = 0;
                m_Body.Input = inp;
                Step(1);
                if (i * Dt >= 15f)
                {
                    double v = ForwardKmh; sum += v; n++;
                    vMin = Math.Min(vMin, v); vMax = Math.Max(vMax, v);
                    maxService = Math.Max(maxService, m_Body.Model.BrakeDemand);
                    maxRet = Math.Max(maxRet, m_Body.Model.Retarder.Torque);
                }
            }
            double mean = sum / n;
            Debug.Log($"[TEST] descent 7 % 40 t brake cruise 30: mean {mean:F2} km/h (runner 30.0), range {vMin:F2}..{vMax:F2}, max service demand {maxService:F3}, " +
                      $"max retarder {maxRet:F0} N m, engine brake {m_Body.Model.Engine.EngineBrakeTorque:F0} N m, gear {m_Body.Model.Amt.Gear}, rpm {m_Body.Model.Engine.Rpm:F0}");
            Assert.That(mean, Is.InRange(25.0, 35.0), "mean speed 25-35 km/h (runner check)");
            Assert.Less(maxService, 0.02, "no service brake (endurance brakes only)");
        }

        [Test]
        public void Combination_FixedStep_ZeroGcAllocation()
        {
            Flat();
            SpawnCoupled(Vector3.zero, Quaternion.identity, CargoPreset.Gross40t, false);
            Step(300, () => SetInput(0.7f, 0, 0.15f, GearSelector.Drive));
            var body = m_Body;
            var vis = m_Body.GetComponent<VehicleVisuals>();
            var tvis = m_Trailer.GetComponent<TrailerVisuals>();
            SetInput(0.6f, 0, 0.25f, GearSelector.Drive);

            object sink = null;
            Assert.That(() => { sink = new byte[64]; }, Is.AllocatingGCMemory(), "control: the constraint must see a 64 B allocation");
            GC.KeepAlive(sink);

            TestDelegate steps = () =>
            {
                for (int i = 0; i < 2000; i++)
                {
                    body.Tick(Dt);
                    Physics.Simulate(Dt);
                    vis.Capture(Dt);
                    tvis.Capture(Dt);
                }
            };
            Assert.That(steps, Is.Not.AllocatingGCMemory(), "2000 combination steps (both bodies, fifth wheel, PhysX, visuals) must not allocate");
            Debug.Log($"[TEST] GC combination: 2000 steps allocated nothing; mean step {body.AverageStepMicros:F1} µs (solver + adapter, desktop editor), speed {body.SpeedKmh:F1} km/h, articulation {ArticulationDeg:F2}°");
        }
    }
}
