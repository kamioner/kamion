using System.Collections.Generic;
using Game.Core;
using Game.Vehicle.Physics;
using UnityEngine;

namespace Game.Vehicle.Runtime
{
    /// <summary>
    /// <see cref="IGroundQuery"/> backed by <see cref="UnityEngine.Physics.Raycast(Vector3, Vector3, out RaycastHit, float, int, QueryTriggerInteraction)"/>.
    /// The vehicle's own colliders live on the "Vehicle" layer, which the mask excludes. Surface coefficients come
    /// from a <see cref="GroundSurface"/> on the hit collider (cached per collider). Allocation-free after the cache
    /// has seen each collider once.
    /// </summary>
    public sealed class UnityGroundQuery : IGroundQuery
    {
        public const string VehicleLayerName = "Vehicle";

        static readonly double k_WetAsphaltFriction = SurfaceTable.Get(SurfaceKind.WetAsphalt).Friction;
        readonly int m_Mask;
        Dictionary<Collider, RainTransition> m_LocalRain;

        /// <summary>
        /// Override weather on one dry asphalt collider for this query. The caller advances
        /// the transition once per simulation step, independently of wheel count. Pass null to detach.
        /// </summary>
        public void SetLocalRain(Collider collider, RainTransition rain)
        {
            if (rain == null)
                m_LocalRain?.Remove(collider);
            else
                (m_LocalRain ??= new Dictionary<Collider, RainTransition>())[collider] = rain;
        }
        const int CacheCapacity = 64; // WORKING_VALUE: reuse the original preallocation.
        readonly Dictionary<Collider, (SurfaceProps Props, bool DryAsphalt)> m_Cache = new(CacheCapacity);

        /// <summary>Number of raycasts issued since construction (telemetry / profiling).</summary>
        public long RaycastCount { get; private set; }

        public UnityGroundQuery(int vehicleLayer)
        {
            int mask = UnityEngine.Physics.DefaultRaycastLayers;
            if (vehicleLayer >= 0) mask &= ~(1 << vehicleLayer);
            m_Mask = mask;
        }

        /// <summary>Layer used for vehicle colliders: "Vehicle" if defined, otherwise the built-in Ignore Raycast layer.</summary>
        public static int ResolveVehicleLayer()
        {
            int l = LayerMask.NameToLayer(VehicleLayerName);
            return l >= 0 ? l : 2; // 2 = Ignore Raycast (excluded from DefaultRaycastLayers anyway)
        }

        public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
        {
            RaycastCount++;
            if (!UnityEngine.Physics.Raycast(origin.ToUnity(), direction.ToUnity(), out RaycastHit rh, (float)maxDistance, m_Mask, QueryTriggerInteraction.Ignore))
            {
                hit = default;
                return false;
            }
            var collider = rh.collider;
            var (s, dryAsphalt) = Lookup(collider);
            hit.Point = rh.point.ToCore();
            hit.Normal = rh.normal.ToCore();
            hit.Distance = rh.distance;
            // Weather can change between hits on the same cached collider.
            hit.FrictionScale = s.Friction;
            if (dryAsphalt)
            {
                float wetness = m_LocalRain != null && m_LocalRain.TryGetValue(collider, out var rain)
                    ? rain.Wetness : RoadWetness.Value;
                hit.FrictionScale += (k_WetAsphaltFriction - s.Friction) * wetness;
            }
            hit.RollingResistanceScale = s.RollingResistance;
            hit.SurfaceId = s.Id;
            return true;
        }

        (SurfaceProps Props, bool DryAsphalt) Lookup(Collider c)
        {
            if (m_Cache.TryGetValue(c, out var s)) return s;
            bool tagged = c.TryGetComponent(out GroundSurface gs);
            var kind = tagged ? gs.kind : SurfaceKind.DryAsphalt;
            s = (SurfaceTable.Get(kind), kind == SurfaceKind.DryAsphalt);
            // Streamed tiles can disappear without a callback to this query.
            if (m_Cache.Count >= CacheCapacity) m_Cache.Clear();
            m_Cache[c] = s;
            return s;
        }

        public void ClearCache() => m_Cache.Clear();
    }
}
