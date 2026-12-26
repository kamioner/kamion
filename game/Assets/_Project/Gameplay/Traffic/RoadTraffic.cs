using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.UI.Navigation;
using TruckSim.Audio;
using Game.UI.Settings;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using UnityEngine;
using UnityEngine.SceneManagement;
using Phase = Game.Gameplay.Traffic.RoadTrafficSim.Phase;

namespace Game.Gameplay.Traffic
{
    /// <summary>
    /// Street traffic in the streamed world (D103, docs/studio/swiat.md): the scene side of <see cref="RoadTrafficSim"/>.
    /// The simulation works in EPSG:2180, so tile seams and origin shifts need no handling: every fixed step the pose is
    /// converted with the streamer's current anchor. Cars are pooled kinematic bodies; a car the player hits becomes an
    /// ordinary dynamic body until it is cleared away. Models: the parked cars of the resident tiles (own work,
    /// docs/LICENSES.md world-street-props). No car model in the resident tiles = no traffic there.
    /// Launch arguments: traffic=0 off, traffic=1 on, traffic=2..32 cars at once; traffic_log=1 = a status line every 5 s.
    /// </summary>
    public sealed class RoadTraffic : MonoBehaviour, RoadTrafficSim.IWorld
    {
        const float MassKg = 1400f;                              // WORKING_VALUE like all numbers below
        const float ProbeStepM = 8f, ProbeUpM = 2.5f, ProbeDownM = 5f, TiltRate = 8f;
        const float Lod1M = 28f, Lod2M = 110f;
        const string ModelPrefix = "car_";

        sealed class Model
        {
            public string Name;
            public WorldInstanceSet.Prototype Source;
            public Mesh[] Lods;
            public Material[][] Materials;
            public readonly TrafficLamps.Slots[] Lamps = new TrafficLamps.Slots[3];
        }

        sealed class View
        {
            public GameObject Root;
            public Rigidbody Body;
            public MeshFilter[] Filters; public MeshRenderer[] Renderers;
            public int Generation, Lod = -1, Misses;
            public Model Model;
            public RoadTrafficPresentation Effects;
            public AudioSource Roll;
            public bool Audible;
            public bool Shown, Loose;
            public float Y; public Vector3 Up;
        }

        VehicleBody m_Vehicle;
        TrafficLamps m_Lamps;
        TruckAudioController m_Audio;
        RoadTrafficConfig m_Config;
        NavTripsData m_Trips;
        RoadTrafficSim m_Sim;
        RoadTrafficPlan m_Plan;
        readonly List<RoadTrafficSection> m_Built = new List<RoadTrafficSection>();
        int m_Route;
        float m_CheckS, m_LogS;
        double m_PlanMs;
        View[] m_Views;
        readonly List<Model> m_Models = new List<Model>();
        readonly List<Model> m_Previous = new List<Model>();
        int m_ModelVersion = -1, m_Mask;
        Camera m_Camera;
        bool m_Forced, m_Log, m_Failed;
        Vector3 m_TractorCentre, m_TractorHalf, m_TrailerCentre, m_TrailerHalf;
        TrailerBody m_MeasuredTrailer;

        public RoadTrafficSim Sim => m_Sim;

        /// <summary>Adds traffic to a world session. Null when switched off by argument or without a delivery corridor.</summary>
        public static RoadTraffic Install(GameObject host, VehicleBody vehicle, string argument, string logArgument)
        {
            if (host == null || vehicle == null || argument == "0") return null;
            var asset = Resources.Load<TextAsset>(RoadTrafficConfig.ResourcePath);
            var trips = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            if (asset == null || trips == null) return null;
            var config = JsonUtility.FromJson<RoadTrafficConfig>(asset.text);
            if (int.TryParse(argument, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cars) && cars > 1) config.maxCars = Mathf.Min(cars, 32);
            if (!config.Valid) { Debug.LogError("[TRAFFIC] road_traffic.authored.json is not valid - no traffic"); return null; }
            if (config.maxCars == 0 || config.routes.Length == 0) return null;
            if (!host.TryGetComponent(out RoadTraffic t)) t = host.AddComponent<RoadTraffic>();
            t.m_Vehicle = vehicle; t.m_Config = config; t.m_Forced = cars >= 1; t.m_Log = logArgument == "1";
            t.m_Trips = JsonUtility.FromJson<NavTripsData>(trips.text);
            t.m_Mask = Physics.DefaultRaycastLayers & ~(1 << UnityGroundQuery.ResolveVehicleLayer());
            Measure(vehicle.transform, out t.m_TractorCentre, out t.m_TractorHalf);
            return t;
        }

