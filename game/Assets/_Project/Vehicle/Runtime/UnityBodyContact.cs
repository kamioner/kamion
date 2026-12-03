using System.Collections.Concurrent;
using System.Collections.Generic;
using Game.Vehicle.Physics;
using Unity.Collections;
using UnityEngine;
using PhysicsWorld = UnityEngine.Physics;

namespace Game.Vehicle.Runtime
{
    /// <summary>Runs ADR 0165 on tagged, static road surfaces. PhysX handles the remaining body contacts.</summary>
    sealed class UnityBodyContact : IGroundQuery
    {
        // WORKING_VALUE: road normals up to 60° from vertical qualify. Faces of curbs and walls stay solid.
        const float MinRoadNormalY = 0.5f;
        static readonly ConcurrentDictionary<int, Shape> s_Shapes = new ConcurrentDictionary<int, Shape>();
        static readonly int s_WheelOnlyLayer = LayerMask.NameToLayer("WorldKerb");

        readonly Rigidbody m_Body;
        readonly CompliantBodyContact m_Solver;
        readonly Shape[] m_Shapes;
        readonly int[] m_RoadIds;
        readonly int m_Mask;
        int m_Corner;

        public Vec3 Force { get; private set; }
        public Vec3 Torque { get; private set; }
        public double Penetration { get; private set; }

        sealed class Shape
        {
            public BoxCollider Collider;
            public UnityBodyContact Owner;
            public int Id, FirstCorner;
            public bool WasModifiable;
        }

        static UnityBodyContact() => PhysicsWorld.ContactModifyEvent += ModifyContacts;

        public UnityBodyContact(Rigidbody body, BodyBoxDefinition[] boxes)
        {
            m_Body = body;
            m_Mask = PhysicsWorld.DefaultRaycastLayers & ~(1 << UnityGroundQuery.ResolveVehicleLayer());
            // WorldKerb is a wheel-only layer (ProjectSetup).
            if (s_WheelOnlyLayer >= 0) m_Mask &= ~(1 << s_WheelOnlyLayer);

            var definitions = new List<BodyBoxDefinition>();
            var shapes = new List<Shape>();
            if (boxes != null)
            {
                var colliders = body.GetComponentsInChildren<BoxCollider>(true);
                foreach (var box in boxes)
                {
                    if (!box.ground) continue;
                    foreach (var collider in colliders)
                    {
                        if (collider.attachedRigidbody != body || collider.isTrigger || collider.name != box.name) continue;
                        var shape = new Shape
                        {
                            Collider = collider, Owner = this, Id = collider.GetInstanceID(),
                            FirstCorner = definitions.Count * CompliantBodyContact.CornersPerBox, WasModifiable = collider.hasModifiableContacts,
                        };
                        if (!s_Shapes.TryAdd(shape.Id, shape)) continue;
                        collider.hasModifiableContacts = true;
                        shapes.Add(shape);
                        definitions.Add(box);
                        break;
                    }
                }
            }

            m_Shapes = shapes.ToArray();
            m_Solver = new CompliantBodyContact(definitions.ToArray());
            m_RoadIds = new int[m_Solver.CornerCount];
        }

        public void Clear()
        {
            System.Array.Clear(m_RoadIds, 0, m_RoadIds.Length);
            Force = Vec3.Zero;
            Torque = Vec3.Zero;
            Penetration = 0;
        }

        public void Dispose()
        {
            Clear();
            foreach (var shape in m_Shapes)
            {
                s_Shapes.TryRemove(shape.Id, out _);
                if (shape.Collider != null) shape.Collider.hasModifiableContacts = shape.WasModifiable;
            }
        }

        public void Apply(float dt, in ChassisState state, MassProperties mass, Vec3 force, Vec3 torque)
        {
            Clear();
            if (m_Body.isKinematic || m_Shapes.Length == 0) return;
            m_Corner = 0;
            Mat3 inverse = mass.Inertia.Inverse();
            if (!m_Solver.FindContacts(state, mass.Mass, inverse, dt, this)) return;
            Vec3 gravity = m_Body.useGravity ? PhysicsWorld.gravity.ToCore() : Vec3.Zero;
            Vec3 v = state.LinearVelocity + (force / mass.Mass + gravity) * dt;
            var q = state.Rotation;
            Vec3 w = state.AngularVelocity + q * (inverse * q.InverseRotate(torque)) * dt;
            m_Solver.Solve(dt, v, w);
            Force = m_Solver.Force;
            Torque = m_Solver.Torque;
            Penetration = m_Solver.MaxPenetration;
            if (Force.SqrMagnitude != 0) m_Body.AddForce(Force.ToUnity(), ForceMode.Force);
            if (Torque.SqrMagnitude != 0) m_Body.AddTorque(Torque.ToUnity(), ForceMode.Force);
        }

        bool IGroundQuery.Raycast(Vec3 origin, Vec3 direction, double distance, out GroundHit hit)
        {
            // The solver makes exactly one query for each ordered box corner.
            int corner = m_Corner++;
            var chassis = m_Shapes[corner / CompliantBodyContact.CornersPerBox].Collider;
            hit = default;
            if (chassis == null || !chassis.enabled || !chassis.gameObject.activeInHierarchy ||
                !PhysicsWorld.Raycast(origin.ToUnity(), direction.ToUnity(), out var road, (float)distance, m_Mask,
                    QueryTriggerInteraction.Ignore) || road.normal.y < MinRoadNormalY)
                return false;

            var collider = road.collider;
            if (collider.attachedRigidbody != null || !collider.TryGetComponent<GroundSurface>(out _) ||
                PhysicsWorld.GetIgnoreLayerCollision(chassis.gameObject.layer, collider.gameObject.layer) ||
                PhysicsWorld.GetIgnoreCollision(chassis, collider))
                return false;

            m_RoadIds[corner] = collider.GetInstanceID();
            hit.Point = road.point.ToCore();
            hit.Normal = road.normal.ToCore();
            hit.Distance = road.distance;
            return true;
        }

        static void ModifyContacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
        {
            // This callback runs on physics workers. Read only the ids sampled before the simulation.
            foreach (var pair in pairs)
            {
                // PhysX normals act on the first shape. Orient them toward the chassis.
                bool chassisFirst = HasSupport(pair.colliderInstanceID, pair.otherColliderInstanceID, out var owner);
                if (!chassisFirst && !HasSupport(pair.otherColliderInstanceID, pair.colliderInstanceID, out owner)) continue;
                float normalSign = chassisFirst ? 1f : -1f;
                for (int i = 0; i < pair.contactCount; i++)
                    if (normalSign * pair.GetNormal(i).y >= MinRoadNormalY && pair.GetSeparation(i) >= -owner.m_Solver.CastAbove)
                        pair.IgnoreContact(i);
            }
        }

        static bool HasSupport(int chassisId, int roadId, out UnityBodyContact owner)
        {
            owner = null;
            if (!s_Shapes.TryGetValue(chassisId, out var shape)) return false;
            for (int i = shape.FirstCorner; i < shape.FirstCorner + CompliantBodyContact.CornersPerBox; i++)
            {
                if (shape.Owner.m_RoadIds[i] != roadId) continue;
                owner = shape.Owner;
                return true;
            }
            return false;
        }
    }
}
