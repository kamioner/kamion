using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Cameras;
using Game.Controls;
using Game.Platform;
using Game.Rendering;
using Game.Telemetry;
using Game.UI;
using Game.UI.Driving;
using Game.UI.Layout;
using Game.UI.Settings;
using Game.UI.Skins.MainMenu;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// Composition root of the DrivingLab scene: wires input sources (autopilot, keyboard, touch wheel or gyro,
    /// touch pedals) through <see cref="DriverInputMixer"/> into <see cref="VehicleBody.Input"/>, owns the driver
    /// state (selector, manual mode, parking brake, endurance-brake stalk, brake cruise), the trailer and its
    /// coupling, the camera rig, mirrors, reversing camera, HUD, audio, telemetry recorder and diagnostics.
    /// Launch arguments: <c>autopilot</c> (circle50 | circle25 | straight080), <c>speed</c> (km/h) and <c>trailer</c>
    /// (solo | empty | 24 | 40) for scripted device runs. An autopilot run without <c>trailer</c> is solo (Stage 1 measurement).
    /// straight080 (ADR 0195): on the measurement straight, settle, full throttle 0 -&gt; speed (default 80), hold, emergency
    /// stop; the commands come from <see cref="StraightRunPilot"/> in the fixed step (same source as the .NET runner).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class DrivingLabBootstrap : MonoBehaviour
    {
        public enum SteerMode { Wheel270 = 0, Wheel900 = 1, Gyro = 2 }
        /// <summary>Spawn presets of the lab menu. Solo = tractor in the coupling bay, trailer parked behind it.</summary>
        public enum LabSpawn { Solo = 0, Empty = 1, Cargo24t = 2, Gross40t = 3 }
        const string PrefSpawn = "lab.spawn";
        /// <summary>
        /// Load at the first start / for players who never picked one (owner decision, ADR 0134, 2026-11-12): 24 t payload,
        /// ~40 t combination. "lab.spawn" is written only by an explicit choice in the spawn menu, so a stored value is kept.
        /// </summary>
        public const LabSpawn DefaultSpawn = LabSpawn.Cargo24t;

        /// <summary>Stored spawn choice (explicit menu pick) or <see cref="DefaultSpawn"/> when none is stored.</summary>
        public static LabSpawn StoredOrDefaultSpawn(bool hasStored, int stored) =>
            hasStored ? (LabSpawn)Mathf.Clamp(stored, 0, 3) : DefaultSpawn;

        public VehicleBody vehicle;
        public TrailerBody trailer;
        public Camera mainCamera;
        [Tooltip("World scenes (WorldC): spawn here instead of the lab layout; forward = heading")]
        public Transform spawnPoint;
        [Tooltip("World scenes: route for the route autopilot (launch argument autopilot=route)")]
        public Game.World.WorldRoute route;

        readonly DriverInputMixer m_Mixer = new DriverInputMixer();
        public readonly AutopilotDriverInput Autopilot = new AutopilotDriverInput();
        public readonly KeyboardDriverInput Keyboard = new KeyboardDriverInput();
        public readonly TouchSteeringWheel Wheel = new TouchSteeringWheel();
        public readonly GyroSteering Gyro = new GyroSteering();
        /// <summary>PC wheel + pedals + shifter and its force feedback (ADR 0263); null FFB backend until a native plugin exists.</summary>
        public readonly PcWheel PcWheel = new PcWheel();
        /// <summary>The simulated cab steering wheel (ADR 0058): driver target → hand-rate-limited wheel → Steering command, in the fixed step.</summary>
        public readonly SteeringColumn Column = new SteeringColumn();   // tuning loaded in Awake (Resources)
        float m_SteerTarget;
        bool m_SteerHandsOn, m_SteerBypass, m_SteerHasTarget, m_SteerDirect;
        public readonly TouchControls Touch = new TouchControls();
        /// <summary>Turn-signal stalk + flasher (self-cancelling, 1.5 Hz); drives the lamps, the cluster arrows and the relay click.</summary>
        public readonly TurnSignal Signals = new TurnSignal();
        TruckLights m_Lights;
        public readonly PathFollowerDriverInput RouteDriver = new PathFollowerDriverInput();
        /// <summary>Gate 1-2 straight run (launch argument autopilot=straight080), stepped in <see cref="FixedUpdate"/>.</summary>
        public readonly StraightRunPilot StraightPilot = new StraightRunPilot();
        public bool StraightRunActive { get; private set; }
        bool m_StraightBegin, m_StraightDoneLogged;
        public const string StraightRunMode = "straight080";

        CameraRig m_Rig;
        DrivingHud m_Hud;
        VehicleTelemetryRecorder m_Recorder;
        DiagnosticsSampler m_Sampler;
        TruckAudioController m_Audio;
        SteerMode m_SteerMode;
        LabSpawn m_Spawn = DefaultSpawn;
        GearSelector m_Selector = GearSelector.Drive;
        bool m_Manual, m_Parking = true, m_AbsFault, m_ReverseCamForced;
        int m_Lever, m_LeverMax = 5, m_CouplingEvents;
        float m_CruiseKmh;
        string m_Status = "";
        float m_StatusUntil;
        ReversingCamera m_TractorCam, m_TrailerCam, m_ActiveRevCam;
        CourseFinale m_Finale;
        RenderTextureMirror m_MirrorL, m_MirrorR, m_WideL, m_WideR;

        /// <summary>Viewport position of a main mirror's cab mount in the view camera (z &lt;= 0 = not drawable). No allocation.</summary>
        Vector3 MirrorMountViewport(RenderTextureMirror m)
        {
            if (m == null || mainCamera == null || !MirrorInsetsOn) return default;
            return mainCamera.WorldToViewportPoint(m.CabMountWorld());
        }
        bool m_AutopilotStart;
        float m_RouteS = -1f, m_RouteEndS = -1f;
        bool m_RouteDoneLogged;
        float m_StartTime;
        Transform[] m_IgnoreRoots;

        /// <summary>Player control settings (settings menu); loaded from PlayerPrefs at start, saved on every change.</summary>
        public ControlSettings Controls { get; private set; }
        ControlSettingsPanel m_SettingsPanel;
        ControlInputLogger m_InputLog;
        CameraMode m_LoggedCamMode;
        static readonly string[] k_CamModeEvents = { "camera mode=Cab", "camera mode=Chase", "camera mode=Orbit" };   // cached: no string building at runtime
        public SteerMode CurrentSteerMode => m_SteerMode;
        public LabSpawn CurrentSpawn => m_Spawn;
        public DriverInputMixer Mixer => m_Mixer;
        public int RetarderLever => m_Lever;
        public bool AbsFault => m_AbsFault;

        void Awake()
        {
            Time.fixedDeltaTime = 0.01f;     // 100 Hz (also in ProjectSettings/TimeManager.asset)
            Time.maximumDeltaTime = 0.1f;    // at most 10 physics steps per rendered frame
            if (Game.Core.Settings.FramePacing.NeedsDrivingFallback(Game.UI.Settings.PcSettingsRuntime.IsDesktopPlayer, Application.targetFrameRate))
                QualityTiers.SetTargetFrameRate(QualityTiers.SavedFrameRate > 0 ? QualityTiers.SavedFrameRate : 30);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ResolveSceneVehicles();
            if (mainCamera == null) mainCamera = Camera.main;
            if (!vehicle.Initialized) vehicle.Initialize(vehicle.Data);
            Game.Core.StartupGate.Mark("vehicle");
            m_LeverMax = 1 + Mathf.Max(0, vehicle.Model.Retarder.Def.present ? vehicle.Model.Retarder.Def.stages : 0);

            var platform = PlatformServices.Create();
            m_Sampler = FindAnyObjectByType<DiagnosticsSampler>();
            if (m_Sampler == null)
            {
                m_Sampler = gameObject.AddComponent<DiagnosticsSampler>();
                m_Sampler.Initialize(platform);
            }

            m_Mixer.Add(Autopilot);
            m_Mixer.Add(RouteDriver);
            m_Mixer.Add(Keyboard);   // the gamepad and rebindable keyboard (ADR 0264) are inserted before it by PcInputBridge
            m_Mixer.Add(PcWheel.Input);   // absolute wheel (ADR 0263): after the pad / keys (they override while used), before the always-active touch wheel
            m_Mixer.Add(Wheel);
            m_Mixer.Add(Gyro);
            m_Mixer.Add(Touch);
            Column.Feel = SteeringFeel.LoadDefault();
            Wheel.Feel = Column.Feel;
            Gyro.Feel = Column.Feel;
            Column.LockDeg = HandwheelLockDeg();
            GyroSteering.EnableSensors();
            Controls = ControlSettings.Load();
            PcWheel.Load();
            ApplyControls();
            Controls.Log("loaded");
            m_InputLog = new ControlInputLogger();

            if (!vehicle.TryGetComponent(out m_Recorder)) m_Recorder = vehicle.gameObject.AddComponent<VehicleTelemetryRecorder>();
            m_Recorder.body = vehicle;

            if (!mainCamera.TryGetComponent(out m_Rig)) m_Rig = mainCamera.gameObject.AddComponent<CameraRig>();
            m_Rig.cam = mainCamera;
            m_Rig.target = vehicle.transform;
            m_Rig.targetBody = vehicle.GetComponent<Rigidbody>();
            var visuals = vehicle.GetComponent<VehicleVisuals>();
            m_Rig.eyeAnchor = visuals != null && visuals.cabPivot != null ? visuals.cabPivot.Find("DriverEyePoint") : null;
            ApplyControls();   // the rig exists now: camera settings (look gain, FOV, head motion)
            m_LoggedCamMode = m_Rig.mode;
            m_TractorCam = vehicle.GetComponentInChildren<ReversingCamera>(true);
            m_TrailerCam = trailer != null ? trailer.GetComponentInChildren<ReversingCamera>(true) : null;
            foreach (var mir in vehicle.GetComponentsInChildren<RenderTextureMirror>(true))
                if (!mir.main)
                {
                    // class IV (wide-angle) pair for the mirror heads; side from the glass position (driver = left)
                    if (mir.Class != 4 || mir.glass == null) continue;
                    if (vehicle.transform.InverseTransformPoint(mir.glass.bounds.center).x < 0f) m_WideL = mir; else m_WideR = mir;
                }
                else if (mir.phase == 0) m_MirrorL = mir; else m_MirrorR = mir;
            // D70 / ADR 0243: the mirror windows are a control setting (schema 5, saved with the controls), not a lab pref.
            // One toggle for the HUD developer page and the PC key L (ADR 0264); the old "lab.mirrorInsets" pref is retired.
            PcInputBridge.ToggleMirrorInsets = ToggleMirrorInsets;

            // engine_audio=el|synth: engine sound set for the owner's A/B (ADR 0137); saved like the settings-panel choice.
            Game.Core.AudioPreferences.ApplyArgument(platform.GetLaunchArgument("engine_audio"));
            m_Audio = gameObject.AddComponent<TruckAudioController>();
            m_Audio.vehicle = vehicle;
            m_Audio.rig = m_Rig;
            gameObject.AddComponent<ClusterChime>().vehicle = vehicle;
            // Live 12.3" cluster, navigation and DIN screens from the solver (art truck only; review r4 C-N1).
            CabScreensInstaller.Install(vehicle);

            Game.Core.StartupGate.Mark("cab");
            m_Hud = DrivingHud.Create(mainCamera, new DrivingHudContext
            {
                Vehicle = vehicle, Wheel = Wheel, Touch = Touch, Gyro = Gyro, Rig = m_Rig, Recorder = m_Recorder,
                Sampler = m_Sampler, Mixer = m_Mixer,
                DevDiagnostics = platform.GetLaunchArgument("devhud") == "1",
                IsGyroMode = () => m_SteerMode == SteerMode.Gyro,
                ToggleSteeringMode = () => SetSteerMode((SteerMode)(((int)m_SteerMode + 1) % 3)),
                OpenSettings = OpenControlSettings,
                ResetVehicle = () => Spawn(ActiveManifestSpawn()),
                OpenMenu = OpenPause,
                StatusLine = () => Time.unscaledTime < m_StatusUntil ? m_Status : (Autopilot.Enabled || RouteDriver.Enabled || StraightRunActive ? "AUTOPILOT (pomiar)" : ""),
                Spawn = i => Spawn((LabSpawn)i, persist: true),
                CurrentSpawn = () => (int)m_Spawn,
                ToggleAbsFault = () => SetAbsFault(!m_AbsFault),
                AbsFault = () => m_AbsFault,
                RetarderLever = () => m_Lever,
                RetarderLeverMax = m_LeverMax,
                BrakeCruiseKmh = () => m_CruiseKmh,
                CouplingStatus = CouplingStatus,
                TurnSignalLever = () => Signals.Lever,
                TurnSignalLit = () => Signals.Lit,
                ReverseCameraTexture = () => m_ActiveRevCam != null && !(m_Finale && m_Finale.ShowingCard)
                    ? m_ActiveRevCam.Texture : null,
                ReverseCameraLabel = () => m_ActiveRevCam == m_TrailerCam ? "KAMERA COFANIA (naczepa)" : "KAMERA SIODŁA (za kabiną)",
                // Mirror strategy (visual review #14): in the cab view the main mirrors are shown as insets by default
                // (usable at any head angle); look-around still shows the real glass. Toggle in the lab menu.
                LeftMirrorTexture = () => MirrorInsetsOn && m_MirrorL != null ? m_MirrorL.Texture : null,
                RightMirrorTexture = () => MirrorInsetsOn && m_MirrorR != null ? m_MirrorR.Texture : null,
                // ADR 0340 addendum: the wide-angle (class IV) glass of the monitor mirror heads
                LeftWideMirrorTexture = () => MirrorInsetsOn && m_WideL != null ? m_WideL.Texture : null,
                RightWideMirrorTexture = () => MirrorInsetsOn && m_WideR != null ? m_WideR.Texture : null,
                // ADR 0340 addendum 2: the cab point each mirror head hangs on, in the view (bracket of the HUD head)
                LeftMirrorMountViewport = () => MirrorMountViewport(m_MirrorL),
                RightMirrorMountViewport = () => MirrorMountViewport(m_MirrorR),
                MirrorInsets = () => Controls.mirrorInsets,
                ToggleMirrorInsets = ToggleMirrorInsets,
            }, overlay: true);
            m_Hud.transform.SetParent(transform, false);
            Game.Core.StartupGate.Mark("hud");
            NavigationInstaller.Install(m_Hud, vehicle, gameObject);   // GPS: minimap, full map, cab route (ADR 0150)
            Game.Core.StartupGate.Mark("navigation");
            if (TryGetComponent(out NavStreamFollower follower))
            {
                if (!TryGetComponent(out TrailerPickup pickup)) pickup = gameObject.AddComponent<TrailerPickup>();
                pickup.Initialize(vehicle, follower);
            }

            string ap = platform.GetLaunchArgument("autopilot");
            string tr = platform.GetLaunchArgument("trailer");
            // World route runs default to the 40 t combination (a solo run would leave the trailer parked at the spawn);
            // trailer=solo still gives a solo tractor. Lab circle runs stay solo (Stage 1 measurement).
            var apDefault = ap == "route" ? LabSpawn.Gross40t : LabSpawn.Solo;
            m_Spawn = ParseSpawn(tr, !string.IsNullOrEmpty(ap) ? apDefault : StoredOrDefaultSpawn(PlayerPrefs.HasKey(PrefSpawn), PlayerPrefs.GetInt(PrefSpawn, (int)DefaultSpawn)));
            // World scenes (spawn point): a Solo preference saved in the lab would leave the trailer parked behind the tractor
            // (device run 2026-11-09), so without an explicit trailer= argument the world start is always a coupled combination.
            if (spawnPoint != null && string.IsNullOrEmpty(tr) && m_Spawn == LabSpawn.Solo) m_Spawn = LabSpawn.Empty;
            if (trailer == null) m_Spawn = LabSpawn.Solo;
            m_IgnoreRoots = new[] { vehicle.transform, trailer != null ? trailer.transform : null };
            ReadRouteArguments(platform);
            Vector3 pickupPoint = default;
            Quaternion pickupHeading = default;
            bool pickupStart = spawnPoint != null && m_RouteS < 0 && string.IsNullOrEmpty(ap) &&
                m_Spawn != LabSpawn.Solo && TryPickupStart(out pickupPoint, out pickupHeading);
            if (!pickupStart && !ResolveRouteStart())
            {
                // ADR 0277: no free place between the region-edge closures. The combination is NOT placed: vehicle and
                // trailer are switched off before the first physics step, the player gets a message in the start menu.
                FailStart();
                return;
            }
            m_StartTime = Time.time;
            if (ap == "route") { if (!StartRouteDriver(platform.GetLaunchArgument("speed"))) ap = null; }
            else if (ap == StraightRunMode) ConfigureStraightRun(platform.GetLaunchArgument("speed"));
            else if (!string.IsNullOrEmpty(ap)) { ConfigureAutopilot(ap, platform.GetLaunchArgument("speed")); m_AutopilotStart = true; }
            if (pickupStart) SpawnAt(m_Spawn, pickupPoint, pickupHeading);
            else Spawn(m_Spawn);
            if (gameObject.scene.name == DrivingLabLayout.SceneName) AttachLabVehicleCameras();
            Game.Core.StartupGate.Mark("placement");
            m_StartPlatform = platform;
            m_StartAutopilot = ap;
            m_StartPickup = pickupStart ? pickupPoint : (Vector3?)null;
            // TryPickupStart must see the first-course request before the coach consumes it.
            // These belong to the truck, never to the additive tile scenes.
            if (follower != null)
            {
                DeliveryDockAdapter.Install(this, follower);
                TryGetComponent(out m_Finale);
                DockManoeuvre.Install(this, follower);
                FirstCourseCoach.Install(this, follower);
            }
            Placed = true;
            // Behind the loading screen the rest runs in the next frames (GameLoader calls StepStart). A direct scene load and a
            // measured run (autopilot, telemetry from the first physics step) do all of it now.
            if (Game.Core.StartupGate.Active && string.IsNullOrEmpty(ap) && platform.GetLaunchArgument("telemetry") != "1") return;
            while (!StepStart()) { }
        }

        IPlatformServices m_StartPlatform;
        string m_StartAutopilot;
        Vector3? m_StartPickup;
        int m_StartStep;

        /// <summary>Awake got to its end: vehicle, cab, HUD and navigation exist and the combination stands at its start.</summary>
        public bool Placed { get; private set; }

        /// <summary>Tractor and trailer roots (ignored by ground probes).</summary>
        public IList<Transform> OwnRoots => m_IgnoreRoots;

        /// <summary>One part of the start that may run in a frame of its own; true when the drive is complete.</summary>
        public bool StepStart()
        {
            if (!Placed || StartFailed) return false;
            if (m_StartStep == 0) { m_StartStep = 1; InstallWorldSession(); Game.Core.StartupGate.Mark("streaming"); }
            else if (m_StartStep == 1) { m_StartStep = 2; CompleteStart(); Game.Core.StartupGate.Mark("session"); }
            return m_StartStep == 2;
        }

        Game.World.WorldRegionRoot m_StartRegion;

        void InstallWorldSession()
        {
            var platform = m_StartPlatform;
            // World scenes: edge-of-region warning and recovery when the vehicle leaves the world (ADR 0082).
            var regionRoot = FindAnyObjectByType<Game.World.WorldRegionRoot>();
            if (regionRoot != null)
            {
                FindAnyObjectByType<EnvironmentLighting>()?.SetCloudTile(regionRoot.anchorX, regionRoot.anchorY);
                SafetyNet = gameObject.AddComponent<WorldSafetyNet>();
                SafetyNet.bootstrap = this;
                SafetyNet.vehicle = vehicle;
                SafetyNet.region = regionRoot;
                // ADR 0235/0273 §10: the ONLY streaming hook here - additive tile streaming, opt-in with launch argument stream=1.
                var streamer = Game.World.Streaming.WorldStreamer.TryInstallFromLaunch(gameObject, regionRoot, vehicle.transform, vehicle.Body, platform.GetLaunchArgument("stream"), SafetyNet.SafePoses, SafetyNet.safeMinAge, RouteDriver.Offset);
                if (streamer != null && trailer != null) streamer.trailer = trailer.transform;
                Traffic.RoadTraffic.Install(gameObject, vehicle, platform.GetLaunchArgument("traffic"), platform.GetLaunchArgument("traffic_log"));   // D103
            }
            m_StartRegion = regionRoot;
        }

        void CompleteStart()
        {
            var platform = m_StartPlatform;
            var regionRoot = m_StartRegion;
            string ap = m_StartAutopilot;
            // Region start (menu or adb scene=...): one log line with region, route distance, local point and road (ADR 0229).
            string menuRegion = StartRequest.ConsumeRegion();
            if (regionRoot != null && route != null && route.points.Length > 1) LogRegionStart(regionRoot.regionId, menuRegion, m_StartPickup);
            // lighting=<preset> (clear | overcast | lowsun | dusk): device frames of the control set under the same light (A7).
            string menuLighting = StartRequest.ConsumeLighting();   // start menu choice; a launch argument wins
            string lighting = platform.GetLaunchArgument("lighting");
            if (string.IsNullOrEmpty(lighting)) lighting = menuLighting;
            if (!string.IsNullOrEmpty(lighting))
            {
                Debug.Log($"[CONTROLS] session lighting={lighting} tier={QualityTiers.Current} fps={Application.targetFrameRate}");
                var env = FindAnyObjectByType<EnvironmentLighting>();
                if (env == null || !env.SetPreset(lighting)) Debug.LogWarning($"[LAB] lighting={lighting}: no such preset");
            }
            // ADR 0299 player evidence: cam=chase | orbit | cab picks the start view (night exterior shots from the player).
            string camArg = platform.GetLaunchArgument("cam");
            if (m_Rig != null && !string.IsNullOrEmpty(camArg) && System.Enum.TryParse(camArg, true, out CameraMode camMode))
            {
                m_Rig.SetMode(camMode);
                Debug.Log($"[LAB] start camera {camMode}");
            }
            ActivateControlCamera(platform.GetLaunchArgument("qacam"), platform.GetLaunchArgument("qacam_set"));
            // telemetry=1: record the vehicle CSV from the first physics step (device runs, e.g. the route jolt check).
            m_AutoRecord = platform.GetLaunchArgument("telemetry") == "1";
            m_Recorder.RouteProgress = () => RouteDriver.Enabled ? RouteDriver.Progress : 0f;
            Debug.Log($"[LAB] DrivingLab ready: vehicle={vehicle.name} trailer={(trailer != null ? trailer.name : "none")} spawn={m_Spawn} steer={m_SteerMode} autopilot={(Autopilot.Enabled || RouteDriver.Enabled || StraightRunActive ? ap : "off")} fixedDt={Time.fixedDeltaTime}");
        }

        /// <summary>Recovers the scene's vehicle instances when a newly generated prefab has different local IDs.</summary>
        public void ResolveSceneVehicles()
        {
            if (vehicle == null) vehicle = FindInScene<VehicleBody>();
            if (trailer == null) trailer = FindInScene<TrailerBody>();
            // Older lab prefabs may lose the serialized resource link. No scene save.
            if (vehicle != null && vehicle.Data == null) vehicle.SetDataForBuilder(VehicleDataAsset.LoadDefault());
        }

        T FindInScene<T>() where T : Component
        {
            foreach (var candidate in FindObjectsByType<T>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) return candidate;
            return null;
        }

        /// <summary>Rebinds the scene-owned QA cameras using their tractor-local offsets.</summary>
        public bool AttachLabVehicleCameras()
        {
            if (vehicle.transform.Find(DrivingLabLayout.VehicleCameraGroup) != null) return true;
            // In older scenes Unity may orphan this group when the corresponding prefab transform changes.
            foreach (var camera in FindObjectsByType<ControlCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (camera.gameObject.scene != gameObject.scene) continue;
                Transform group = camera.transform.parent;
                if (group == null || group.name != DrivingLabLayout.VehicleCameraGroup) continue;
                group.SetParent(vehicle.transform, false);
                group.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Device visual QA (launch argument qacam=&lt;control camera id&gt;): renders the scene from that ControlCamera
        /// with the tier's camera settings, HUD hidden - native-resolution phone frames of the editor control set
        /// (scripts/device-metrics.ps1 -QaCamera).
        /// </summary>
        void ActivateControlCamera(string id, string set = null)
        {
            if (string.IsNullOrEmpty(id)) return;
            // qacam_set=gate3: cameras of Data/Regions/<region>/gate3_cameras.json, re-seated on the road collision.
            if (set == "gate3") Gate3Cameras.CreateAll(FindAnyObjectByType<Game.World.WorldRegionRoot>(), m_IgnoreRoots);
            string want = Gate3Cameras.Norm(id);
            foreach (var qa in FindObjectsByType<Game.Rendering.ControlCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (qa.id != id && Gate3Cameras.Norm(qa.id) != want) continue;
                var cam = qa.GetComponent<Camera>();
                qa.gameObject.SetActive(true);
                cam.enabled = true;
                cam.depth = (mainCamera != null ? mainCamera.depth : 0f) + 10f;
                var applier = FindAnyObjectByType<Game.Rendering.QualityProfileApplier>();
                if (applier != null) { applier.targetCamera = cam; applier.ApplyNow(); }
                if (mainCamera != null) mainCamera.enabled = false;
                if (m_Hud != null) m_Hud.gameObject.SetActive(false);
                var qp = qa.transform.position;
                Debug.Log($"[LAB] control camera {id} active ({cam.pixelWidth}x{cam.pixelHeight}) pos=({qp.x:F1},{qp.y:F1},{qp.z:F1}) fwd=({qa.transform.forward.x:F2},{qa.transform.forward.y:F2},{qa.transform.forward.z:F2})");
                return;
            }
            Debug.LogWarning($"[LAB] qacam={id}: no such ControlCamera in the scene");
        }

        // Only at initial scene entry. Acceptance uses the live pose and resume owns its saved pose.
        bool TryPickupStart(out Vector3 point, out Quaternion heading)
        {
            point = default;
            heading = Quaternion.identity;
            var root = FindAnyObjectByType<Game.World.WorldRegionRoot>();
            if (root == null || root.gameObject.scene != gameObject.scene) return false;
            var catalog = Game.UI.Navigation.CareerCatalog.LoadTrips();
            if (catalog == null) return false;
            var jobs = catalog.trips;
            // Several courses may start in one region. The first course has its own place.
            string first = FirstCourseCoach.Requested ? FirstCourseCoach.StartCourse?.id : null;
            if (first != null) System.Array.Sort(System.Array.ConvertAll(jobs, j => j.id == first ? 0 : 1), jobs);
            foreach (var job in jobs)
            {
                if (!job.surveyAccepted || job.startX <= 0 || job.startY <= 0 ||
                    job.tiles == null || job.tiles.Length == 0 ||
                    !job.AtPickup(root.regionId, job.startX, job.startY)) continue;
                point = root.ToUnity(job.startX, job.startY, root.anchorZ);
                heading = Quaternion.Euler(0, job.startYawDeg, 0);
                Physics.SyncTransforms();
                if (SpawnSafety.ClearPickup(ref point, heading, m_IgnoreRoots)) return true;
                Debug.LogWarning($"[START] {job.id} blocked or missing pavement, using route");
            }
            return false;
        }

        static LabSpawn ParseSpawn(string arg, LabSpawn fallback)
        {
            switch ((arg ?? "").Trim().ToLowerInvariant())
            {
                case "solo": return LabSpawn.Solo;
                case "empty": case "pusta": return LabSpawn.Empty;
                case "24": case "24t": return LabSpawn.Cargo24t;
                case "40": case "40t": return LabSpawn.Gross40t;
                default: return fallback;
            }
        }

        /// <summary>HUD "Ster." button: cycles wheel 270 / wheel 900 / gyro and keeps the other tuning of the settings menu.</summary>
        public void SetSteerMode(SteerMode mode)
        {
            Controls.gyroEnabled = mode == SteerMode.Gyro;
            if (mode != SteerMode.Gyro) Controls.SetTouchWheelPreset(mode == SteerMode.Wheel900);
            Controls.Save();
            Controls.Log("steer-mode");
            ApplyControls();
        }

        /// <summary>Pushes <see cref="Controls"/> into the input sources (live, also from the settings menu).</summary>
        public void ApplyControls()
        {
            bool wasGyro = Gyro.Enabled;
            Controls.ApplyTo(Wheel, Gyro, Touch, Column);
            ScreenOrientationGuard.GyroSteeringActive = Controls.gyroEnabled;   // ADR 0135: no autorotation while steering by tilt
            m_SteerMode = Controls.gyroEnabled ? SteerMode.Gyro : (Controls.TouchWheelSimRange ? SteerMode.Wheel900 : SteerMode.Wheel270);
            if (Gyro.Enabled && !wasGyro) Gyro.Calibrate();
            if (!Controls.gyroEnabled) Gyro.Suspend();
            if (m_Rig != null)
            {
                m_Rig.lookDegPerPixel = ControlSettings.BaseLookDegPerPixel * Controls.lookSensitivity;
                m_Rig.cabFov = Controls.cabFov;
                m_Rig.headGain = Controls.headMotion ? ControlSettings.BaseHeadGain : 0f;
            }
            m_Hud?.RefreshNow();
        }

        LabSpawn ActiveManifestSpawn()
        {
            if (TryGetComponent(out ManifestLoad manifest) && manifest.TryGetLoadedPreset(out var preset))
                return preset == CargoPreset.Gross40t ? LabSpawn.Gross40t :
                    preset == CargoPreset.Cargo24t ? LabSpawn.Cargo24t : m_Spawn;
            return m_Spawn;
        }

        MainMenuScreen m_Pause;
        PcSettingsPanel m_PcSettings;

        void OpenPause()
        {
            if (Game.Core.StartupGate.Active || UiFocus.HasModal || MainMenuScreen.Paused) return;
            var state = TryGetComponent(out NavStreamFollower follower)
                ? follower.PauseSnapshot() : new PauseState(false, null, null, null, null);
            state.Resume = ResumeDrive;
            state.Save = SaveBeforeExit;
            state.Exit = LeaveForMenu;
            if (TryGetComponent(out PcInputBridge input)) state.Bindings = input.PauseBindings;
            else state.Bindings = () => new[] { ("Pauza", "Esc", "Start") };
            m_Pause = MainMenuScreen.Create(new MainMenuModel(pause: state) { Settings = OpenPauseSettings });
            m_Pause.transform.SetParent(transform, false);
        }

        void ResumeDrive()
        {
            m_Pause.ClosePause();
            m_Pause = null;
        }

        void OpenPauseSettings()
        {
            m_Pause.SetCovered(true);
            PcSettingsPanel.OpenControlSettings = OpenControlSettings;
            m_PcSettings = PcSettingsPanel.Create(null, () =>
            {
                Controls.mirrorInsets = ControlSettings.Load().mirrorInsets;
                PcSettingsPanel.OpenControlSettings = null;
            });
            m_PcSettings.transform.SetParent(transform, false);
        }

        void Back(bool start)
        {
            if (TryGetComponent(out CourseFinale finale) && finale.PlayingReplay) return; // Skip in LateUpdate.
            if (Game.UI.Navigation.FullMapView.HandleBack() || DockChoicePanel.HandleBack()) return;
            if (m_PcSettings != null)
            {
                // Esc / B belong to the settings panel, including its display confirmation.
                if (start && UiFocus.IsTop(m_PcSettings)) m_PcSettings.Cancel();
                return;
            }
            if (m_SettingsPanel != null)
            {
                if (UiFocus.IsTop(m_SettingsPanel)) m_SettingsPanel.Close();
                return;
            }
            if (m_Pause != null) m_Pause.Back();
            else OpenPause();
        }

        public void ReturnToMenu()
        {
            if (SaveBeforeExit()) LeaveForMenu();
            else ShowStatus("Nie udało się zapisać. Spróbuj ponownie.");
        }

        bool SaveBeforeExit()
        {
            if (TryGetComponent(out NavStreamFollower follower) && !follower.SaveNow()) return false;
            try
            {
                PlayerPrefs.Save();
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[MENU] save: " + ex.Message);
                return false;
            }
        }

        internal void LeaveForMenu()
        {
            m_InputLog.Event(Time.unscaledTime, "menu-return");
            m_InputLog.Flush(Time.unscaledTime);
            SceneManager.LoadScene("Boot");
        }

        void OpenControlSettings()
        {
            if (m_SettingsPanel != null) return;
            m_SettingsPanel = ControlSettingsPanel.Create(null, Controls, ApplyControls, PcWheel.Load, Gyro.Calibrate);
            m_SettingsPanel.transform.SetParent(transform, false);
        }

        /// <summary>Scripted circle drive (device measurements, tests): solo tractor on the circle, trailer parked in its bay.</summary>
        public void StartAutopilot(string mode, string speedArg)
        {
            ConfigureAutopilot(mode, speedArg);
            m_AutopilotStart = true;
            Spawn(LabSpawn.Solo);
        }

        /// <summary>World scenes: drive the scene's <see cref="route"/> with the path follower (measurements, route test).</summary>
        public bool StartRouteDriver(string speedArg)
        {
            if (route == null || route.points.Length < 2) { Debug.LogWarning("[LAB] autopilot=route but the scene has no route"); return false; }
            RouteDriver.SetPath(route.WorldPoints(), route.speedLimitsKmh);
            RouteDriver.TargetSpeedKmh = float.TryParse(speedArg, NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0 ? s : 50f;
            if (m_RouteEndS > 0f) RouteDriver.EndS = m_RouteEndS;
            SeekRouteDriverToStart();
            RouteDriver.Enabled = true;
            m_Parking = false;
            return true;
        }

        /// <summary>
        /// ADR 0350: the route autopilot starts where the combination stands - route_s / a moved start, else the baked spawn
        /// point of the scene (the catalog start, e.g. dk65-06 at 340 m). Before, only route_s was sought: a baked start in
        /// the middle of the route left the follower at 0 m, its 20-segment window locked on a local minimum (102 m) and the
        /// combination drove straight off the next bend and rolled over (build #9). Called when the path is set (before a
        /// trip of the navigation replaces it, ADR 0235), so the distance is one of the scene route.
        /// </summary>
        void SeekRouteDriverToStart()
        {
            if (route == null || route.points.Length < 2) return;
            RouteDriver.SeekTo(Mathf.Max(0f, RouteStartS()));
        }

        /// <summary>Route distance the combination is (re)spawned at: route_s / the resolved start, else the nearest route
        /// point to the baked spawn point, else 0.</summary>
        public float RouteStartS() =>
            m_RouteS >= 0f ? m_RouteS : spawnPoint != null && route != null && route.points.Length > 1 ? NearestRouteS(route, spawnPoint.position) : 0f;

        /// <summary>
        /// Launch arguments route_s / route_end (gate 3): spawn the combination at route distance s (heading = route tangent,
        /// trailer coupled by the normal spawn path) and let the route autopilot stop smoothly at route_end.
        /// </summary>
        void ReadRouteArguments(IPlatformServices platform)
        {
            bool menuStart = StartRequest.Consume(out float menuS, out float menuEnd);   // Boot menu choice, once
            if (route == null || route.points.Length < 2) return;
            if (menuStart && menuS >= 0f) m_RouteS = Mathf.Min(menuS, route.Length);
            if (menuStart && menuEnd > 0f) m_RouteEndS = Mathf.Min(menuEnd, route.Length);
            var ci = CultureInfo.InvariantCulture;
            if (float.TryParse(platform.GetLaunchArgument("route_s"), NumberStyles.Float, ci, out float s) && s >= 0f) m_RouteS = Mathf.Min(s, route.Length);
            if (float.TryParse(platform.GetLaunchArgument("route_end"), NumberStyles.Float, ci, out float e) && e > 0f) m_RouteEndS = Mathf.Min(e, route.Length);
        }

        /// <summary>
        /// ADR 0262 / ADR 0277: a route start (menu / route_s / the baked spawn point of a world scene) never stands outside
        /// or inside a region-edge closure, inside a static collider or straight across a bend. When the requested place is
        /// not free the start moves along the route - forward, then back to the entry closure (<see cref="SpawnSafety"/>,
        /// <see cref="StartSearch"/>) - and the spawn uses the route path. False = no free place at all: the caller must not
        /// place the combination. Once per start / respawn request, never in the driving loop.
        /// </summary>
        bool ResolveRouteStart()
        {
            LastStart = default;
            if (route == null || route.points.Length < 2) return true;
            bool requestedByArgument = m_RouteS >= 0f;
            if (!requestedByArgument && spawnPoint == null) return true;
            float requested = requestedByArgument ? m_RouteS : NearestRouteS(route, spawnPoint.position);
            var boundary = FindAnyObjectByType<Game.World.WorldBoundary>();
            var r = SpawnSafety.Resolve(route, boundary, requested, m_IgnoreRoots, out string blocker);
            LastStart = r;
            if (r.outcome == StartOutcome.Unchanged) return true;   // free: the requested distance / the baked spawn point stay as they are
            string reason = StartSearch.Describe(r.reasons, r.firstBlock, blocker);
            if (r.outcome == StartOutcome.NoSpace)
            {
                Debug.LogError(SpawnSafety.NoSpaceLog(r, reason));
                return false;
            }
            var ci = CultureInfo.InvariantCulture;
            Debug.LogWarning("[START] start moved along the route: route_s " + requested.ToString("F1", ci) + " -> " + r.s.ToString("F1", ci) +
                             " (" + reason + "); regenerate the region start (ADR 0262)");
            m_RouteS = r.s;
            return true;
        }

        /// <summary>Result of the last start search (tests, log); default before the first route start.</summary>
        public StartSearchResult LastStart { get; private set; }

        /// <summary>True after a start that found no free place (ADR 0277): the combination was not placed.</summary>
        public bool StartFailed { get; private set; }

        /// <summary>
        /// ADR 0277: no free place for the combination. Vehicle and trailer are deactivated (no collider, no rigidbody, no
        /// physics step inside a barrier: the owner's report of a trailer thrown upwards), this bootstrap stops, and the
        /// game returns to the start menu with a message (<see cref="StartRequest.SetStartFailure"/>) where the player picks
        /// another region or start. Without a Boot scene in the build (tests) the scene stays with the vehicle switched off.
        /// </summary>
        void FailStart()
        {
            StartFailed = true;
            if (vehicle != null) vehicle.gameObject.SetActive(false);
            if (trailer != null) trailer.gameObject.SetActive(false);
            StartRequest.ConsumeRegion();
            StartRequest.ConsumeLighting();
            StartRequest.ConsumeFirstCourse();
            StartRequest.SetStartFailure(StartSafetyTexts.NoSpaceMessage);
            enabled = false;
            if (Application.CanStreamedLevelBeLoaded(StartSafetyTexts.MenuScene)) SceneManager.LoadScene(StartSafetyTexts.MenuScene);
        }

        /// <summary>
        /// Repeats the scene start exactly as <c>Awake</c> does it after the launch arguments: forgets any route_s (the
        /// menu / adb request is consumed in Awake), resolves the baked spawn point of the scene through the same safety
        /// net and spawns - or fails the start (ADR 0277). Tests of the "old scene, no menu, no route_s" path (review 0262
        /// P2-5) call this after giving the scene its spawn point, route and closures.
        /// </summary>
        public bool RestartFromSceneStart()
        {
            m_RouteS = -1f;
            if (!ResolveRouteStart()) { FailStart(); return false; }
            Spawn(m_Spawn);
            return true;
        }

        /// <summary>Route distance of the polyline point nearest to a world position (horizontal). Public for the tests of the
        /// baked spawn point (ADR 0277).</summary>
        public static float NearestRouteS(Game.World.WorldRoute r, Vector3 world)
        {
            Vector3 l = r.transform.InverseTransformPoint(world);
            float best = float.MaxValue, bestS = 0f;
            for (int i = 1; i < r.points.Length; i++)
            {
                Vector3 a = r.points[i - 1], b = r.points[i];
                float dx = b.x - a.x, dz = b.z - a.z, len2 = dx * dx + dz * dz;
                float t = len2 > 1e-8f ? Mathf.Clamp01(((l.x - a.x) * dx + (l.z - a.z) * dz) / len2) : 0f;
                float ex = a.x + dx * t - l.x, ez = a.z + dz * t - l.z, d2 = ex * ex + ez * ez;
                if (d2 < best) { best = d2; bestS = Mathf.Lerp(r.distances[i - 1], r.distances[i], t); }
            }
            return bestS;
        }

        /// <summary>Start log of a world scene (ADR 0229): region id + region-local start point + road of the routing graph.
        /// Runs once after the spawn (loads the region graph once; not part of the driving loop).</summary>
        void LogRegionStart(string sceneRegion, string menuRegion, Vector3? pickup)
        {
            if (!string.IsNullOrEmpty(menuRegion) && menuRegion != sceneRegion)
                Debug.LogWarning("[START] menu region " + menuRegion + " but the scene holds " + sceneRegion);
            // Baked spawn point used as is (no route_s, nothing moved): log where it stands, not the 12 m default (ADR 0262).
            float s = m_RouteS >= 0f ? m_RouteS : spawnPoint != null ? NearestRouteS(route, spawnPoint.position) : RegionStart.DefaultStartS;
            if (pickup.HasValue) s = NearestRouteS(route, pickup.Value);
            Vector2 en = pickup.HasValue ? new Vector2(pickup.Value.x, pickup.Value.z) : RegionStart.LocalPointAt(route.points, route.distances, s);
            var road = RegionStart.FindRoad(Game.Core.Navigation.RouteGraph.Load(sceneRegion), en);
            Debug.Log(RegionStart.Describe(sceneRegion, s, en, road));
        }

        /// <summary>
        /// Respawns the current preset at route distance s (same as launch argument route_s; also used by tests). False =
        /// no free place (ADR 0277): the combination stays where it is (it is driving already, so it is not in a collider)
        /// and the HUD says why.
        /// </summary>
        public bool SetRouteSpawn(float s)
        {
            if (route == null || route.points.Length < 2) return false;
            float previous = m_RouteS;
            m_RouteS = Mathf.Clamp(s, 0f, route.Length);
            if (!ResolveRouteStart())
            {
                m_RouteS = previous;
                ShowStatus(StartSafetyTexts.NoSpaceRespawn, 6f);
                return false;
            }
            Spawn(m_Spawn);
            return true;
        }

        /// <summary>Spawn pose at route distance s: ground height from the road collision when present (else the route's own y).</summary>
        public static void RouteSpawnPose(Game.World.WorldRoute route, float s, IList<Transform> ignore, out Vector3 pos, out Quaternion rot)
        {
            TryRouteSpawnPose(route, s, ignore, out pos, out rot);
        }

        static bool TryRouteSpawnPose(Game.World.WorldRoute route, float s, IList<Transform> ignore, out Vector3 pos, out Quaternion rot)
        {
            pos = route.PointAt(s);
            bool grounded = Gate3Cameras.TryGroundY(pos.x, pos.z, pos.y + 3f, ignore, out float gy);
            if (grounded) pos.y = gy;
            rot = Quaternion.LookRotation(route.TangentAt(s), Vector3.up);
            return grounded;
        }

        /// <summary>
        /// Gate 1-2 straight run (ADR 0195): the preset (solo / empty / 24 t / 40 t, coupled) at the start of the
        /// measurement straight heading east; the pilot begins on the first fixed step after the spawn.
        /// </summary>
        public void StartStraightRun(LabSpawn spawn, string speedArg = null)
        {
            ConfigureStraightRun(speedArg);
            Spawn(spawn);
        }

        void ConfigureStraightRun(string speedArg)
        {
            Autopilot.Enabled = false;
            RouteDriver.Enabled = false;
            m_AutopilotStart = false;
            StraightPilot.TargetKmh = float.TryParse(speedArg, NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0 ? s : 80f;
            var axles = vehicle.Model.Def.axles;
            StraightPilot.Wheelbase = axles[0].positionZ - axles[1].positionZ;
            StraightPilot.MaxRoadWheelAngle = vehicle.Model.Steering.MaxAngle;
            StraightRunActive = true;
            m_StraightBegin = true;
            m_StraightDoneLogged = false;
        }

        /// <summary>Fixed step: the straight-run pilot writes the driver's commands just before the vehicle step (no allocation).</summary>
        void StepStraightRun(float dt)
        {
            var m = vehicle.Model;
            var rb = vehicle.Body;
            Vector3 p = rb.position, f = rb.rotation * Vector3.forward;
            if (m_StraightBegin) { m_StraightBegin = false; StraightPilot.Begin(p.x, p.z, f.x, f.z, dt); }
            var input = vehicle.Input;
            StraightPilot.Step(dt, p.x, p.z, f.x, f.z, m.SpeedForward, ref input);
            vehicle.Input = input;
            m_SteerTarget = (float)input.Steer; m_SteerHasTarget = true;
            Column.SnapTo(m_SteerTarget * Column.LockDeg);
            Wheel.FollowColumn(Column.Normalized);
            if (StraightPilot.Phase == StraightRunPhase.Stopped && !m_StraightDoneLogged)
            {
                m_StraightDoneLogged = true;   // once per run: this summary line is the only allocation of the scenario
                var r = StraightPilot.Result;
                var ci = CultureInfo.InvariantCulture;
                Debug.Log("[AUTOPILOT] straight080 done: preset=" + m_Spawn + " mass_t=" + (m.TotalMass / 1000).ToString("F1", ci)
                    + " t60_s=" + r.TimeTo60.ToString("F2", ci) + " t80_s=" + r.TimeTo80.ToString("F2", ci) + " s80_m=" + r.DistanceTo80.ToString("F1", ci)
                    + " hold_kmh=" + r.HoldSpeedMean.ToString("F2", ci) + " hold_std=" + r.HoldSpeedStd.ToString("F2", ci)
                    + " v_brake_kmh=" + r.BrakeSpeedKmh.ToString("F2", ci) + " stop_m=" + r.StopDistance.ToString("F2", ci) + " stop_s=" + r.StopTime.ToString("F2", ci)
                    + " mfdd=" + r.Mfdd.ToString("F2", ci) + " max_decel=" + r.MaxDecel.ToString("F2", ci) + " lat_dev_m=" + r.MaxLateralDeviation.ToString("F3", ci)
                    + " sim_t=" + StraightPilot.Time.ToString("F2", ci));
            }
        }

        void ConfigureAutopilot(string mode, string speedArg)
        {
            StraightRunActive = false;
            bool r25 = mode == "circle25";
            Autopilot.CircleCenter = r25 ? DrivingLabLayout.CircleR25Center : DrivingLabLayout.CircleR50Center;
            Autopilot.Radius = r25 ? DrivingLabLayout.CircleR25 : DrivingLabLayout.CircleR50;
            Autopilot.Clockwise = false;
            Autopilot.TargetSpeedKmh = float.TryParse(speedArg, NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0 ? s : (r25 ? 25f : 40f);
            Autopilot.Enabled = true;
        }

        /// <summary>
        /// (Re)spawns the tractor and the trailer for a preset. Coupled presets stand at the lane start with the
        /// trailer in the jaw at static equilibrium; Solo puts the tractor in the coupling bay, aligned 2 m ahead of
        /// the parked (empty) trailer's kingpin, ready to reverse under it. Everything starts parked.
        /// </summary>
        public void Spawn(LabSpawn spawn, bool persist = false)
        {
            m_Spawn = spawn;
            if (persist) PlayerPrefs.SetInt(PrefSpawn, (int)spawn);
            bool coupled = spawn != LabSpawn.Solo && trailer != null;
            if (StraightRunActive)
            {
                // Measurement straight, heading east; a solo tractor leaves the trailer parked in its bay (as the circle runs).
                m_StraightBegin = true; m_StraightDoneLogged = false;
                SpawnAt(spawn, DrivingLabLayout.StraightStart, Quaternion.LookRotation(Vector3.right, Vector3.up), DrivingLabLayout.CouplingKingpin);
                return;
            }
            if (route != null && m_RouteS >= 0f && !m_AutopilotStart)
            {
                RouteSpawnPose(route, m_RouteS, m_IgnoreRoots, out Vector3 rp, out Quaternion rr);
                SpawnAt(spawn, rp, rr);
                return;
            }
            if (spawnPoint != null && !m_AutopilotStart)
            {
                SpawnAt(spawn, spawnPoint.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(spawnPoint.forward, Vector3.up), Vector3.up));
                return;
            }
            Vector3 pos;
            if (m_AutopilotStart) pos = Autopilot.CircleCenter + new Vector3(Autopilot.Radius, 0f, 0f);
            else if (coupled) pos = DrivingLabLayout.Spawn;
            else
            {
                float jaw = (float)vehicle.Model.Def.fifthWheel.position.z;
                pos = DrivingLabLayout.CouplingKingpin + new Vector3(0f, 0f, DrivingLabLayout.CouplingGap - jaw);
            }
            // Autopilot (device runs): solo on the circle, the trailer stays parked in its bay, off the circle.
            SpawnAt(spawn, pos, Quaternion.identity, m_AutopilotStart ? DrivingLabLayout.CouplingKingpin : (Vector3?)null);
        }

        /// <summary>
        /// Spawns a preset at a ground point and heading (flat ground). Coupled presets: trailer in the jaw behind the
        /// tractor. Solo: the trailer is parked on its legs with the kingpin <see cref="DrivingLabLayout.CouplingGap"/>
        /// behind the jaw, aligned (ready to reverse under).
        /// </summary>
        public void SpawnAt(LabSpawn spawn, Vector3 pos, Quaternion north, Vector3? parkedKingpin = null)
        {
            m_Spawn = spawn;
            bool coupled = spawn != LabSpawn.Solo && trailer != null;
            vehicle.ResetPose(pos, north);
            if (trailer != null)
            {
                var preset = spawn == LabSpawn.Cargo24t ? CargoPreset.Cargo24t : spawn == LabSpawn.Gross40t ? CargoPreset.Gross40t : CargoPreset.Empty;
                // A respawn is a full reset of the trailer state (legs, brakes, wheels); a pure load change while the
                // trailer stays connected uses TrailerBody.SetCargo (R7, in place).
                trailer.Initialize(vehicle.Data, preset, vehicle.Model.MassProps.Mass);
                vehicle.ConnectTrailer(trailer, coupled);
                CombinationPlacement.Tractor(vehicle.Model, pos, north, out Vector3 vp, out Quaternion vq);
                vehicle.SetPose(vp, vq);
                Vector3 tp; Quaternion tq;
                if (coupled) CombinationPlacement.Coupled(vehicle.Model, vp, vq, trailer.Model, 0f, out tp, out tq);
                else
                {
                    Vector3 kp = parkedKingpin ?? pos + north * new Vector3(0f, 0f, (float)vehicle.Model.Def.fifthWheel.position.z - DrivingLabLayout.CouplingGap);
                    CombinationPlacement.Parked(trailer.Model, kp, north, out tp, out tq);
                }
                trailer.SetPose(tp, tq);
            }
            Physics.SyncTransforms();
            m_CouplingEvents = 0;
            m_Lever = 0; m_CruiseKmh = 0f;
            Signals.Cancel();
            m_Parking = !Autopilot.Enabled && !RouteDriver.Enabled && !StraightRunActive;
            m_Selector = GearSelector.Drive;
            m_Manual = false;
            Wheel.SetWheelDeg(0f);
            Column.SnapTo(0f);
            m_SteerTarget = 0f;
            SetAbsFault(m_AbsFault, silent: true);
            m_Rig.SetCombination(coupled);
            if (m_Audio != null) m_Audio.ResetEvents();
            Flash(!coupled ? "Wybierz „Siodło” i powoli cofnij pod naczepę." :
                "Zestaw: " + CargoPresets.DisplayNamePl(trailer.Preset) + ", " + (vehicle.Model.TotalMass / 1000).ToString("F1", CultureInfo.GetCultureInfo("pl-PL")) + " t");
        }

        /// <summary>EBS/ABS fault simulation for the jackknife demo: no ABS and no load sensing on tractor and trailer.</summary>
        public void SetAbsFault(bool fault, bool silent = false)
        {
            m_AbsFault = fault;
            var m = vehicle.Model;
            m.Air.AbsEnabled = !fault && m.Def.brakes.absEnabled;
            m.Air.LoadSensingEnabled = !fault;
            if (vehicle.Trailer != null)
            {
                var b = vehicle.Trailer.Model.Brakes;
                b.AbsEnabled = !fault && vehicle.Trailer.Model.Def.brakes.absEnabled;
                b.LoadSensingEnabled = !fault;
            }
            if (!silent) Flash(fault ? "USTERKA EBS: ABS i korektor siły hamowania wyłączone" : "ABS / EBS sprawne");
        }

        void Flash(string s) { m_Status = s; m_StatusUntil = Time.unscaledTime + 3f; }

        /// <summary>World-edge safety net of world scenes (null in the lab).</summary>
        public WorldSafetyNet SafetyNet { get; private set; }

        /// <summary>HUD status line for <paramref name="seconds"/> (safety net, other systems).</summary>
        public void ShowStatus(string s, float seconds = 3f) { m_Status = s; m_StatusUntil = Time.unscaledTime + seconds; }
        public string StatusText => Time.unscaledTime < m_StatusUntil ? m_Status : "";

        /// <summary>
        /// Recovery after the vehicle left the world (ADR 0082): the current preset, parked, on a ground point and heading.
        /// The cab camera look and head state are re-centred; autopilots keep running from the new pose.
        /// </summary>
        public void RecoverTo(Vector3 groundPos, Quaternion heading, string message)
        {
            SpawnAt(ActiveManifestSpawn(), groundPos, heading);
            m_Rig.ResetView();
            Touch.ThrottleRaw = 0f;
            Touch.BrakeRaw = 0f;
            ShowStatus(message, 6f);
            m_InputLog.Event(Time.unscaledTime, "safety-reset");
        }

        /// <summary>Uses the scene's directed route start and checks clearance again after leaving the map.</summary>
        internal bool RecoverFromEdge(Game.World.WorldBoundary boundary, string message)
        {
            if (route == null || route.points == null || route.points.Length < 2) return false;
            float requested = spawnPoint != null ? NearestRouteS(route, spawnPoint.position) : RegionStart.DefaultStartS;
            LastStart = SpawnSafety.Resolve(route, boundary, requested, m_IgnoreRoots, out string blocker);
            if (LastStart.outcome == StartOutcome.NoSpace)
            {
                string reason = StartSearch.Describe(LastStart.reasons, LastStart.firstBlock, blocker);
                Debug.LogError(SpawnSafety.NoSpaceLog(LastStart, reason));
                FailStart();
                return true;
            }
            if (!TryRouteSpawnPose(route, LastStart.s, m_IgnoreRoots, out Vector3 pos, out Quaternion heading))
            {
                Debug.LogError("[SAFETY] no ground at the resolved route start; the combination is not placed");
                FailStart();
                return true;
            }
            RecoverTo(pos, heading, message);
            return true;
        }

        /// <summary>Recovery when no safe pose is known yet: the scene spawn (route start or spawn point).</summary>
        public void RecoverToSpawn(string message)
        {
            Spawn(ActiveManifestSpawn());
            m_Rig.ResetView();
            ShowStatus(message, 6f);
            m_InputLog.Event(Time.unscaledTime, "safety-reset");
        }

        bool m_AutoRecord;

        /// <summary>Half lock-to-lock of the cab wheel [deg] = road-wheel lock x overall ratio (vehicle data).</summary>
        float HandwheelLockDeg()
        {
            var st = vehicle.Model.Steering;
            return (float)(st.MaxAngle * MathUtil.Rad2Deg * st.Def.steeringRatio);
        }

        /// <summary>
        /// Fixed step, before <see cref="VehicleBody"/> (execution order -200): steps the cab wheel toward the driver's
        /// target and writes its angle / lock as the steering command. Autopilots bypass the hand model (their own
        /// controllers are tuned on the raw command) and the column is kept at their angle for a seamless hand-over.
        /// </summary>
        void FixedUpdate()
        {
            if (!vehicle.Initialized || UnityEngine.Physics.simulationMode != SimulationMode.FixedUpdate) return;   // scripted stepping (tests) drives Input itself
            var m = vehicle.Model;
            Column.LockDeg = HandwheelLockDeg();
            StepPcWheelForceFeedback(m);   // before any early return: autopilots get an inactive (zero) force
            if (StraightRunActive) { StepStraightRun(Time.fixedDeltaTime); return; }
            if (m_SteerBypass) { if (m_SteerHasTarget) Column.SnapTo(m_SteerTarget * Column.LockDeg); }
            else if (m_SteerDirect) Column.SnapTo(m_SteerTarget * Column.LockDeg);   // PC wheel: the player's hands are the hand model (ADR 0263)
            else Column.Step(Time.fixedDeltaTime, m_SteerTarget * Column.LockDeg, m_SteerHandsOn, (float)m.SpeedForward * 3.6f, (float)m.AligningTorqueTotal);
            var input = vehicle.Input;
            input.Steer = Column.Normalized;
            vehicle.Input = input;
            Wheel.FollowColumn(Column.Normalized);
        }

        /// <summary>Force feedback from the physics of the last step (ADR 0263): steered-axle aligning torque and loads.</summary>
        void StepPcWheelForceFeedback(VehicleModel m)
        {
            float loadL = 0f, loadR = 0f, lateral = 0f, texture = 0f;
            var tuning = PcWheel.ForceFeedback.Settings;
            var wheels = m.Wheels;
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                if (!w.Steered || !w.Contact) continue;
                // Mechanical trail shares the contact patch's remaining grip.
                double trail = w.Tire.Def.pneumaticTrail0;
                if (trail > 0) lateral -= (float)(w.AligningTorque / trail);
                float roughness = (SurfaceKind)w.SurfaceId switch
                {
                    SurfaceKind.Cobbles => tuning.cobbles,
                    SurfaceKind.Gravel => tuning.gravel,
                    SurfaceKind.Concrete => tuning.concrete,
                    _ => tuning.asphalt
                };
                texture += roughness * (float)w.Fz;
                if (w.Side < 0) loadL += (float)w.Fz; else loadR += (float)w.Fz;
            }
            bool driving = WheelDriving;
            PcWheel.StepForceFeedback(Time.fixedDeltaTime, driving, (float)m.SpeedForward, (float)m.AligningTorqueTotal,
                (float)m.Steering.Def.steeringRatio, loadL, loadR, lateral, texture, vehicle.TakeSteeringImpulse());
        }

        bool m_AppPaused;
        bool WheelDriving => m_SteerDirect && !m_AppPaused && Application.isFocused && !m_SteerBypass &&
            Time.timeScale > 0f && m_SettingsPanel == null && !Game.UI.Layout.UiFocus.HasModal;

        void LateUpdate() => PcWheel.UpdateOutput(vehicle != null && vehicle.Initialized && WheelDriving);
        void OnDisable() => PcWheel.Stop();
        void OnApplicationQuit() => PcWheel.Stop();

        void Update()
        {
            if (!vehicle.Initialized) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool start = pad != null && pad.startButton.wasPressedThisFrame && !InputBindingsPanel.ConsumedPadStart;
            bool rightClick = mouse != null && mouse.rightButton.wasPressedThisFrame &&
                !Game.UI.Navigation.FullMapView.IsOpen && !DockChoicePanel.IsOpen;
            if (m_Pause != null) m_Pause.SetCovered(m_PcSettings != null || m_SettingsPanel != null);
            if (!Game.Core.StartupGate.Active && (start || rightClick || (kb != null && kb.escapeKey.wasPressedThisFrame)))
                Back(start);
            if (m_AutoRecord) { m_AutoRecord = false; m_Recorder.StartRecording(); }
            if (!m_RouteDoneLogged && RouteDriver.Enabled && RouteDriver.Finished)
            {
                m_RouteDoneLogged = true;
                Debug.Log($"[GATE3] segment done t={(Time.time - m_StartTime).ToString("F1", CultureInfo.InvariantCulture)} s s={RouteDriver.Progress.ToString("F1", CultureInfo.InvariantCulture)}");
            }
            var m = vehicle.Model;
            var fb = new VehicleFeedback
            {
                ForwardSpeed = (float)m.SpeedForward,
                AligningTorque = (float)m.AligningTorqueTotal,
                RoadWheelAngleNormalized = (float)(m.Steering.Angle / m.Steering.MaxAngle),
                HandwheelLockDeg = Column.LockDeg,
                Position = vehicle.transform.position,
                Forward = vehicle.transform.forward,
            };
            // Review #131 P1-1: a settings panel / modal owns the pad, keyboard and wheel buttons (they navigate it), so
            // those sources give an empty intent - also in the frame the panel closes (the mixer holds one more sample).
            m_Mixer.MenuOpen = m_SettingsPanel != null || Game.UI.Layout.UiFocus.HasModal;
            var intent = m_Mixer.Sample(Time.deltaTime, fb);
            if (MainMenuScreen.Paused)
            {
                Game.Core.AudioCues.HornHeld = false;
                return;
            }
            bool menuGate = m_Mixer.MenuGateActive;
            m_SteerBypass = Autopilot.Enabled || RouteDriver.Enabled || StraightRunActive;
            m_SteerHasTarget = intent.SteerActive;
            m_SteerTarget = intent.SteerActive ? Mathf.Clamp(intent.Steer, -1f, 1f) : 0f;
            m_SteerHandsOn = intent.SteerActive && intent.HandsOn;
            m_SteerDirect = intent.SteerActive && intent.DirectSteer;
            if (!m_SteerBypass) m_InputLog.Observe(Time.unscaledTime, intent, vehicle.SpeedKmh, Column.AngleDeg);
            if (m_Rig.mode != m_LoggedCamMode) { m_LoggedCamMode = m_Rig.mode; m_InputLog.Event(Time.unscaledTime, k_CamModeEvents[(int)m_LoggedCamMode]); }
            m_InputLog.TryFlush(Time.unscaledTime, intent.Throttle < 0.01f && intent.Brake < 0.01f && !intent.SteerActive);   // batched; allocates only on that frame
            // Camera (C / top face button), pad look-around and pad horn come from the rebindable actions of PcInputBridge
            // (ADR 0264, one source). It disables the fixed-key Keyboard source; until it is installed C still works here.
            if (!menuGate && Keyboard.Enabled && kb != null && kb.cKey.wasPressedThisFrame) m_Rig.NextMode();   // C: cab → chase → orbit
            Game.Core.AudioCues.HornHeld = !menuGate && Keyboard.Enabled && kb != null && kb.kKey.isPressed;   // horn (ADR 0142); PcInputBridge ORs the rebindable Horn action in after this
            ApplyCommands(intent);
            UpdateTurnSignals(intent, fb.RoadWheelAngleNormalized);

            var input = vehicle.Input;
            input.Throttle = intent.Throttle;
            input.Brake = intent.Brake;
            // input.Steer is written by the steering column in FixedUpdate (ADR 0058).
            input.Selector = m_Selector;
            input.ParkingBrake = m_Parking;
            input.ManualMode = m_Manual;
            input.RetarderLever = m_Lever;
            input.BrakeCruiseKmh = m_CruiseKmh;
            if (intent.ShiftDelta > 0) input.ShiftUp = true;
            if (intent.ShiftDelta < 0) input.ShiftDown = true;
            vehicle.Input = input;

            // Coupling happened inside the solver (jaw locked while armed).
            var fw = vehicle.Combination.FifthWheel;
            if (fw.CouplingEvents != m_CouplingEvents)
            {
                if (fw.CouplingEvents > m_CouplingEvents) { Flash("Naczepa podpięta. Podnieś podpory i zwolnij hamulec postojowy."); m_Rig.SetCombination(true); }
                m_CouplingEvents = fw.CouplingEvents;
            }

            // Extra cameras: mirrors only in the cab view; reversing view while in R (or forced on).
            RenderTextureMirror.GlobalEnabled = m_Rig.mode == CameraMode.Cab;
            RenderTextureMirror.ForceRender = MirrorInsetsOn;
            bool wideEnabled = HudPreferences.Current.MirrorWide;
            if (m_WideL != null) m_WideL.SetCaptureEnabled(wideEnabled);
            if (m_WideR != null) m_WideR.SetCaptureEnabled(wideEnabled);
            RenderTextureMirror.ForceWide = wideEnabled && MirrorInsetsOn && m_Hud != null && m_Hud.WideMirrorWindows;
            // ADR 0312: inside class II mirror pans with the trailer (FifthWheel.Articulation < 0 = left turn).
            RenderTextureMirror.TrailerArticulationLeftDeg = vehicle.Initialized && vehicle.Coupled && vehicle.Combination != null
                ? -(float)(vehicle.Combination.FifthWheel.Articulation * MathUtil.Rad2Deg) : 0f;
            bool rev = m_Selector == GearSelector.Reverse || m_ReverseCamForced;
            var want = !rev ? null : (vehicle.Coupled && m_TrailerCam != null ? m_TrailerCam : m_TractorCam);
            if (m_ActiveRevCam != want)
            {
                if (m_ActiveRevCam != null) m_ActiveRevCam.Active = false;
                m_ActiveRevCam = want;
                if (want != null) want.Active = true;
            }
        }

        void UpdateTurnSignals(in DriverIntent intent, float roadWheelNorm)
        {
            if (intent.TurnSignal != TurnSignalRequest.None)
            {
                Signals.Request(intent.TurnSignal);
                Flash(Signals.Lever == 0 ? "Kierunkowskaz: wył." : Signals.Lever == 2 ? "Światła awaryjne" : Signals.Lever < 0 ? "Kierunkowskaz: lewy" : "Kierunkowskaz: prawy");
            }
            int edge = Signals.Step(Time.deltaTime, roadWheelNorm);
            if (m_Audio != null) m_Audio.OnFlasherEdge(edge);
            if (m_Lights == null) vehicle.TryGetComponent(out m_Lights);   // ADR 0244: no editor fake-null alloc while missing (graybox)
            if (m_Lights != null) { m_Lights.indicatorLever = Signals.Lever; m_Lights.flasherLit = Signals.Lit; }
        }

        void ApplyCommands(in DriverIntent intent)
        {
            switch (intent.Selector)
            {
                case SelectorRequest.Drive:
                    m_Selector = AmtController.CabSelector(m_Selector, GearSelector.Drive, vehicle.Model.SpeedForward);
                    break;
                case SelectorRequest.Neutral: m_Selector = GearSelector.Neutral; break;
                case SelectorRequest.Reverse:
                    m_Selector = AmtController.CabSelector(m_Selector, GearSelector.Reverse, vehicle.Model.SpeedForward);
                    break;
            }
            if (intent.ToggleParkingBrake) { m_Parking = !m_Parking; Flash(m_Parking ? "Hamulec postojowy: ZACIĄGNIĘTY" : "Hamulec postojowy: zwolniony"); }
            if (intent.ToggleManual && m_Selector == GearSelector.Drive) { m_Manual = !m_Manual; Flash(m_Manual ? "Skrzynia: tryb ręczny (−/+)" : "Skrzynia: tryb automatyczny"); }
            if (intent.ShiftDelta != 0 && m_Selector == GearSelector.Drive && !m_Manual) { m_Manual = true; Flash("Skrzynia: tryb ręczny (−/+)"); }
            if (intent.Selector == SelectorRequest.Drive && intent.ShiftDelta == 0 && !intent.ToggleManual) m_Manual = false;

            if (intent.RetarderDelta != 0)
            {
                m_Lever = Mathf.Clamp(m_Lever + intent.RetarderDelta, 0, m_LeverMax);
                Flash(m_Lever == 0 ? "Hamulce zwalniające: wył." : m_Lever == 1 ? "Hamulec silnikowy" : "Zwalniacz, stopień " + (m_Lever - 1).ToString(CultureInfo.InvariantCulture) + " + hamulec silnikowy");
            }
            if (intent.ToggleBrakeCruise)
            {
                float v = Mathf.Abs(vehicle.SpeedKmh);
                if (m_CruiseKmh > 0f) { m_CruiseKmh = 0f; Flash("Tempomat zjazdu: wył."); }
                else if (v >= 10f) { m_CruiseKmh = Mathf.Round(v); Flash("Tempomat zjazdu: " + m_CruiseKmh.ToString("F0", CultureInfo.InvariantCulture) + " km/h"); }
                else Flash("Tempomat zjazdu: jedź co najmniej 10 km/h");
            }
            if (intent.ToggleReverseCamera) { m_ReverseCamForced = !m_ReverseCamForced; Flash(m_ReverseCamForced ? "Kamera cofania: zawsze" : "Kamera cofania: przy biegu R"); }
            if (intent.ToggleCoupling) ToggleCoupling();
            if (intent.ToggleLandingGear) ToggleLandingGear();
        }

        void ToggleCoupling()
        {
            var c = vehicle.Combination;
            if (vehicle.Trailer == null) { Flash("Brak naczepy (Zestaw…)"); return; }
            if (c.Coupled)
            {
                if (c.Uncouple()) { Flash("Siodło otwarte, naczepa odpięta (hamulec naczepy zaciągnięty)"); m_Rig.SetCombination(false); }
                else Flash(c.CanReleaseAtSpeed ? "Najpierw opuść podpory naczepy." : "Zatrzymaj zestaw przed odpięciem naczepy.");
                return;
            }
            c.CouplingArmed = !c.CouplingArmed;
            Flash(c.CouplingArmed ? "Szczęki siodła gotowe: cofaj powoli pod naczepę" : "Szczęki siodła: nieaktywne");
        }

        void ToggleLandingGear()
        {
            if (vehicle.Trailer == null) return;
            var t = vehicle.Trailer.Model;
            t.LandingGearDown = !t.LandingGearDown;
            Flash(t.LandingGearDown ? "Opuszczanie podpór naczepy" : "Podnoszenie podpór naczepy");
        }

        void ToggleMirrorInsets()
        {
            if (Controls == null) return;
            Controls.mirrorInsets = !Controls.mirrorInsets;
            Controls.Save();
            Controls.Log("mirrors-toggle");
        }

        bool MirrorInsetsOn => Controls != null && Controls.mirrorInsets && m_Rig != null && m_Rig.mode == CameraMode.Cab;

        readonly StringBuilder m_CouplingText = new StringBuilder(160);
        string m_LastCouplingText;

        string CouplingStatus()
        {
            if (vehicle.Trailer == null || !vehicle.Initialized) return "";
            var ci = CultureInfo.InvariantCulture;
            var t = vehicle.Trailer.Model;
            var lg = t.Def.landingGear;
            float legs = Mathf.Clamp01((float)((t.LandingGearFootY - lg.raisedFootY) / (lg.loweredFootY - lg.raisedFootY)));

            var text = m_CouplingText;
            text.Clear();
            var c = vehicle.Combination;
            if (c.Coupled)
                text.Append("Naczepa podpięta · przegub ").AppendNumber(c.FifthWheel.Articulation * MathUtil.Rad2Deg, "+0;-0", ci)
                    .Append("° · podpory ");
            else
                text.Append("Naczepa odpięta (podpory ");

            if (legs >= 0.99f) text.Append("opuszczone");
            else if (legs <= 0.01f) text.Append("podniesione");
            else text.AppendNumber(legs * 100f, "F0", ci).Append(" %");

            if (!c.Coupled)
            {
                // Kingpin relative to the jaw in the tractor frame (x right, z forward).
                Vector3 jaw = vehicle.transform.TransformPoint(vehicle.Model.Def.fifthWheel.position.ToUnity());
                Vector3 kp = vehicle.Trailer.transform.TransformPoint(t.KingpinLocal.ToUnity());
                Vector3 d = vehicle.transform.InverseTransformDirection(kp - jaw);
                // While armed, use the offset the fifth wheel actually guides on (R5 throat).
                var oj = c.FifthWheel.OpenJawOffset;
                if (c.CouplingArmed && (oj.x != 0 || oj.y != 0 || oj.z != 0)) d = oj.ToUnity();
                text.Append(") · sworzeń ").AppendNumber(d.z < 0 ? -d.z : d.z, "F2", ci)
                    .Append(d.z < 0 ? " m za siodłem" : " m przed siodłem").Append(", ");
                if (Mathf.Abs(d.x) < 0.005f) text.Append("na osi");
                else text.AppendNumber(Mathf.Abs(d.x) * 100f, "F0", ci).Append(d.x > 0 ? " cm w prawo" : " cm w lewo");
                text.Append(", wys. ").AppendNumber(d.y * 100f, "+0;-0", ci)
                    .Append(" cm · szczęki ").Append(c.CouplingArmed ? "GOTOWE" : "nieaktywne");
            }

            if (!text.ContentEquals(m_LastCouplingText)) m_LastCouplingText = text.ToString();
            return m_LastCouplingText;
        }

        void OnApplicationPause(bool paused)
        {
            m_AppPaused = paused;
            if (!paused) return;
            m_InputLog?.Flush(Time.unscaledTime);
            Gyro.Suspend();
            Touch.ThrottleRaw = 0f;
            Touch.BrakeRaw = 0f;
            Wheel.PointerUp();
            PcWheel.Stop();   // no force left on the rim while the game is not running (ADR 0263)
        }

        void OnDestroy() { m_InputLog?.Flush(Time.unscaledTime); PcWheel.Dispose(); }

        void OnApplicationFocus(bool focus) { if (!focus) PcWheel.Stop(); }
    }
}