        bool Wanted => m_Forced || PcSettingsRuntime.Current.traffic;

        // ------------------------------------------------------------------ preparation (once, one tile per frame)

        void Update()
        {
            var streamer = WorldStreamer.Active;
            if (streamer == null || streamer.Graph == null || m_Vehicle == null || m_Failed) return;
            if (m_Sim == null) { if (Wanted) Prepare(streamer); return; }
            RefreshModels(streamer);

            if (m_Log && (m_LogS -= Time.deltaTime) <= 0f) { m_LogS = 5f; Log(); }
        }

        void LateUpdate()
        {
            if (m_Views == null) return;
            m_Lamps.Begin(m_Audio ? m_Audio.rainfall : 0f);
            for (int i = 0; i < m_Views.Length; i++)
            {
                var view = m_Views[i];
                if (!view.Shown || view.Model == null) continue;
                PassBy(view, m_Sim[i]);
                float distance = SelectLod(view);
                m_Lamps.Render(view.Model.Lamps[view.Lod], view.Model.Lods[view.Lod], view.Root.transform,
                    view.Effects.Braking, distance);
            }
            m_Lamps.Publish();
        }

        void OnDisable()
        {
            m_Lamps?.Clear();
            if (m_Views != null)
                for (int i = 0; i < m_Views.Length; i++) StopSound(m_Views[i]);
        }

        static void StopSound(View view)
        {
            if (view == null || !view.Audible) return;
            if (view.Roll) view.Roll.Stop();
            view.Audible = false;
        }

        void PassBy(View view, RoadTrafficSim.Car car)
        {
            if (!view.Roll || view.Loose || !m_Vehicle || !m_Vehicle.Body)
            {
                StopSound(view);
                return;
            }

            var delta = view.Root.transform.position - m_Vehicle.transform.position;
            if (delta.sqrMagnitude >= 60f * 60f) { StopSound(view); return; }
            var relative = view.Root.transform.forward * car.Speed - m_Vehicle.Body.linearVelocity;
            float distance = delta.magnitude;
            float closing = -Vector3.Dot(relative, delta) / Mathf.Max(1f, distance);
            float gain = RoadTrafficPresentation.PassBy(distance, car.Speed, relative.magnitude, closing,
                m_Audio ? m_Audio.InteriorBlend : 1f, out float pitch) * AudioMixLevels.Ambient * AudioMixLevels.DuckGain;
            if (gain <= 0f) { StopSound(view); return; }
            view.Roll.pitch = pitch;
            view.Roll.volume = gain;
            if (!view.Audible)
            {
                view.Roll.Play();
                view.Audible = true;
            }
        }

