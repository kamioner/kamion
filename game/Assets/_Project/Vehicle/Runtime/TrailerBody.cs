using Game.Vehicle.Physics;
using UnityEngine;

namespace Game.Vehicle.Runtime
{
    /// <summary>Load cases offered in the driving lab (docs/03 Stage 2: empty / 24 t; plus the 40 t gross combination of the validation set).</summary>
    public enum CargoPreset { Empty = 0, Cargo24t = 1, Gross40t = 2 }

    public static class CargoPresets
    {
        /// <summary>
        /// Cargo for a preset, identical to the .NET runner (ScenarioRunner.CargoFor): Gross40t = 40.0 t gross
        /// combination mass (cargo = 40 000 kg − tractor − empty trailer), CoG height 0 = floor + 1 m (2 m block);
        /// Cargo24t = 24 000 kg with the same default CoG.
        /// </summary>
        public static CargoDefinition Create(CargoPreset preset, double tractorMassKg, TrailerDefinition trailer)
        {
            var c = new CargoDefinition();
            switch (preset)
            {
                case CargoPreset.Cargo24t: c.massKg = 24000; break;
                case CargoPreset.Gross40t: c.massKg = 40000 - tractorMassKg - MassProperties.Compute(trailer.massElements).Mass; break;
                default: c.massKg = 0; break;
            }
            return c;
        }

        public static string DisplayNamePl(CargoPreset p) =>
            p == CargoPreset.Cargo24t ? "24 t ładunku" : p == CargoPreset.Gross40t ? "zestaw 40 t" : "pusty";
    }

    /// <summary>
    /// Unity side of a semi-trailer (docs/PHYSICS_VALIDATION.md §2, ADR 0008 / 0009): one PhysX Rigidbody whose mass,
    /// centre of mass and inertia come from <see cref="TrailerModel.MassProps"/> (cargo included). The trailer has
    /// no FixedUpdate of its own: the tractor's <see cref="VehicleBody"/> steps the whole <see cref="CombinationModel"/>
    /// (both bodies + fifth wheel) and applies the force/torque pair to this body. There is NO PhysX joint.
    /// GameObject origin = trailer frame origin: ground below the kingpin at design ride height, +Z forward.
    /// </summary>
    [DefaultExecutionOrder(-49)]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrailerBody : MonoBehaviour
    {
        [SerializeField] VehicleDataAsset data;

        Rigidbody m_Rb;
        UnityBodyContact m_Road;

        public TrailerModel Model { get; private set; }
        public Rigidbody Body => m_Rb != null ? m_Rb : (m_Rb = GetComponent<Rigidbody>());
        public VehicleDataAsset Data => data;
        public bool Initialized => Model != null;
        public CargoDefinition Cargo { get; private set; }
        public CargoPreset Preset { get; private set; }
        public Vec3 RoadContactForce => m_Road?.Force ?? Vec3.Zero;
        public Vec3 RoadContactTorque => m_Road?.Torque ?? Vec3.Zero;
        public double RoadContactPenetration => m_Road?.Penetration ?? 0;

        internal void ClearRoadContact() => m_Road?.Clear();

        internal void ApplyRoadContact(float dt, in ChassisState state, Vec3 force, Vec3 torque) =>
            m_Road.Apply(dt, state, Model.MassProps, force, torque);

        void OnEnable() => Game.Core.FloatingOrigin.Moved += OnOriginMoved;

        void OnDisable()
        {
            Game.Core.FloatingOrigin.Moved -= OnOriginMoved;
            ClearRoadContact();
        }

        /// <summary>
        /// ADR 0235: after an origin rebase the rigidbody was already shifted by the streamer; the landing-gear anchors
        /// live in world space inside <see cref="TrailerModel"/> and must get the same offset (same pattern as
        /// <c>CameraRig.OnOriginMoved</c>).
        /// </summary>
        void OnOriginMoved(Vector3 offset) => Model?.OffsetWorldAnchors(offset.ToCore());

        void OnDestroy() => m_Road?.Dispose();

        public void SetDataForBuilder(VehicleDataAsset d) => data = d;

        void Awake()
        {
            if (data != null && Model == null) Initialize(data, CargoPreset.Empty, 0);
        }

        /// <summary>(Re)builds the trailer solver for a load case and configures the Rigidbody. Resets the trailer state.</summary>
        public void Initialize(VehicleDataAsset d, CargoPreset preset, double tractorMassKg, SolverSettings settings = null)
        {
            data = d;
            Preset = preset;
            Cargo = CargoPresets.Create(preset, tractorMassKg > 0 ? tractorMassKg : MassProperties.Compute(data.Vehicle.massElements).Mass, data.Trailer);
            Model = data.CreateTrailer(Cargo, settings);
            var rb = Body;
            m_Road?.Dispose();
            m_Road = new UnityBodyContact(rb, Model.Def.bodyBoxes);
            ApplyMassProps();
            rb.useGravity = true;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.maxAngularVelocity = 50f;
            rb.sleepThreshold = 0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        }

        /// <summary>Copies the model's mass, centre of mass and inertia (cargo included) into the Rigidbody.</summary>
        public void ApplyMassProps()
        {
            var rb = Body;
            var mp = Model.MassProps;
            rb.mass = (float)mp.Mass;
            rb.automaticCenterOfMass = false;
            rb.automaticInertiaTensor = false;
            rb.centerOfMass = mp.CenterOfMass.ToUnity();
            InertiaUtil.Diagonalize(mp.Inertia, out Vector3 principal, out Quaternion rot);
            rb.inertiaTensor = principal;
            rb.inertiaTensorRotation = rot;
        }

        /// <summary>
        /// R7 (ADR 0009 resolution): changes the load case of the existing trailer model in place - no new model, no new
        /// wheel group - and re-masses the Rigidbody. When the trailer is connected to a tractor, the combination's
        /// <see cref="CombinationModel.SetCargo"/> is used so the tractor's kingpin load follows. Call between steps.
        /// </summary>
        public void SetCargo(CargoPreset preset, double tractorMassKg, CombinationModel combination = null)
        {
            if (Model == null) { Initialize(data, preset, tractorMassKg); return; }
            Preset = preset;
            Cargo = CargoPresets.Create(preset, tractorMassKg > 0 ? tractorMassKg : MassProperties.Compute(data.Vehicle.massElements).Mass, data.Trailer);
            if (combination != null && combination.Trailer == Model) combination.SetCargo(Cargo);
            else Model.SetCargo(Cargo, false);
            ApplyMassProps();
        }

        /// <summary>Teleports the trailer (at rest) to a pose. Call <see cref="Physics.SyncTransforms"/> before raycasting.</summary>
        public void SetPose(Vector3 position, Quaternion rotation)
        {
            ClearRoadContact();
            var rb = Body;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = position;
            rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Gives the trailer (at its current pose) a forward speed and spinning wheels (scripted starts).</summary>
        public void SetMoving(float speed)
        {
            Body.linearVelocity = transform.forward * speed;
            Model.InitializeMoving(speed);
        }

        public ChassisState State
        {
            get
            {
                var rb = Body;
                return new ChassisState
                {
                    Position = rb.position.ToCore(),
                    Rotation = rb.rotation.ToCore(),
                    CenterOfMassWorld = rb.worldCenterOfMass.ToCore(),
                    LinearVelocity = rb.linearVelocity.ToCore(),
                    AngularVelocity = rb.angularVelocity.ToCore(),
                };
            }
        }
    }
}
