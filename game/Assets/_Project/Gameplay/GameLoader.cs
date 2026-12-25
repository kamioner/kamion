using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Game.Core;
using Game.Core.Navigation;
using Game.Platform;
using Game.Telemetry;
using Game.UI;
using Game.UI.CabDisplays;
using Game.World.Streaming;
using TruckSim.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// The way from the menu to the first metre (dzial silnik, docs/studio/silnik.md): shows <see cref="LoadingScreen"/> at once,
    /// loads the scene in the background, parses the map data on worker threads, builds the drive over several frames
    /// (<see cref="DrivingLabBootstrap.StepStart"/>), waits for a saved course, the first neighbour tiles, the ground under the
    /// truck and a steady picture, and only then gives the player the view, the sound and the controls. Any failure ends in the
    /// start menu with a sentence for the player. Every step is one <c>[STARTUP]</c> log line.
    /// Launch argument <c>-loader 0</c> = the old direct scene load (A/B measurement).
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public sealed class GameLoader : MonoBehaviour
    {
        // All limits and weights: WORKING_VALUE. Weights = share of the bar, to be set from the [STARTUP] lines of real runs.
        const double ReadStallS = 90, DataLimitS = 10, BuildStallS = 60, CourseLimitS = 35, TilesLimitS = 15, GroundStallS = 10, PictureLimitS = 5;
        const double TilesSettleS = 0.6;      // the streamer decides every fraction of a second: give it time to ask for the first tiles
        const double CourseAskS = 3;          // a drive without a navigation position has no course to wait for
        const float HiddenActivationMs = 25f; // per frame for new tiles while nobody sees the frames (driving: the streamer's own value)
        const int SteadyCount = 10;
        const double SteadyMs = 50, AfterRevealS = 5;

        static GameLoader s_Current;

        /// <summary>True from the menu choice to the moment the player gets the controls (or the menu is back).</summary>
        public static bool Loading => s_Current != null && !s_Current.m_Revealed;

        string m_Scene, m_Region;
        LoadingScreen m_Screen;
        StartupQueue m_Queue;
        AsyncOperation m_Op;
        DrivingLabBootstrap m_Lab;
        ThreadPriority m_Priority;
        bool m_PriorityRaised, m_Scripted, m_SceneActive, m_Returning, m_Revealed;
        int m_FirstFrame;
        readonly SteadyFrames m_Steady = new SteadyFrames(SteadyCount, SteadyMs);
        StartupFrameTally m_After;
        WorldStreamer m_Hurried;
        float m_StreamBudgetMs;
        readonly List<Job> m_Jobs = new List<Job>();

        /// <summary>One resource read in the background and, when it is data, parsed on a worker thread.</summary>
        sealed class Job
        {
            public string Path;
            public ResourceRequest Request;
            public Func<TextAsset, Func<object>> Parser;   // main thread: copies the bytes; the result runs on a worker
            public Task<object> Task;
            public UnityEngine.Object Held;                // keeps the asset loaded until the drive uses it
            public bool Done;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Current = null;

        /// <summary>Loads a drive scene. <paramref name="place"/> = name for the player; <paramref name="region"/> = catalog
        /// region id whose map data can be prepared ("" = none).</summary>
        public static void Load(string scene, string place, string region = "")
        {
            if (Loading) return;   // second click
            var platform = PlatformServices.Create();
            if (platform.GetLaunchArgument("loader") == "0")
            {
                SceneManager.LoadScene(scene);
                return;
            }
            if (s_Current != null) Destroy(s_Current.gameObject);   // still counting the frames of the previous drive
            var go = new GameObject("GameLoader");
            DontDestroyOnLoad(go);
            s_Current = go.AddComponent<GameLoader>();
            s_Current.Begin(scene, place, region, !string.IsNullOrEmpty(platform.GetLaunchArgument("autopilot")));
        }

        void Begin(string scene, string place, string region, bool scripted)
        {
            m_Scene = scene;
            m_Region = region ?? "";
            m_Scripted = scripted;
            m_FirstFrame = Time.frameCount;
            StartupPrepared.Clear();
            StartupGate.Open();
            PcFrameMetricsRecorder.MarkRegionLoadStart();
            m_Screen = LoadingScreen.Create(null, string.IsNullOrEmpty(place) ? LoadingTexts.DefaultPlace : place);
            m_Screen.transform.SetParent(transform, false);
            SceneManager.sceneLoaded += OnSceneLoaded;
            m_Queue = new StartupQueue(new[]
            {
                new StartupStep("read", LoadingTexts.Read, 50, ReadStallS, true, BeginRead, PollRead),
                new StartupStep("data", LoadingTexts.Read, 5, DataLimitS, false, null, _ => PumpJobs()),
                new StartupStep("build", LoadingTexts.Build, 20, BuildStallS, true, BeginBuild, _ => m_Op.isDone && m_SceneActive ? 1 : 0),
                new StartupStep("session", LoadingTexts.Session, 8, BuildStallS, true, FindDrive, _ => m_Lab == null || m_Lab.StepStart() ? 1 : 0.5),
                new StartupStep("course", LoadingTexts.Course, 4, CourseLimitS, false, HurryTiles, PollCourse),
                new StartupStep("tiles", LoadingTexts.Tiles, 8, TilesLimitS, false, null, PollTiles),
                new StartupStep("ground", LoadingTexts.Ground, 2, GroundStallS, true, null, _ => PollGround()),
                new StartupStep("picture", LoadingTexts.Ground, 3, PictureLimitS, false, null, _ => m_Steady.Add(Time.unscaledDeltaTime * 1000.0)),
            }, r => Debug.Log(r.ToString()));
            m_Screen.Show(0f, m_Queue.Label);
            Debug.Log($"[STARTUP] begin scene={scene} region={m_Region} scripted={m_Scripted} t={Time.realtimeSinceStartup.ToString("F2", CultureInfo.InvariantCulture)}s");
        }

        void Update()
        {
            if (m_Returning) return;
            if (m_Revealed) { CountAfterReveal(); return; }
            if (Time.frameCount <= m_FirstFrame) return;   // the screen is drawn once before any work
            var state = m_Queue.Tick(Time.realtimeSinceStartupAsDouble);
            if (m_Returning) return;
            if (state == StartupState.Failed) { Fail(); return; }
            m_Screen.Show((float)m_Queue.Progress, m_Queue.Label);
            if (state == StartupState.Done) Reveal();
        }

        // ------------------------------------------------------------------ steps

        void BeginRead()
        {
            if (!Application.CanStreamedLevelBeLoaded(m_Scene)) throw new LoadException(LoadingTexts.NotInBuild, "scene not in the build: " + m_Scene);
            m_Priority = Application.backgroundLoadingPriority;
            m_PriorityRaised = true;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            // Before the scene: Unity finishes asynchronous loads in order and the scene waits at 90 %.
            if (m_Region.Length > 0)
            {
                AddData(RouteGraph.ResourceFolder + m_Region + RouteGraph.ResourceSuffix, a => { var b = a.bytes; return () => RouteGraph.Parse(b); });
                AddData(NavMapData.ResourceFolder + m_Region, a => { var b = a.bytes; return () => NavMapData.Parse(b); });
                AddData(TileGraph.ResourcePath, a => { string s = a.text; return () => TileGraph.FromJson(s); });
                AddData(RouteLinks.ResourcePath, a => { string s = a.text; return () => JsonUtility.FromJson<RouteLinksData>(s); });
                m_Jobs.Add(new Job { Path = NavVoiceBank.ResourcePath, Request = Resources.LoadAsync<NavVoiceBank>(NavVoiceBank.ResourcePath) });
            }
            m_Jobs.Add(new Job { Path = VehicleAudioLibrary.ResourcePath, Request = Resources.LoadAsync<VehicleAudioLibrary>(VehicleAudioLibrary.ResourcePath) });
            m_Op = SceneManager.LoadSceneAsync(m_Scene, LoadSceneMode.Single);
            if (m_Op == null) throw new LoadException(LoadingTexts.ReadFailed, "LoadSceneAsync returned null");
            m_Op.allowSceneActivation = false;
        }

        void AddData(string path, Func<TextAsset, Func<object>> parser) =>
            m_Jobs.Add(new Job { Path = path, Request = Resources.LoadAsync<TextAsset>(path), Parser = parser });

        double PollRead(double _)
        {
            PumpJobs();
            return m_Op.progress >= 0.9f ? 1 : m_Op.progress / 0.9;   // Unity stops at 0.9 until the activation is allowed
        }

        /// <summary>Moves finished reads on to the workers and finished results to <see cref="StartupPrepared"/>; returns the finished
        /// part. A missing or broken file is left to the ordinary loader, which reports it as before.</summary>
        double PumpJobs()
        {
            int done = 0;
            foreach (var j in m_Jobs)
            {
                if (!j.Done && j.Task == null && j.Request.isDone)
                {
                    j.Held = j.Request.asset;
                    if (j.Parser == null || j.Held == null) j.Done = true;
                    else
                    {
                        var work = j.Parser((TextAsset)j.Held);
                        Resources.UnloadAsset(j.Held);
                        j.Held = null;
                        j.Task = Task.Run(work);
                    }
                }
                else if (!j.Done && j.Task != null && j.Task.IsCompleted)
                {
                    j.Done = true;
                    if (j.Task.Status == TaskStatus.RanToCompletion) StartupPrepared.Put(j.Path, j.Task.Result);
                    else Debug.LogWarning("[STARTUP] not prepared, the drive reads it itself: " + j.Path + ": " + j.Task.Exception?.GetBaseException().Message);
                }
                if (j.Done) done++;
            }
            return m_Jobs.Count == 0 ? 1 : (double)done / m_Jobs.Count;
        }

        void BeginBuild()
        {
            RestorePriority();   // the streamer of the new scene remembers the value it finds
            AudioListener.pause = true;   // no engine behind the loading screen
            StartupGate.MarkStart();
            m_Op.allowSceneActivation = true;
        }

        void FindDrive()
        {
            StartupGate.MarkStart();
            var scene = SceneManager.GetActiveScene();
            foreach (var lab in FindObjectsByType<DrivingLabBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (lab.gameObject.scene == scene) m_Lab = lab;
            if (m_Lab == null) return;   // a scene without a truck (started by name): nothing more to prepare
            if (m_Lab.StartFailed) return;   // no free place (ADR 0277): the drive already asked for the menu, with its own message
            // An exception in Awake is only logged by Unity: the drive then never reports that it was placed.
            if (!m_Lab.Placed) throw new LoadException(LoadingTexts.SessionFailed, "the drive did not finish its Awake (see the exception above)");
        }

        /// <summary>Behind the screen the streamer may use whole frames; <see cref="Release"/> gives it back its driving values.</summary>
        void HurryTiles()
        {
            m_Hurried = WorldStreamer.Active;
            if (m_Hurried == null) return;
            m_StreamBudgetMs = m_Hurried.activationBudgetMs;
            m_Hurried.activationBudgetMs = Mathf.Max(m_StreamBudgetMs, HiddenActivationMs);
            Application.backgroundLoadingPriority = ThreadPriority.High;
        }

        double PollCourse(double seconds)
        {
            if (m_Lab == null || m_Scripted || WorldStreamer.Active == null || !m_Lab.TryGetComponent(out NavStreamFollower nav) || !nav.enabled) return 1;
            if (nav.RestoringCourse) return 0.5;   // the truck still has to move to its saved place
            return nav.CourseChecked || seconds >= CourseAskS ? 1 : 0;
        }

        double PollTiles(double seconds)
        {
            var ws = WorldStreamer.Active;
            if (m_Lab == null || m_Scripted || ws == null || ws.Graph == null || ws.Policy == null) return 1;
            if (seconds < TilesSettleS) return 0;
            int busy = 0, ready = 0;
            for (int i = 0; i < ws.Graph.Count; i++)
            {
                var s = ws.Policy.StateOf(i);
                if (s == TileState.Ready) ready++;
                else if (s == TileState.Loading || s == TileState.Activating) busy++;
            }
            return busy == 0 ? 1 : (double)ready / (ready + busy);
        }

        double PollGround()
        {
            if (m_Lab == null) return 1;
            var v = m_Lab.vehicle;
            if (v == null || !v.Initialized || !v.isActiveAndEnabled || Camera.allCamerasCount == 0) return 0;
            var p = v.transform.position;
            return Gate3Cameras.TryGroundY(p.x, p.z, p.y + 3f, m_Lab.OwnRoots, out _) ? 1 : 0;
        }

        // ------------------------------------------------------------------ end

        void Reveal()
        {
            m_Revealed = true;
            Release();
            PcFrameMetricsRecorder.MarkDrivingReady();
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[STARTUP] ready scene={0} total={1:F2}s worst-hidden={2:F0}ms t={3:F2}s",
                m_Scene, m_Queue.ElapsedS, m_Queue.WorstFrameMs, Time.realtimeSinceStartup));
            m_FirstFrame = Time.frameCount;
        }

        void CountAfterReveal()
        {
            if (Time.frameCount <= m_FirstFrame + 1) return;   // that delta is the last hidden frame
            m_After.Add(Time.unscaledDeltaTime * 1000.0);
            if (m_After.Seconds < AfterRevealS) return;
            Debug.Log(m_After.ToString());
            Destroy(gameObject);
        }

        void Fail()
        {
            var known = m_Queue.Error as LoadException;
            string message = known != null ? known.PlayerMessage : LoadingTexts.FailureOf(m_Queue.FailedStep);
            Debug.LogError("[STARTUP] failed stage=" + m_Queue.FailedStep + " scene=" + m_Scene + ": " + m_Queue.Error);
            ReturnToMenu(message);
        }

        void ReturnToMenu(string message)
        {
            m_Returning = true;
            // The menu choice may still be waiting for the scene that failed.
            StartRequest.ConsumeRegion();
            StartRequest.ConsumeLighting();
            StartRequest.SetStartFailure(message);
            m_Screen.Show((float)m_Queue.Progress, LoadingTexts.Returning);
            if (!Application.CanStreamedLevelBeLoaded(StartSafetyTexts.MenuScene)) { Destroy(gameObject); return; }
            // A synchronous load also completes the pending scene (it may appear for a moment behind this screen), then Boot replaces it.
            SceneManager.LoadScene(StartSafetyTexts.MenuScene);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (scene.name == StartSafetyTexts.MenuScene)
            {
                // Back in the menu: this loader failed, or the drive refused its start (ADR 0277), or the player left early.
                m_Returning = true;
                Release();
                Destroy(gameObject);
                return;
            }
            m_SceneActive = true;
        }

        void RestorePriority()
        {
            if (!m_PriorityRaised) return;
            m_PriorityRaised = false;
            Application.backgroundLoadingPriority = m_Priority;
        }

        void Release()
        {
            RestorePriority();
            if (m_Hurried != null && m_Hurried.isActiveAndEnabled)   // a destroyed streamer restored the priority itself
            {
                m_Hurried.activationBudgetMs = m_StreamBudgetMs;
                Application.backgroundLoadingPriority = m_Hurried.loadingPriority;
            }
            m_Hurried = null;
            if (StartupGate.Active)
            {
                StartupGate.Close();
                AudioListener.pause = false;
            }
            StartupPrepared.Clear();
            m_Jobs.Clear();
            if (m_Screen != null) Destroy(m_Screen.gameObject);
            m_Screen = null;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (s_Current != this) return;
            Release();
            s_Current = null;
        }

        sealed class LoadException : Exception
        {
            public readonly string PlayerMessage;
            public LoadException(string playerMessage, string detail) : base(detail) => PlayerMessage = playerMessage;
        }
    }

    /// <summary>Player texts of the loading screen (Polish), one table as <see cref="StartSafetyTexts"/>.</summary>
    public static class LoadingTexts
    {
        public const string DefaultPlace = "Wczytywanie";
        public const string Read = "Wczytuję mapę";
        public const string Build = "Ustawiam drogi, domy i drzewa";
        public const string Session = "Przygotowuję ciężarówkę";
        public const string Course = "Sprawdzam zapisany kurs";
        public const string Tiles = "Wczytuję najbliższą okolicę";
        public const string Ground = "Zaraz ruszamy";
        public const string Returning = "Wracam do menu";

        public const string NotInBuild = "Tego miejsca nie ma w tej wersji gry. Wybierz inne.";
        public const string ReadFailed = "Nie udało się wczytać mapy. Spróbuj ponownie lub wybierz inne miejsce.";
        public const string SessionFailed = "Nie udało się przygotować ciężarówki. Spróbuj ponownie.";
        public const string GroundFailed = "Nie udało się przygotować drogi w tym miejscu. Wybierz inne.";

        public static string FailureOf(string step) =>
            step == "session" ? SessionFailed : step == "ground" ? GroundFailed : ReadFailed;
    }
}