        void Prepare(WorldStreamer streamer)
        {
            if (m_Plan == null)
            {
                if (m_Route == 0 && (m_CheckS -= Time.deltaTime) > 0f) return;
                m_CheckS = 1f;
                if (m_Route == 0 && !OnCorridor(streamer)) return;
                m_Plan = new RoadTrafficPlan(m_Trips.Find(m_Config.routes[m_Route].trip), streamer.Graph);
            }
            double t0 = Time.realtimeSinceStartupAsDouble;
            bool done = m_Plan.Step();
            if (done)
            {
                if (m_Plan.Ok) m_Plan.Build(m_Config, m_Config.routes[m_Route], m_Built);
                else Debug.LogWarning("[TRAFFIC] route " + m_Config.routes[m_Route].trip + " skipped: " + m_Plan.Problem);
                m_Plan = null; m_Route++;
            }
            m_PlanMs += (Time.realtimeSinceStartupAsDouble - t0) * 1000.0;
            if (m_Route < m_Config.routes.Length) return;
            if (m_Built.Count == 0) { m_Failed = true; Debug.LogWarning("[TRAFFIC] no straight without junctions - no traffic"); return; }
            m_Sim = new RoadTrafficSim(m_Built.ToArray(), m_Config, (uint)System.Environment.TickCount, this);
            CreatePool();
            float metres = 0f;
            foreach (var s in m_Built) metres += s.Length;
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[TRAFFIC] ready: {0} sections, {1:F0} m, max {2} cars, planned in {3:F0} ms", m_Built.Count, metres, m_Config.maxCars, m_PlanMs));
        }

        bool OnCorridor(WorldStreamer streamer)
        {
            Vector3 p = m_Vehicle.transform.position;
            int tile = streamer.Graph.TileAt(streamer.AnchorX + p.x, streamer.AnchorY + p.z);
            if (tile < 0) return false;
            foreach (var route in m_Config.routes)
            {
                var trip = m_Trips.Find(route.trip);
                if (trip != null && System.Array.IndexOf(trip.tiles, streamer.Graph.Tiles[tile].id) >= 0) return true;
            }
            return false;
        }

        void CreatePool()
        {
            m_Lamps = new TrafficLamps();
            TryGetComponent(out m_Audio);
            var library = VehicleAudioLibrary.LoadDefault();
            var clip = library ? (library.roadRollLoop ? library.roadRollLoop : library.windLoop) : null;
            var pool = new GameObject("RoadTraffic");            // a scene root: the streamer moves it with every origin shift
            SceneManager.MoveGameObjectToScene(pool, gameObject.scene);
            int layer = UnityGroundQuery.ResolveVehicleLayer();  // wheels and ground rays ignore it, bodies collide
            m_Views = new View[m_Sim.Capacity];
            for (int i = 0; i < m_Views.Length; i++)
            {
                var root = new GameObject("TrafficCar" + i) { layer = layer };
                root.SetActive(false);
                root.transform.SetParent(pool.transform, false);
                var body = root.AddComponent<Rigidbody>();
                body.isKinematic = true; body.mass = MassKg; body.interpolation = RigidbodyInterpolation.Interpolate;
                body.linearDamping = 0.2f; body.angularDamping = 0.8f;
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.74f, 0f);
                box.size = new Vector3(2f * RoadTrafficSim.CarHalfWidth, 1.4f, 2f * RoadTrafficSim.CarHalfLength);
                var view = new View { Root = root, Body = body, Filters = new MeshFilter[3], Renderers = new MeshRenderer[3], Up = Vector3.up };
                if (clip)
                {
                    var roll = view.Roll = root.AddComponent<AudioSource>();
                    roll.clip = clip;
                    roll.playOnAwake = false;
                    roll.loop = true;
                    roll.spatialBlend = 1f;
                    roll.dopplerLevel = 0f; // computed from velocity, independent of the camera and tile shifts
                    roll.rolloffMode = AudioRolloffMode.Linear;
                    roll.minDistance = 10f;
                    roll.maxDistance = 75f;
                    roll.priority = 160;
                    roll.volume = 0f;
                }
                for (int l = 0; l < 3; l++)
                {
                    var child = new GameObject("LOD" + l) { layer = layer };
                    child.transform.SetParent(root.transform, false);
                    view.Filters[l] = child.AddComponent<MeshFilter>();
                    view.Renderers[l] = child.AddComponent<MeshRenderer>();
                    view.Renderers[l].shadowCastingMode = l < 2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    view.Renderers[l].enabled = false;
                }
                m_Views[i] = view;
            }
        }

