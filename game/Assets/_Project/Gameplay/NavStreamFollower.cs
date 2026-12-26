using System.Collections.Generic;
using Game.Core.Navigation;
using Game.UI.CabDisplays;
using Game.UI.Driving;
using Game.UI.Navigation;
using Game.UI.Skins.MainMenu;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// ADR 0300: keeps the GPS (<see cref="NavigationService"/>: HUD minimap, full map) and the cab navigation screen on
    /// the streamed tile under the truck. Before it the GPS stayed on the start region: after the first origin rebase
    /// the truck was measured in the start region's frame, and once that region was unloaded (its root destroyed) in the
    /// world frame - the minimap showed the start region's streets around a wrong point and nothing under the truck
    /// (owner's run Bialystok -> Tykocin, s24).
    /// - Switch: when the truck is <see cref="switchInsideM"/> inside another tile (hysteresis at the seam), or at once
    ///   when the region the GPS measures in lost its frame. Frame = the tile's region root
    ///   (<see cref="WorldStreamer.FrameOf"/>), which every origin rebase moves together with the truck - no offset.
    /// - Neighbours: every other Ready tile with a map is drawn around the current one, moved by its origin difference.
    /// Checks every <see cref="intervalS"/>; allocation only on a switch / a change of the resident set (tile events).
    /// No streaming (single region, DrivingLab) = does nothing.
    /// ADR 0302: also starts the multi-tile GPS trip (<see cref="NavTrip"/>, Resources/Nav/nav_trips.json) once the GPS
    /// stands in a tile: destination = <c>-route_to</c> when given, else the one chosen last in the map (PlayerPrefs
    /// <see cref="NavigationService.TripPref"/>), else <see cref="WorldStreamer.routeDestination"/> (default tykocin).
    /// The map UI's destination button goes through <see cref="NavigationService.RequestTrip"/> to <see cref="StartTrip"/>.
    /// </summary>
    public sealed class NavStreamFollower : MonoBehaviour
    {
        public NavigationService nav;
        public CabScreens screens;
        public Transform vehicle;
        [Tooltip("Seconds between checks")] public float intervalS = 0.25f;
        [Tooltip("Metres the truck must be inside the next tile before the GPS switches to it (seam hysteresis, WORKING_VALUE)")]
        public float switchInsideM = 15f;

        float m_T;
        bool[] m_Drawn;            // Ready neighbour set drawn now (index = tile)
        readonly Dictionary<string, NavMapData> m_Maps = new Dictionary<string, NavMapData>();
        readonly List<NavMapData> m_Shifted = new List<NavMapData>();

        public int SwitchCount { get; private set; }
        /// <summary>ADR 0302: start the multi-tile trip automatically (tests switch it off).</summary>
        public bool autoTrip = true;
        bool m_TripTried;
        /// <summary>Loading screen (GameLoader): the saved course was looked for / the truck still waits to be put at its saved place.</summary>
        public bool CourseChecked => m_TripTried || !autoTrip;
        public bool RestoringCourse => m_Restoring != null;
        DeliveryResumeAdapter m_Resume;
        internal DeliveryRecovery.Binding ActiveTerms => m_Resume?.Terms;
        NavTrip m_CargoTrip;
        string m_ResumeError;
        readonly DeliverySaveStatus m_Save = new DeliverySaveStatus();
        DrivingHud m_SaveHud;
        string m_LastNotice;
        Game.Core.DriveCheckpoint m_Point;
        DeliveryFlow m_Restoring;
        DeliveryRecovery.Binding m_Binding;
        float m_WaitUntil;
        float m_LogT = -1f;
        bool m_ArrivedLogged;
        /// <summary>ADR 0302 evidence: launch argument <c>-nav_log &lt;s&gt;</c> logs the GPS state every s seconds
        /// ([NAV] status: tile, leg, remaining, ETA, on route) - allocates a log line, so only when asked.</summary>
        public float logEveryS = -1f;
        NavTripsData m_Trips;
        NavTripsData m_Jobs;
        public CompanyProfile.Store Companies { get; private set; }
        public CompanyProfile ActiveProfile => Companies?.Active;
        public OfferAcceptance Offers { get; private set; }
        IEnumerator<NavTrip> m_OfferSearch;
        readonly Dictionary<string, NavTrip> m_OfferPlans = new Dictionary<string, NavTrip>();
        readonly List<string> m_ChoiceIds = new List<string>(), m_ChoiceLabels = new List<string>();
        // WORKING_VALUE: synthetic parked trace peaks at 15.01 mm and 0.081 degrees (rounded up).
        // Always compare to the scan origin so small steps cannot accumulate into a departure.
        const float OfferPositionToleranceM = 0.02f;
        const float OfferHeadingToleranceDeg = 0.1f;
        readonly List<NavTripData> m_OfferCandidates = new List<NavTripData>();
        double m_OfferAnchorX, m_OfferAnchorY;
        string m_OfferTrailer;
        Vector2 m_OfferStart;
        string m_OfferRegion, m_OfferPreset;
        float m_OfferHeading;
        TruckLimits m_OfferLimits;
        internal decimal? AgreedPln => m_Resume?.AgreedPln;
        /// <summary>The company save was read and an unfinished delivery, if any, is back on the road.</summary>
        public bool Settled => m_TripTried && m_Restoring == null && m_ResumeError == null;
        public string CurrentTile => nav != null ? nav.regionId : "";

        public static NavStreamFollower Install(GameObject host, NavigationService nav, CabScreens screens, Transform vehicle)
        {
            if (host == null || nav == null) return null;
            if (!host.TryGetComponent(out NavStreamFollower f)) f = host.AddComponent<NavStreamFollower>();
            f.nav = nav; f.screens = screens; f.vehicle = vehicle;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-nav_log" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) && s > 0f)
                    f.logEveryS = s;
            return f;
        }

        WorldStreamer m_Stream;
        NavTrip m_Selected;
        RoutePrefetch m_Plan;
        int m_FirstLeg, m_PathVersion, m_LastLeg;
        long m_Revision;

        void ClearPlan()
        {
            if (m_Plan != null && m_Stream != null)
                m_Stream.FollowLap(System.Array.Empty<string>());
            m_Plan = null;
        }

        WorldStreamer m_ResumeStream;

        void OnDisable()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Application.wantsToQuit -= SaveBeforeLeaving;
#endif
            if (m_ResumeStream != null) m_ResumeStream.CancelResume();
            ClearPlan();
            m_Selected = null;
        }

        void SyncPlan(WorldStreamer ws, NavTrip trip, bool planning, NavGuidance guide, float speed)
        {
            if (ws != m_Stream || trip != m_Selected)
            {
                ClearPlan();
                m_Stream = ws;
                m_Selected = trip;
                if (trip != null) m_Revision++;
            }
            // A delivery can outlive guidance. Release only our speculative route.
            if (ws == null || ws.Graph == null || trip == null || !guide.HasRoute || planning || trip.Failed ||
                !trip.PlanDone || trip.Current < 0 || trip.Combined == null)
            {
                ClearPlan();
                return;
            }

            int leg = trip.Current;
            // Compose starts at the current leg. A new path on the same leg is a reroute.
            if (m_Plan != null && (leg < m_LastLeg || leg > m_LastLeg + 1 ||
                (leg == m_LastLeg && trip.Combined.Version != m_PathVersion)))
            {
                ClearPlan();
                m_Revision++;
            }
            m_LastLeg = leg;
            m_PathVersion = trip.Combined.Version;
            var settings = ws.settings;
            if (m_Plan == null)
            {
                int count = trip.Legs.Length - leg;
                if (count < 2) return;
                var ids = new string[count];
                var lengths = new double[count - 1];
                for (int i = 0; i < count; i++)
                {
                    var part = trip.Legs[leg + i];
                    ids[i] = part.RegionId;
                    if (!part.Planned || part.Path == null || ws.Graph.IndexOf(ids[i]) < 0 ||
                        (i > 0 && ids[i] == ids[i - 1])) return;
                    if (i < lengths.Length) lengths[i] = part.Path.Length;
                }
                m_FirstLeg = leg;
                var ledger = new LoadCommitments((long)(settings.memoryBudgetMB * 1048576d));
                // WORKING_VALUE: one second between transient retries.
                m_Plan = new RoutePrefetch(ids, lengths, ledger,
                    new TileRetryGate(() => Time.realtimeSinceStartupAsDouble, 1));
                m_Plan.PlanRevision = m_Revision;
                ws.FollowRoute(m_Plan);
            }
            // The Ready cursor can lag the GPS. Due requires both visits to agree.
            const long safetyMs = 30000; // WORKING_VALUE: speculative head start over proximity
            m_Plan.UpdateProgress(leg - m_FirstLeg, guide.RouteS,
                guide.OnRoute ? speed : 0,
                (long)(settings.loadTimeS * 1000), (long)((settings.activationTimeS + settings.cookTimeS) * 1000), safetyMs);
        }

        void Update()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            StepChoices();
            SyncPlan(WorldStreamer.Active, nav != null ? nav.Trip : null, nav != null && nav.TripPlanning,
                nav != null ? nav.Guidance : default, nav != null ? nav.SpeedMs : 0);
            SyncCargoState();
            if (nav != null && nav.WithoutGps && !nav.GpsKeyInUse && Time.timeScale > 0 && !Game.UI.Layout.UiFocus.HasModal &&
                UnityEngine.InputSystem.Keyboard.current?.nKey.wasPressedThisFrame == true) EnableGps();
            if (!m_Save.Pending) SaveDelivery(WorldStreamer.Active, false);
            m_T -= Time.unscaledDeltaTime;
            if (m_T > 0f) return;
            m_T = intervalS;
            var ws = WorldStreamer.Active;
            if (ws != null && ws.Graph != null && nav != null && vehicle != null) Step(ws);
            if (logEveryS > 0f && nav != null && !m_ArrivedLogged && nav.Guidance.Arrived && nav.Trip != null && nav.Trip.Current + 1 == nav.Trip.Legs.Length)
            {
                // ADR 0345: one line when the last leg reports "Cel osiągnięty" (scripts/record-drive.ps1 stops the recording on it)
                m_ArrivedLogged = true;
                Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[NAV] arrived t={0:F1}s tile={1} trip={2} text='{3}'",
                    Time.unscaledTime, nav.regionId, nav.Trip.Id, NavText.Arrived));
            }
            if (logEveryS > 0f && nav != null && Time.unscaledTime >= m_LogT)
            {
                m_LogT = Time.unscaledTime + logEveryS;
                var gd = nav.Guidance;
                var t = nav.Trip;
                Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "[NAV] status t={0:F0}s tile={1} trip={2} leg={3}/{4} route={5} onRoute={6} remaining={7:F0} m eta={8:F0} s next={9:F0} m street='{10}' pos=({11:F1},{12:F1}) pathV={13}",
                    Time.unscaledTime, nav.regionId, t != null ? t.Id : "-", t != null ? t.Current + 1 : 0, t != null ? t.Legs.Length : 0,
                    gd.HasRoute, gd.OnRoute, gd.RemainingM, gd.RemainingSeconds, gd.Next >= 0 ? gd.NextM : -1f, nav.NameOf(nav.CurrentStreet),
                    nav.Position.x, nav.Position.y, nav.Path != null ? nav.Path.Version : -1));
            }
        }

        /// <summary>One check (public for tests).</summary>
        public void Step(WorldStreamer ws)
        {
            var g = ws.Graph;
            Vector3 p = vehicle.position;
            double x = ws.AnchorX + p.x, y = ws.AnchorY + p.z;
            int cur = g.TileAt(x, y);
            int navTile = g.IndexOf(nav.regionId);
            bool lost = nav.regionFrame == null;
            if (cur >= 0 && cur != navTile && ws.FrameOf(cur) != null &&
                (lost || navTile < 0 || InsideM(g.Tiles[cur], x, y) >= switchInsideM))
            {
                if (Switch(ws, navTile, cur)) navTile = cur;
            }
            else if (lost && navTile >= 0)
            {
                var fr = ws.FrameOf(navTile);
                if (fr != null) { nav.regionFrame = fr; if (screens != null) screens.regionFrame = fr; }
            }
            if (navTile >= 0) UpdateNeighbours(ws, navTile);
            if (autoTrip && nav.RefreshTripChoices == null) BindChoices(ws);
            if (!m_TripTried && autoTrip && navTile >= 0 && nav.HasPosition) { m_TripTried = true; ResumeCompany(ws); }
            if (m_Restoring != null) FinishResume(ws);
        }

        void SyncCargoState()
        {
            if (nav == null) return;
            var active = Offers?.Active;
            bool ongoing = active != null && active.Current != DeliveryFlow.Stage.Unloaded &&
                active.Current != DeliveryFlow.Stage.Abandoned;
            nav.ActiveCargoId = ongoing ? active.DefinitionId : null;
            bool memory = ongoing && active.WithoutGps;
            if (nav.WithoutGps == memory) return;
            nav.WithoutGps = memory;
            if (memory && TryGetComponent(out NavVoicePlayer player)) player.Stop();
        }

        void EnableGps()
        {
            var flow = Offers?.Active;
            if (flow == null || !flow.WithoutGps) return;
            try { flow.EnableGps(m_Resume.Profile.Ledger); }
            catch (System.Exception ex)
            {
                // Retry at the next save. Settlement also checks the live flow.
                Debug.LogWarning("[CAREER] GPS: " + ex.Message);
            }
            SyncCargoState();
            if (nav.Trip == null) RestoreCargoRoute(WorldStreamer.Active);
        }

        void ResumeError(System.Exception error, string hint = null)
        {
            if (m_ResumeStream != null) m_ResumeStream.CancelResume();
            m_ResumeStream = null;
            m_Restoring = null;
            m_ResumeError = string.IsNullOrEmpty(hint)
                ? "Nie można kontynuować kursu. Sprawdź zapis firmy i zestaw."
                : hint;
            nav.CargoOfferStatus = m_ResumeError;
            SaveError("Nie udało się wznowić kursu", error, RetryResume, note:
                hint ?? "Sprawdź zapis firmy i dostępność trasy.");
        }

        void RetryResume()
        {
            m_ResumeError = null;
            nav.CargoOfferStatus = null;
            m_CargoTrip = null;
            ResumeCompany(WorldStreamer.Active);
        }

        void EnsureDispatch()
        {
            Companies ??= new CompanyProfile.Store();
            if (m_Resume != null && m_Resume.Profile == Companies.Active) return;
            m_Resume = new DeliveryResumeAdapter(Companies, vehicle.GetComponent<VehicleBody>());
            Offers = m_Resume.Offers;
        }

        void ResumeCompany(WorldStreamer ws)
        {
            try
            {
                EnsureDispatch();
                if (Companies.Active != null)
                {
                    if (m_Resume.Read(out m_Point, out m_Restoring, out m_Binding))
                    {
                        if (m_Restoring.Current != DeliveryFlow.Stage.Unloaded &&
                            m_Restoring.Current != DeliveryFlow.Stage.Abandoned)
                        {
                            var job = m_Jobs?.Find(m_Binding.definition);
                            if (job?.tiles == null || job.tiles.Length <= m_Binding.leg ||
                                (!m_Binding.offRoute && job.tiles[m_Binding.leg] != m_Point.regionId) ||
                                !IsCargoTileAvailable(ws, m_Point.regionId) ||
                                job.cargoPreset != m_Binding.preset ||
                                !m_Jobs.DeliveryAvailable(job, job.tiles[0], id => IsCargoTileAvailable(ws, id)))
                                throw new System.IO.InvalidDataException("Brak zgodnej trasy lub ładunku.");
                            m_CargoTrip = CreateTrip(ws, job, true);
                            for (int i = 0; i <= m_Binding.leg; ++i) m_CargoTrip.SetCurrent(job.tiles[i]);
                            if (m_CargoTrip.Failed || m_CargoTrip.Current != m_Binding.leg)
                                throw new System.IO.InvalidDataException("Nieprawidłowy odcinek.");
                            if (nav.regionId != m_Point.regionId)
                                ws.FollowLap(new[] { nav.regionId, m_Point.regionId });
                        }
                        // WORKING_VALUE: allow the streamer to prepare the saved region.
                        m_WaitUntil = Time.unscaledTime + 30f;
                        return;
                    }
                }
                AutoStartTrip(ws);
            }
            catch (System.Exception ex) { ResumeError(ex); }
        }

        void FinishResume(WorldStreamer ws)
        {
            try
            {
                bool paid = m_Restoring.Current == DeliveryFlow.Stage.Unloaded ||
                    m_Restoring.Current == DeliveryFlow.Stage.Abandoned;
                int tile = ws.Graph.IndexOf(m_Point.regionId);
                if (!paid) m_ResumeStream = ws;
                if (CoupledTrailerId() == null || (!paid && !ws.PrepareResume(m_Point)))
                {
                    if (Time.unscaledTime < m_WaitUntil) return;
                    if (!paid && ws.FrameOf(tile) == null && !string.IsNullOrEmpty(m_Point.regionId))
                    {
                        const string hint = "Nie udało się wczytać miejsca postoju.";
                        ResumeError(new System.IO.InvalidDataException("Brak regionu " + m_Point.regionId), hint);
                        return;
                    }
                    throw new System.IO.InvalidDataException("Brak zestawu lub regionu.");
                }
                if (!paid && nav.regionId != m_Point.regionId && !Switch(ws, ws.Graph.IndexOf(nav.regionId), tile))
                    throw new System.IO.InvalidDataException("Nie można przełączyć GPS.");
                m_ResumeStream = null;
                m_Resume.Restore(ws, m_Point, m_Restoring, m_Binding);
                SyncCargoState();
                // Replay consumes sequence 0 (Coupled) and 1 (DockReached).
                // Observe resets TrailerPickup's counter for this newly bound flow.
                if (!paid && TryGetComponent(out TrailerPickup pickup))
                {
                    pickup.Observe(Offers);
                    if (m_Restoring.Current == DeliveryFlow.Stage.AtDock) pickup.NextSequence();
                }
                m_Restoring = null;
                if (paid) return;
                m_CargoTrip.Truck = nav.CurrentTruckLimits();
                nav.StartTrip(m_CargoTrip, ws.Graph.Tiles[tile].anchorX, ws.Graph.Tiles[tile].anchorY, remember: false);
                if (FullMapView.IsOpen) EnableGps();
                ClearPlan();
            }
            catch (System.Exception ex) { ResumeError(ex); }
        }

        internal PauseState PauseSnapshot()
        {
            var flow = Offers?.Active;
            bool delivery = flow != null && flow.Current != DeliveryFlow.Stage.Unloaded && flow.Current != DeliveryFlow.Stage.Abandoned;
            var trip = nav != null ? nav.Trip : null;
            var job = delivery ? m_Jobs?.Find(flow.DefinitionId) : null;
            string label = delivery ? job?.label ?? m_CargoTrip?.Label
                : trip?.Label ?? (nav != null && nav.HasPin ? "Punkt na mapie" : null);
            if (label == flow?.DefinitionId || label == trip?.Id) label = null;
            double? road = null, direct = null;
            if (nav != null && !nav.TripPlanning && nav.Guidance.HasRoute && nav.Guidance.OnRoute &&
                (!delivery || (trip != null && trip == m_CargoTrip && trip.Current >= 0 && !trip.Failed && trip.PlanDone)))
                road = nav.Guidance.RemainingM;
            // A detour or a manually chosen pin can replace the cargo route. Keep the actual delivery destination.
            var world = WorldStreamer.Active;
            if (job != null && world != null && vehicle != null)
            {
                var pos = vehicle.position;
                double dx = job.goalX - (world.AnchorX + pos.x), dy = job.goalY - (world.AnchorY + pos.z);
                direct = System.Math.Sqrt(dx * dx + dy * dy);
            }
            System.DateTime? saved = null;
            if (delivery)
            {
                try { saved = m_Resume?.LastCheckpoint(); }
                catch (System.Exception ex) { Debug.LogWarning("[NAV] checkpoint time: " + ex.Message); }
            }
            return new PauseState(delivery, label, road, direct, saved);
        }

        internal bool SavePending => m_Save.Pending && !m_Save.Deferred;

        // Persist the dock before paying. Once paid, Resolve promotes this checkpoint to Unloaded
        // even if the player exits before the physical release. No second checkpoint is needed.
        internal void SaveAtDock()
        {
            if (m_CargoTrip == null) return; // Standalone dock without a streamed route.
            if (!m_Resume.Save(WorldStreamer.Active, nav.regionId, m_CargoTrip.Current, true))
                throw new System.IO.InvalidDataException("Brak punktu przy rampie.");
            m_Save.Reset();
        }

        internal void PaymentRecorded() => m_CargoTrip = null;

        internal void SaveError(string title, System.Exception error, System.Action retry,
            bool canDefer = false, string note = null)
        {
            Debug.LogWarning("[SAVE] " + error.Message);
            m_Save.Fail(title, error, retry, canDefer, note);
        }

        void LateUpdate()
        {
            if (Game.Core.StartupGate.Active || MainMenuScreen.Paused) return;
            float now = Time.unscaledTime;
            m_Save.Tick(now);
            string notice = m_Save.Notice(now);
            if (notice != m_LastNotice)
            {
                m_LastNotice = notice;
                if (m_SaveHud == null) m_SaveHud = GetComponentInChildren<DrivingHud>(true);
                if (m_SaveHud != null) m_SaveHud.ShowSaveStatus(notice);
            }
            if (!m_Save.Pending || m_Save.Deferred || DockChoicePanel.IsOpen) return;
            if (FullMapView.IsOpen) FullMapView.HandleBack();
            if (Game.UI.Layout.UiFocus.HasModal) return;
            DockChoicePanel.OpenSave(m_Save.Title, m_Save.Note, "Spróbuj ponownie",
                m_Save.Retry, LeaveWithoutSave, m_Save.CanDefer ? DeferSave : (System.Action)null);
        }

        void DeferSave() => m_Save.Later(Time.unscaledTime);

        void LeaveWithoutSave()
        {
            if (TryGetComponent(out DrivingLabBootstrap lab)) lab.LeaveForMenu();
        }

        public bool SaveNow() => m_Restoring == null && SaveBeforeLeaving();

        internal bool SaveBeforeLeaving()
        {
            if (m_Save.Pending && !m_Save.CanDefer) return false;
            if (m_CargoTrip == null || m_Restoring != null || Offers?.Active == null) return !m_Save.Pending;
            return SaveDelivery(WorldStreamer.Active, true);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        void OnEnable() => Application.wantsToQuit += SaveBeforeLeaving;
#else
        void OnApplicationQuit() => SaveBeforeLeaving();
#endif

        void RetrySave() => SaveDelivery(WorldStreamer.Active, true);

        bool SaveDelivery(WorldStreamer ws, bool force)
        {
            if (m_ResumeError != null || m_Restoring != null || m_CargoTrip == null ||
                Offers?.Active == null) return false;
            try
            {
                if (ws == null || nav == null) throw new System.IO.InvalidDataException("Brak trasy.");
                if (m_CargoTrip.Current < 0 || m_CargoTrip.Legs[m_CargoTrip.Current].RegionId != nav.regionId)
                    m_CargoTrip.SetCurrent(nav.regionId);
                // Preserve the last known leg while recording the actual tile on a detour.
                if (!m_Resume.Save(ws, nav.regionId, m_CargoTrip.Current, force))
                {
                    if (!force) return false;
                    throw new System.IO.InvalidDataException("Brak miejsca postoju.");
                }
                var stage = Offers.Active.Current;
                if (stage == DeliveryFlow.Stage.Unloaded || stage == DeliveryFlow.Stage.Abandoned)
                {
                    m_CargoTrip = null;
                    m_Save.Reset();
                }
                else m_Save.Written(Time.unscaledTime);
                return true;
            }
            catch (System.Exception ex)
            {
                SaveError("Nie zapisano kursu", ex, RetrySave, true,
                    ex is System.IO.InvalidDataException ? "Sprawdź położenie zestawu i zapis firmy." : null);
                return false;
            }
        }

        // ------------------------------------------------------------------ multi-tile trip (ADR 0302)

        NavTripsData Trips() => m_Trips ??= NavTripsData.LoadDefault();

        void BindChoices(WorldStreamer ws)
        {
            m_Jobs = CareerCatalog.LoadTrips();
            nav.NearbyPickup = () =>
            {
                var job = FindNextCourse(out double metres);
                return (job, metres - (job?.pickupRadiusM ?? 0));
            };
            nav.RefreshTripChoices = () => RefreshChoices(ws);
            nav.StopTripChoiceRefresh = StopChoices;
            nav.RestoreCargoRoute = () => RestoreCargoRoute(ws);
            nav.AbandonCargo = () => AbandonActiveCargo(ws);
            nav.EnableGps = EnableGps;
            nav.OfferHistory = id => m_OfferHistory?.OfferHistory(m_Jobs.Find(id), CareerCatalog.LoadDefault()) ?? default;
            nav.RequestMemoryTrip = id =>
            {
                var w = WorldStreamer.Active;
                if (w != null && StartTrip(w, id, true)) w.routeDestination = id;
            };
            SetOrdinaryChoices();
            nav.RequestTrip = id =>
            {
                if (string.IsNullOrEmpty(id)) { nav.EndTrip(true); ClearPlan(); return; }
                var w = WorldStreamer.Active;
                if (w != null && StartTrip(w, id)) w.routeDestination = id;   // the route autopilot follows the choice too
            };
        }

        void AutoStartTrip(WorldStreamer ws)
        {
            string id = ChooseTrip(System.Environment.GetCommandLineArgs(), PlayerPrefs.GetString(NavigationService.TripPref, ""), ws.routeDestination, Trips());
            if (id == null || !m_ChoiceIds.Contains(id)) { Debug.Log("[NAV] trip: none chosen"); return; }
            if (StartTrip(ws, id)) ws.routeDestination = id;
        }

        void SetOrdinaryChoices()
        {
            m_ChoiceIds.Clear();
            m_ChoiceLabels.Clear();
            var ws = WorldStreamer.Active;
            foreach (var t in Trips().trips)
            {
                if (ws && ws.Graph != null && ws.Policy != null &&
                    !System.Array.TrueForAll(t.tiles, id => IsCargoTileAvailable(ws, id))) continue;
                m_ChoiceIds.Add(t.id);
                m_ChoiceLabels.Add(t.label);
            }
            PublishChoices();
        }

        void PublishChoices()
        {
            nav.TripIds = m_ChoiceIds.ToArray();
            nav.TripLabels = m_ChoiceLabels.ToArray();
        }

        void RefreshChoices(WorldStreamer ws)
        {
            int current = ws != null ? ws.Graph.IndexOf(nav.regionId) : -1;
            ScanOffers(id => ws != null && IsCargoTileAvailable(ws, id), job => CreateJob(ws, job),
                current < 0 ? 0 : ws.Graph.Tiles[current].anchorX,
                current < 0 ? 0 : ws.Graph.Tiles[current].anchorY);
        }

        void ScanOffers(System.Func<string, bool> built, System.Func<NavTripData, NavTrip> create,
            double anchorX, double anchorY)
        {
            StopChoices();
            SetOrdinaryChoices();
            m_OfferRegion = nav.regionId;
            m_OfferPreset = CoupledPreset();
            if (m_ResumeError != null || m_Restoring != null)
            {
                nav.CargoOfferStatus = m_ResumeError ?? "Wznawianie kursu…";
                return;
            }
            try
            {
                EnsureDispatch();
                m_OfferTrailer = CoupledTrailerId();
                Offers.Begin(m_OfferTrailer);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[NAV] company unavailable: {ex.Message}");
                nav.CargoOfferStatus = "Sprawdź profil firmy i zapis gry.";
                return;
            }
            var eligible = new List<NavTripData>();
            m_OfferAnchorX = anchorX;
            m_OfferAnchorY = anchorY;
            nav.OfferX = anchorX + nav.Position.x;
            nav.OfferY = anchorY + nav.Position.y;
            nav.CargoOfferStatus = m_Jobs?.QualifyOffers(built,
                nav.HasPosition, m_OfferRegion, nav.OfferX, nav.OfferY,
                m_OfferPreset, eligible, m_OfferCandidates) ?? NavText.CargoAbsent;
            RemoveClosed(eligible);
            m_OfferStart = nav.Position;
            m_OfferHeading = nav.HeadingDeg;
            m_OfferLimits = nav.CurrentTruckLimits();
            m_OfferSearch = NavTrip.PlanOffers(eligible, create, m_OfferStart, m_OfferHeading).GetEnumerator();
            nav.TripChoicesPlanning = eligible.Count != 0;
        }

        /// <summary>Delivery accepted in this session. A resumed one is not here.</summary>
        public System.Guid AcceptedId { get; private set; }

        /// <summary>Client history over the same catalogue as the offers, null before the catalogue is loaded.</summary>
        internal CareerProgress Progress(DeliveryLedger.Snapshot ledger) => m_Jobs == null ? null
            : new CareerProgress(ledger, m_Jobs.trips, EconomySettings.Load().PaidDeliveriesForNewOffers);

        CareerProgress m_OfferHistory;
        // One history per scan for both D102 and the optional memory offer.
        void RemoveClosed(List<NavTripData> offers)
        {
            m_OfferHistory = null;
            if (offers.Count == 0) return;
            try
            {
                m_OfferHistory = Progress(Companies.Active.ReadDeliveries());
                offers.RemoveAll(job => !m_OfferHistory.IsOpen(job));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[CAREER] client history: {ex.Message}");
                offers.RemoveAll(job => job.regular);
            }
        }

        /// <summary>The course that starts next to the truck, by the rules of the offer scan except the exact spot.</summary>
        internal NavTripData FindNextCourse(out double metres)
        {
            metres = 0;
            var ws = WorldStreamer.Active;
            if (ws == null || ws.Graph == null || m_Jobs == null || nav == null || !nav.HasPosition ||
                m_ResumeError != null || m_Restoring != null) return null;
            int tile = ws.Graph.IndexOf(nav.regionId);
            if (tile < 0) return null;
            var open = new List<NavTripData>();
            m_Jobs.OffersFrom(nav.regionId, CoupledPreset(), id => IsCargoTileAvailable(ws, id), open);
            RemoveClosed(open);
            return NextCourse.Pick(open, ws.Graph.Tiles[tile].anchorX + nav.Position.x,
                ws.Graph.Tiles[tile].anchorY + nav.Position.y, out metres);
        }

        /// <summary>Straight line to the pickup and its bearing from the nose of the truck, clockwise.</summary>
        internal bool ToPickup(NavTripData job, out double metres, out double bearing)
        {
            metres = bearing = 0;
            var ws = WorldStreamer.Active;
            int tile = ws != null && ws.Graph != null && nav.HasPosition ? ws.Graph.IndexOf(nav.regionId) : -1;
            if (tile < 0) return false;
            double dx = job.pickupX - ws.Graph.Tiles[tile].anchorX - nav.Position.x;
            double dy = job.pickupY - ws.Graph.Tiles[tile].anchorY - nav.Position.y;
            metres = System.Math.Sqrt(dx * dx + dy * dy);
            bearing = System.Math.Atan2(dx, dy) * 180 / System.Math.PI - nav.HeadingDeg;
            return true;
        }

        /// <summary>Ends the finished route. A pickup that is not in sight also gets a GPS route.</summary>
        internal void GuideToPickup(NavTripData job)
        {
            if (nav.Trip != null) nav.EndTrip(false);
            ClearPlan();
            if (!ToPickup(job, out double metres, out _) || metres < 100) return; // WORKING_VALUE
            var tile = WorldStreamer.Active.Graph.Tiles[WorldStreamer.Active.Graph.IndexOf(nav.regionId)];
            if (nav.SetPin(new Vector2((float)(job.pickupX - tile.anchorX), (float)(job.pickupY - tile.anchorY))))
                nav.PlanToPin();
        }

        // Session identity of the physical trailer, independent of its model and cargo.
        string CoupledTrailerId()
        {
            var body = vehicle != null ? vehicle.GetComponent<VehicleBody>() : null;
            return body != null && body.Coupled && body.Trailer != null
                ? body.Trailer.GetEntityId().ToString() : null;
        }

        string CoupledPreset()
        {
            var body = vehicle != null ? vehicle.GetComponent<VehicleBody>() : null;
            return body != null && body.Coupled && body.Trailer != null ? body.Trailer.Preset.ToString() : null;
        }

        bool OfferPoseIsCurrent() => nav.HasPosition && nav.regionId == m_OfferRegion &&
            CoupledPreset() == m_OfferPreset &&
            (nav.Position - m_OfferStart).sqrMagnitude <= OfferPositionToleranceM * OfferPositionToleranceM &&
            Mathf.Abs(Mathf.DeltaAngle(m_OfferHeading, nav.HeadingDeg)) <= OfferHeadingToleranceDeg &&
            nav.CurrentTruckLimits().SameAs(m_OfferLimits) && CoupledTrailerId() == m_OfferTrailer &&
            NavTripsData.SamePickupAvailability(m_OfferCandidates, m_OfferRegion,
                m_OfferAnchorX + m_OfferStart.x, m_OfferAnchorY + m_OfferStart.y,
                m_OfferAnchorX + nav.Position.x, m_OfferAnchorY + nav.Position.y);

        void StepChoices()
        {
            if (m_OfferSearch == null) return;
            if (nav.TripChoicesPlanning && !OfferPoseIsCurrent())
            {
                // The map stays responsive if the combination or local frame changes during the scan.
                StopChoices();
                SetOrdinaryChoices();
                nav.CargoOfferStatus = NavText.CargoChanged;
                return;
            }
            if (!m_OfferSearch.MoveNext())
            {
                m_OfferSearch.Dispose();
                m_OfferSearch = null;
                nav.TripChoicesPlanning = false;
                if (nav.CargoOfferStatus == NavText.CargoOfferSearch) nav.CargoOfferStatus = NavText.CargoRouteFailed;
                return;
            }
            nav.TripChoicesPlanning = true;
            var trip = m_OfferSearch.Current;
            if (trip == null || m_ChoiceIds.Contains(trip.Id)) return;
            nav.CargoOfferStatus = NavText.CargoReady;
            m_OfferPlans.Add(trip.Id, trip);
            m_ChoiceIds.Add(trip.Id);
            m_ChoiceLabels.Add(trip.Label);
            PublishChoices();
        }

        void StopChoices()
        {
            m_OfferHistory = null;
            Offers?.Cancel();
            m_OfferSearch?.Dispose();
            m_OfferSearch = null;
            m_OfferPlans.Clear();
            nav.CargoOfferStatus = null;
            nav.TripChoicesPlanning = false;
        }

        /// <summary>Whether the session can use a cargo tile, including the already open start scene.</summary>
        public static bool IsCargoTileAvailable(WorldStreamer ws, string id)
        {
            int tile = ws.Graph.IndexOf(id);
            return tile >= 0 && !ws.Policy.IsUnavailable(tile);
        }

        void RestoreCargoRoute(WorldStreamer ws)
        {
            if (ws == null || m_CargoTrip == null || Offers?.Active == null) return;
            var stage = Offers.Active.Current;
            if (stage == DeliveryFlow.Stage.Unloaded || stage == DeliveryFlow.Stage.Abandoned) return;
            int cur = ws.Graph.IndexOf(nav.regionId);
            if (cur < 0) return;
            nav.StartTrip(m_CargoTrip, ws.Graph.Tiles[cur].anchorX, ws.Graph.Tiles[cur].anchorY, remember: false);
            ClearPlan();
        }

        void AbandonActiveCargo(WorldStreamer ws)
        {
            if (m_Resume == null || Offers?.Active == null) return;
            try
            {
                if (!m_Resume.Abandon(out var abandonedId)) return;
                if (TryGetComponent(out ManifestLoad manifest)) manifest.ClearAbandoned(abandonedId);
                m_CargoTrip = null;
                m_ResumeError = null;
                m_Save.Written(Time.unscaledTime);
                SyncCargoState();
                nav.EndTrip(false);
                ClearPlan();
                nav.CargoOfferStatus = NavText.CargoAbandoned;
            }
            catch (System.Exception ex)
            {
                SaveError("Nie potwierdzono rezygnacji", ex, () => AbandonActiveCargo(ws));
            }
        }

        bool CanStartJob(WorldStreamer ws, NavTripData job)
        {
            if (!nav.HasPosition || !m_Jobs.DeliveryAvailable(job, nav.regionId, id => IsCargoTileAvailable(ws, id))) return false;
            if (!NavTripsData.CanLoadOfferPreset(CoupledPreset(), job.cargoPreset)) return false;
            int current = ws.Graph.IndexOf(nav.regionId);
            if (current < 0) return false;
            var tile = ws.Graph.Tiles[current];
            return job.AtPickup(nav.regionId, tile.anchorX + nav.Position.x, tile.anchorY + nav.Position.y);
        }

        NavTrip CreateJob(WorldStreamer ws, NavTripData job)
        {
            if (!CanStartJob(ws, job)) return null;
            var trip = CreateTrip(ws, job, true);
            trip.SetCurrent(nav.regionId);
            var limits = nav.CurrentTruckLimits();
            if (job.grossKg > 0)
            {
                int loadedCt = Mathf.CeilToInt(job.grossKg / 10f);
                if (loadedCt > limits.WeightCt) limits.WeightCt = (ushort)Mathf.Min(loadedCt, 65535);
            }
            trip.Truck = limits;
            return trip;
        }

        /// <summary>Trip id to start: <c>-route_to</c> / <c>route_to=</c> given, else the remembered choice ("-" = none →
        /// null), else <paramref name="streamerDestination"/>. An obsolete trip id is treated as an absent preference.</summary>
        public static string ChooseTrip(string[] args, string remembered, string streamerDestination, NavTripsData trips)
        {
            if (args != null)
                foreach (var a in args)
                    if (a == "-route_to" || a == "--route_to" || a.StartsWith("route_to=", System.StringComparison.Ordinal))
                        return RouteLinks.DestinationFromArgs(args);
            if (remembered == "-") return null;
            if (!string.IsNullOrEmpty(remembered) && trips.Find(remembered) != null) return remembered;
            return string.IsNullOrEmpty(streamerDestination) ? RouteLinks.DefaultDestination : streamerDestination;
        }

        /// <summary>Starts trip <paramref name="id"/> from the GPS's current tile (allocates: a planning event).</summary>
        public bool StartTrip(WorldStreamer ws, string id) => StartTrip(ws, id, false);

        bool StartTrip(WorldStreamer ws, string id, bool memory)
        {
            var job = m_Jobs?.Find(id);
            if (memory && job == null) return false;
            var data = job ?? Trips().Find(id);
            var g = ws.Graph;
            int cur = g.IndexOf(nav.regionId);
            if (data == null || cur < 0) { Debug.LogWarning($"[NAV] trip '{id}' not started ({(data == null ? "unknown trip" : "GPS tile not in the tile graph")})"); return false; }
            NavTrip trip;
            if (job == null) trip = CreateTrip(ws, data, false);
            else
            {
                if (!m_OfferPlans.TryGetValue(job.id, out trip) || trip == null || trip.Failed ||
                    !OfferPoseIsCurrent() || !CanStartJob(ws, job)) return false;
                try
                {
                    if (m_Resume == null || m_ResumeError != null || m_Restoring != null)
                    {
                        nav.CargoOfferStatus = m_ResumeError ?? "Wybierz firmę przed przyjęciem kursu.";
                        return false;
                    }
                    if (!m_Resume.Confirm(ws, job.id, job.cargoPreset, job.agreedGrosz, nav.regionId,
                        memory ? CareerCatalog.LoadDefault().RouteId : null)) return false;
                    m_Save.Written(Time.unscaledTime);
                }
                catch (System.Exception ex)
                {
                    var active = Offers?.Active;
                    if (active == null || active.Current == DeliveryFlow.Stage.Abandoned ||
                        active.Current == DeliveryFlow.Stage.Unloaded)
                    {
                        nav.CargoOfferStatus = "Nie przyjęto kursu. Spróbuj ponownie.";
                        SaveError("Nie przyjęto kursu", ex, () => GetComponentInChildren<FullMapView>(true)?.OpenOffer(id),
                            note: "Wybierz zlecenie ponownie na karcie.");
                        return false;
                    }
                    // Acceptance already owns a ledger ID. Retry only its first checkpoint.
                    SaveError("Nie zapisano początku kursu", ex, RetrySave);
                }
                m_CargoTrip = trip;
                AcceptedId = Offers.Active.DeliveryId;
                SyncCargoState();
                m_OfferPlans.Remove(job.id);
            }
            nav.StartTrip(trip, g.Tiles[cur].anchorX, g.Tiles[cur].anchorY, remember: job == null);
            ClearPlan();
            return true;
        }

        static NavTrip CreateTrip(WorldStreamer ws, NavTripData data, bool strict)
        {
            var g = ws.Graph;
            return new NavTrip(data, tid =>
            {
                int i = g.IndexOf(tid);
                return i >= 0 ? (true, g.Tiles[i].anchorX, g.Tiles[i].anchorY) : (false, 0.0, 0.0);
            }, strict);
        }

        /// <summary>Distance [m] of (x, y) inside the tile rectangle (negative = outside).</summary>
        public static double InsideM(TileData t, double x, double y) =>
            System.Math.Min(System.Math.Min(x - t.xmin, t.xmax - x), System.Math.Min(y - t.ymin, t.ymax - y));

        bool Switch(WorldStreamer ws, int from, int to)
        {
            var g = ws.Graph;
            var tt = g.Tiles[to];
            var frame = ws.FrameOf(to);
            Vector2 oldToNew = from >= 0
                ? new Vector2((float)(g.Tiles[from].anchorX - tt.anchorX), (float)(g.Tiles[from].anchorY - tt.anchorY))
                : Vector2.zero;
            bool drawn = from >= 0 && m_Drawn != null && m_Drawn.Length == g.Count &&
                m_Drawn[to] && nav.Map != null && MapOf(tt.id) != null;
            if (!nav.SwitchRegion(tt.id, frame, oldToNew, drawn)) return false;
            SwitchCount++;
            if (screens != null)
            {
                screens.regionFrame = frame;
                screens.regionId = tt.id;
                screens.NavLayout.Map = MapOf(tt.id);
            }
            // UpdateNeighbours still detects loads and evictions in this same frame.
            if (drawn) { m_Drawn[from] = true; m_Drawn[to] = false; }
            else m_Drawn = null;
            return true;
        }

        NavMapData MapOf(string id)
        {
            if (!m_Maps.TryGetValue(id, out var m)) { m = NavMapData.Load(id); m_Maps[id] = m; }
            return m;
        }

        void UpdateNeighbours(WorldStreamer ws, int cur)
        {
            var g = ws.Graph;
            if (m_Drawn == null || m_Drawn.Length != g.Count) { m_Drawn = new bool[g.Count]; Rebuild(ws, cur); return; }
            for (int i = 0; i < g.Count; i++)
            {
                bool want = i != cur && ws.FrameOf(i) != null;
                if (want != m_Drawn[i]) { Rebuild(ws, cur); return; }
            }
        }

        void Rebuild(WorldStreamer ws, int cur)
        {
            var g = ws.Graph;
            var c = g.Tiles[cur];
            m_Shifted.Clear();
            for (int i = 0; i < g.Count; i++)
            {
                m_Drawn[i] = i != cur && ws.FrameOf(i) != null;
                if (!m_Drawn[i]) continue;
                var m = MapOf(g.Tiles[i].id);
                if (m == null) continue;
                m_Shifted.Add(m.Shifted(new Vector2((float)(g.Tiles[i].anchorX - c.anchorX), (float)(g.Tiles[i].anchorY - c.anchorY))));
            }
            nav.SetNeighbourMaps(m_Shifted);
        }
    }
}
