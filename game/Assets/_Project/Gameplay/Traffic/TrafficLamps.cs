using Game.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Gameplay.Traffic
{
    /// <summary>Light only the existing lenses. Draw over the selected LOD, without altering parked cars.
    /// Two nearest cars also light the road through the world's existing dipped-beam function.</summary>
    internal sealed class TrafficLamps
    {
        internal struct Slots
        {
            int head, tail, atlas; // 1-based, zero means missing
            public bool HasFront => head > 0 || atlas > 0;

            public void Read(Material[] materials)
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    var mat = materials[i];
                    if (!mat) continue;
                    switch (mat.name)
                    {
                        case "M_car_light_head": case "car_light_head": head = i + 1; break;
                        case "M_car_light_tail": case "car_light_tail": tail = i + 1; break;
                        case "M_vehicle_lod_details": case "vehicle_lod_details": atlas = i + 1; break;
                    }
                }
            }

            public void Draw(TrafficLamps lamps, Mesh mesh, Matrix4x4 matrix, int layer, bool braking, float fade)
            {
                float front = lamps.On ? 2.8f * fade : 0f;
                float rear = (braking ? 2.2f : lamps.On ? 0.34f : 0f) * fade;
                if (atlas > 0) lamps.Draw(mesh, matrix, layer, atlas, front, rear, true);
                else
                {
                    if (head > 0 && front > 0f) lamps.Draw(mesh, matrix, layer, head, front, 0f, false);
                    if (tail > 0 && rear > 0f) lamps.Draw(mesh, matrix, layer, tail, 0f, rear, false);
                }
            }
        }

        static readonly int Lenses = Shader.PropertyToID("_TrafficLamps");
        static readonly int Count = Shader.PropertyToID("_KamionTrafficCount");
        static readonly int Sources = Shader.PropertyToID("_KamionTrafficSources");
        static readonly int Axes = Shader.PropertyToID("_KamionTrafficAxes");
        static readonly int Ups = Shader.PropertyToID("_KamionTrafficUps");
        readonly Vector4[] sources = new Vector4[2], axes = new Vector4[2], ups = new Vector4[2];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Material material;
        int count;
        float intensity;
        public bool On { get; private set; }

        public TrafficLamps()
        {
            var shader = Resources.Load<Shader>("TrafficLamps");
            if (shader && shader.isSupported) material = new Material(shader);
        }

        public void Dispose()
        {
            Clear();
            if (material) Object.Destroy(material);
        }

        public void Clear() => Shader.SetGlobalFloat(Count, 0f);

        public void Begin(float rain)
        {
            var env = EnvironmentLighting.Instance;
            var sky = env ? env.Model : null;
            On = RoadTrafficPresentation.LightsOn(sky?.TrueSunElevationDeg ?? 45f, rain, Game.Core.RoadWetness.Value);
            intensity = 24000f * (sky?.Exposure ?? 0f) / Mathf.PI;
            count = 0;
        }

        public void Render(in Slots slots, Mesh mesh, Transform frame, bool braking, float distance)
        {
            if (!material || !mesh || (!On && !braking) || distance >= 300f) return;
            var matrix = frame.localToWorldMatrix;
            slots.Draw(this, mesh, matrix, frame.gameObject.layer, braking, Mathf.Clamp01((300f - distance) / 70f));
            if (!On || !slots.HasFront || distance >= 75f || intensity <= 0f) return;

            int i = count;
            if (count < sources.Length) count++;
            else
            {
                i = sources[0].w > sources[1].w ? 0 : 1;
                if (distance >= sources[i].w) return;
            }
            // One combined dipped pattern per car, centred between the two headlights.
            var bounds = mesh.bounds;
            Vector3 p = matrix.MultiplyPoint3x4(new Vector3(0f, bounds.max.y * 0.46f, bounds.max.z));
            Vector3 axis = frame.forward;
            sources[i] = new Vector4(p.x, p.y, p.z, distance);
            axes[i] = new Vector4(axis.x, axis.y, axis.z, intensity * Mathf.Clamp01((75f - distance) / 20f));
            ups[i] = frame.up;
        }

        public void Publish()
        {
            if (count > 0)
            {
                Shader.SetGlobalVectorArray(Sources, sources);
                Shader.SetGlobalVectorArray(Axes, axes);
                Shader.SetGlobalVectorArray(Ups, ups);
            }
            Shader.SetGlobalFloat(Count, count);
        }

        void Draw(Mesh mesh, Matrix4x4 matrix, int layer, int index, float head, float tail, bool atlas)
        {
            block.SetVector(Lenses, new Vector4(head, tail, atlas ? 1f : 0f, 0f));
            var rp = new RenderParams(material)
            {
                layer = layer, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
            };
            Graphics.RenderMesh(rp, mesh, index - 1, matrix);
        }
    }
}