        void OnDestroy()
        {
            m_Lamps?.Dispose();
            if (m_Views != null && m_Views.Length > 0 && m_Views[0].Root != null) Destroy(m_Views[0].Root.transform.parent.gameObject);
        }

        // ------------------------------------------------------------------ models: parked cars of the resident tiles

        // Only rebuild when a tile actually becomes available or leaves the resident set.
        void RefreshModels(WorldStreamer streamer)
        {
            if (m_ModelVersion == streamer.InstancesRevision) return;
            m_ModelVersion = streamer.InstancesRevision;
            m_Previous.AddRange(m_Models);
            m_Models.Clear();
            for (int tile = 0; tile < streamer.Graph.Count; tile++)
            {
                var set = streamer.InstancesAt(tile);
                if (set == null) continue;
                foreach (var p in set.prototypes)
                {
                    if (!p.name.StartsWith(ModelPrefix, System.StringComparison.Ordinal) || p.lods.Length == 0 || Find(p.name) != null) continue;
                    Model existing = null;
                    foreach (var old in m_Previous)
                        if (ReferenceEquals(old.Source, p)) { existing = old; break; }
                    if (existing != null) { m_Models.Add(existing); continue; }
                    var model = new Model { Name = p.name, Source = p, Lods = new Mesh[3], Materials = new Material[3][] };
                    bool complete = true;
                    for (int l = 0; l < 3 && complete; l++)
                    {
                        int source = Mathf.Min(l, p.lods.Length - 1);
                        var mesh = p.lods[source];
                        if (mesh == null || p.materialStart[source] + mesh.subMeshCount > set.materials.Length) { complete = false; break; }
                        model.Lods[l] = mesh;
                        model.Materials[l] = new Material[mesh.subMeshCount];
                        System.Array.Copy(set.materials, p.materialStart[source], model.Materials[l], 0, mesh.subMeshCount);
                        model.Lamps[l].Read(model.Materials[l]);
                    }
                    if (complete) m_Models.Add(model);
                }
            }
            m_Previous.Clear();
            for (int i = 0; i < m_Views.Length; i++)
            {
                var view = m_Views[i];
                if (view.Shown) Dress(view, Find(view.Model?.Name) ?? Pick(i));
                else if (view.Model != null && !m_Models.Contains(view.Model)) Undress(view);
            }
        }

        Model Find(string name)
        {
            for (int i = 0; i < m_Models.Count; i++) if (m_Models[i].Name == name) return m_Models[i];
            return null;
        }

        Model Pick(int slot) => m_Models.Count == 0 ? null : m_Models[(int)((uint)(m_Views[slot].Generation * 7 + slot * 5) % (uint)m_Models.Count)];

        static void Dress(View view, Model model)
        {
            if (model == null || view.Model == model) return;
            view.Model = model;
            for (int l = 0; l < 3; l++) { view.Filters[l].sharedMesh = model.Lods[l]; view.Renderers[l].sharedMaterials = model.Materials[l]; }
        }

        static void Undress(View view)
        {
            view.Model = null;
            for (int l = 0; l < 3; l++)
            {
                view.Filters[l].sharedMesh = null;
                view.Renderers[l].sharedMaterials = System.Array.Empty<Material>();
            }
        }

        float SelectLod(View view)
        {
            if (m_Camera == null || !m_Camera.isActiveAndEnabled) m_Camera = Camera.main;
            float d = m_Camera != null ? Vector3.Distance(m_Camera.transform.position, view.Root.transform.position) : 0f;
            int lod = d < Lod1M ? 0 : d < Lod2M ? 1 : 2;
            if (lod == view.Lod) return d;
            view.Lod = lod;
            for (int l = 0; l < 3; l++) view.Renderers[l].enabled = l == lod;
            return d;
        }

        // ------------------------------------------------------------------ driving loop (no allocation)

        void FixedUpdate()
        {
            var streamer = WorldStreamer.Active;
            if (m_Sim == null || streamer == null || streamer.Graph == null || m_Vehicle == null || m_Vehicle.Body == null) return;
            bool wanted = Wanted;
            if (!wanted && m_Sim.ActiveCount > 0) m_Sim.Clear();
            m_Sim.Releasing = wanted && m_Models.Count > 0;

            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < m_Views.Length; i++) if (m_Views[i].Loose) m_Sim.SetLoosePose(i, Outline(m_Views[i].Body, streamer));
            m_Sim.Step(dt, Observe(streamer));
            for (int i = 0; i < m_Views.Length; i++) Apply(i, streamer, dt);
        }

        RoadTrafficSim.View Observe(WorldStreamer streamer)
        {
            var view = new RoadTrafficSim.View { Tractor = Outline(m_Vehicle.Body, m_TractorCentre, m_TractorHalf, streamer) };
            var trailer = m_Vehicle.Trailer;
            if (trailer != null && trailer.Body != null && trailer.isActiveAndEnabled)
            {
                if (trailer != m_MeasuredTrailer) { m_MeasuredTrailer = trailer; Measure(trailer.transform, out m_TrailerCentre, out m_TrailerHalf); }
                view.HasTrailer = true;
                view.Trailer = Outline(trailer.Body, m_TrailerCentre, m_TrailerHalf, streamer);
            }
            if (m_Camera != null) { Vector3 f = m_Camera.transform.forward; view.CameraDx = f.x; view.CameraDy = f.z; }
            return view;
        }

        static RoadTrafficSim.Box Outline(Rigidbody body, Vector3 centre, Vector3 half, WorldStreamer streamer)
        {
            Quaternion q = body.rotation;
            Vector3 p = body.position + q * centre, f = q * Vector3.forward, v = body.linearVelocity;
            float len = Mathf.Max(1e-3f, Mathf.Sqrt(f.x * f.x + f.z * f.z));
            return new RoadTrafficSim.Box
            {
                X = streamer.AnchorX + p.x, Y = streamer.AnchorY + p.z, Dx = f.x / len, Dy = f.z / len,
                HalfLength = half.z, HalfWidth = half.x, Vx = v.x, Vy = v.z,
            };
        }

        static RoadTrafficSim.Box Outline(Rigidbody body, WorldStreamer streamer) => Outline(body, Vector3.zero,
            new Vector3(RoadTrafficSim.CarHalfWidth, 0f, RoadTrafficSim.CarHalfLength), streamer);

        void Apply(int i, WorldStreamer streamer, float dt)
        {
            var car = m_Sim[i]; var view = m_Views[i];
            if (car.Phase == Phase.Free) { if (view.Shown) Hide(view); return; }
            if (car.Phase == Phase.Loose)
            {
                if (view.Loose || !view.Shown) return;
                view.Loose = true;
                view.Effects = default;
                Vector3 v = view.Root.transform.forward * car.Speed;
                view.Body.isKinematic = false;
                view.Body.linearVelocity = v;
                return;
            }
            var at = new Vector3((float)(car.Pose.X - streamer.AnchorX), 0f, (float)(car.Pose.Y - streamer.AnchorY));
            var forward = new Vector3(car.Pose.Dx, 0f, car.Pose.Dy);
            bool appears = !view.Shown || view.Generation != car.Generation;
            if (appears)
            {
                if (view.Shown) Hide(view);
                if (!FindRoad(car, streamer, out view.Y)) { m_Sim.Discard(i); return; }
                view.Generation = car.Generation; view.Misses = 0; view.Up = Vector3.up;
            }
            view.Effects.StepBrake(car.Acceleration, car.Speed, dt);
            if (Physics.Raycast(new Vector3(at.x, view.Y + ProbeUpM, at.z), Vector3.down, out RaycastHit hit, ProbeUpM + ProbeDownM, m_Mask, QueryTriggerInteraction.Ignore))
            {
                view.Y = hit.point.y; view.Misses = 0;
                view.Up = appears ? hit.normal : Vector3.Slerp(view.Up, hit.normal, TiltRate * dt);
            }
            else if (++view.Misses > 25) { m_Sim.Discard(i); Hide(view); return; }   // the road is gone (tile unloading)
            at.y = view.Y;
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, view.Up), view.Up);
            if (!appears) { view.Body.MovePosition(at); view.Body.MoveRotation(rotation); return; }
            Dress(view, Pick(i));
            view.Root.transform.SetPositionAndRotation(at, rotation);
            view.Body.position = at; view.Body.rotation = rotation;
            view.Root.SetActive(true);
            view.Shown = true; view.Lod = -1;
            SelectLod(view);
        }

        void Hide(View view)
        {
            if (view.Loose)
            {
                view.Body.linearVelocity = Vector3.zero; view.Body.angularVelocity = Vector3.zero;
                view.Body.isKinematic = true; view.Loose = false;
            }
            StopSound(view);
            view.Root.SetActive(false);
            view.Shown = false;
            if (view.Model != null && !m_Models.Contains(view.Model)) Undress(view);
            view.Effects = default;
        }

        /// <summary>
        /// Height of the road under a new car. A single ray from above would find a viaduct over the road (DW678, 3.2 km before
        /// the dock), so the height is followed along the carriageway from the truck to the car in short steps.
        /// </summary>
        bool FindRoad(RoadTrafficSim.Car car, WorldStreamer streamer, out float y)
        {
            y = m_Vehicle.Body.position.y;
            if (!m_Sim.PlayerStation(car.Section, out float s)) return false;
            var section = m_Sim.Sections[car.Section];
            float distance = car.S - s, step = distance >= 0f ? ProbeStepM : -ProbeStepM;
            int count = (int)(Mathf.Abs(distance) / ProbeStepM), hint = 0;
            float up = ProbeUpM + 1.5f;                          // first probe: the other carriageway may lie a little higher
            for (int i = 0; i <= count; i++, up = ProbeUpM)
            {
                float at = i == count ? car.S : s + step * i;
                section.Point(at, car.Lateral, ref hint, out double px, out double py, out _, out _);
                var origin = new Vector3((float)(px - streamer.AnchorX), y + up, (float)(py - streamer.AnchorY));
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, up + ProbeDownM, m_Mask, QueryTriggerInteraction.Ignore)) y = hit.point.y;
                else if (i == count) return false;
            }
            return true;
        }

        bool RoadTrafficSim.IWorld.Ready(double x, double y)
        {
            var streamer = WorldStreamer.Active;
            if (streamer == null || streamer.Graph == null) return false;
            int tile = streamer.Graph.TileAt(x, y);
            return tile >= 0 && streamer.FrameOf(tile) != null;
        }

        /// <summary>Outline of a vehicle from its body boxes, in the frame of its rigid body.</summary>
        static void Measure(Transform root, out Vector3 centre, out Vector3 half)
        {
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var box in root.GetComponentsInChildren<BoxCollider>(true))
            {
                if (box.isTrigger) continue;
                for (int i = 0; i < 8; i++)
                {
                    var corner = box.center + Vector3.Scale(box.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = root.InverseTransformPoint(box.transform.TransformPoint(corner));
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            if (lo.x > hi.x) { lo = new Vector3(-1.275f, 0f, -1.2f); hi = new Vector3(1.275f, 3f, 5.2f); }
            centre = (lo + hi) * 0.5f; centre.y = 0f;
            half = (hi - lo) * 0.5f;
        }

        // Only with traffic_log=1 (allocates).
        void Log() => Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[TRAFFIC] cars={0} released={1} oncoming={2} same_way={3} contacts={4} visible_removals={5} no_road={6} models={7}",
            m_Sim.ActiveCount, m_Sim.Released, m_Sim.MetOncoming, m_Sim.MetSameWay, m_Sim.Contacts, m_Sim.VisibleRemovals, m_Sim.Discarded, m_Models.Count));
    }
}
