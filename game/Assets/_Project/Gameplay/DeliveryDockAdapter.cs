using System;
using Game.UI.Navigation;
using Game.UI.Skins;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    public sealed class DeliveryDockAdapter : MonoBehaviour
    {
        string hint;
        NavStreamFollower navigation;
        VehicleBody truck;
        DeliveryFlow flow;
        CompanyProfile profile;
        RampSettlement settlement;
        readonly DockTrailRecorder recorder = new DockTrailRecorder();
        DeliveryReceiptView view;
        Footprint dock;
        string region, key, gateId, courseLabel;
        bool approaching, positioned;
        NavTripData trip;
        int lastMetres;
        bool lastSetup;
        string lastCorrection;
        string instruction, fallback;
        float stoppedFor, readyFor;
        bool initialized, visible, retryPrompt;
        CompanyProfile.Store store;
        string guide;

        /// <summary>What the player has to do at the dock now (first-course hints).</summary>
        public FirstCourseGuide.Dock Phase { get; private set; }
        /// <summary>Replaces the instruction of the live dock line while set.</summary>
        public string Instruction
        {
            get => instruction;
            set
            {
                if (instruction == value) return;
                instruction = value;
                // FirstCourseCoach runs after this adapter. Replace the previous lesson
                // in the same frame, before the player sees a stale key or direction.
                if (fallback != null && Phase != FirstCourseGuide.Dock.None && !visible)
                    PresentHint(lastSetup, lastMetres, fallback);
            }
        }

        /// <summary>One hint line in the same place as the dock messages. Null hides it.</summary>
        public void ShowGuide(string text)
        {
            if (guide == text) return;
            guide = text;
            if (navigation && navigation.nav) navigation.nav.GuideVisible = text != null;
            if (view == null && text == null) return;
            (view ??= new DeliveryReceiptView(Confirm)).SetGuide(text);
        }

        internal static void Install(DrivingLabBootstrap bootstrap, NavStreamFollower follower)
        {
            if (bootstrap.TryGetComponent<DeliveryDockAdapter>(out _)) return;
            var adapter = bootstrap.gameObject.AddComponent<DeliveryDockAdapter>();
            adapter.navigation = follower;
            adapter.truck = bootstrap.vehicle;
            _ = adapter.Finale;
        }

        CourseFinale finale;
        // Installed with the adapter: it has to measure the drive from the acceptance on.
        CourseFinale Finale
        {
            get
            {
                if (finale != null) return finale;
                finale = gameObject.AddComponent<CourseFinale>();
                finale.Initialize(navigation, truck);
                return finale;
            }
        }

        void OnDestroy() => view?.Dispose();
        void OnDisable()
        {
            ShowGuide(null);
            view?.Hide();
            visible = initialized = retryPrompt = false;
            ClearDock();
            ReleaseKeys();
        }

        CompanyProfile Active => (store ?? new CompanyProfile.Store()).Active;

        // Acceptance/recovery can supply the original terms and the live profile selection.
        public void Bind(CompanyProfile.Store profiles, NavTripData accepted)
        {
            recorder.Clear();
            ClearDock();
            store = profiles;
            initialized = true;
            hint = null;
            visible = false;
            view?.Hide();
            settlement = null;
            flow = navigation.Offers?.Active;
            profile = Active;
            if (profile == null) return;
            var snapshot = profile.ReadDeliveries();
            var last = DeliveryReceipt.ForDock(snapshot, flow);
            if (last == null) return;
            var receipt = DeliveryReceipt.Find(snapshot, last.Id);
            if (accepted == null || (receipt.State == DeliveryReceipt.Status.Paid && accepted.id != last.DefinitionId))
            {
                accepted = CareerCatalog.LoadTrips()?.Find(last.DefinitionId);
            }
            courseLabel = accepted?.label;
            trip = accepted;
            if (receipt.State == DeliveryReceipt.Status.Paid)
            {
                Show(receipt);
                return;
            }
            if (flow == null || receipt.State != DeliveryReceipt.Status.Pending) return;
            if (accepted == null || accepted.id != flow.DefinitionId || !accepted.surveyAccepted ||
                !accepted.dockYawMeasured ||
                accepted.cargoPreset != navigation.Offers.CargoPreset ||
                string.IsNullOrWhiteSpace(accepted.goalTile) || string.IsNullOrWhiteSpace(accepted.companyId) ||
                string.IsNullOrWhiteSpace(accepted.gateId) || !(accepted.dockX > 0 && accepted.dockY > 0)) return;

            decimal payment = navigation.AgreedPln ?? accepted.AgreedPln;
            if (payment <= 0) return;
            trip = accepted;
            gateId = accepted.gateId;
            region = accepted.goalTile;
            key = region + "/" + accepted.companyId + "/" + accepted.gateId;
            dock = new Footprint(accepted.dockX, accepted.dockY, accepted.dockYawRad,
                accepted.dockWidthM, accepted.dockLengthM);
            settlement = new RampSettlement(profile.Ledger, navigation, truck, key,
                accepted.companyId, payment);
        }

        void FixedUpdate()
        {
            if (settlement != null && !settlement.PaidReceipt.HasValue)
                recorder.Observe(truck, dock);
        }

        void LateUpdate()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            Phase = FirstCourseGuide.Dock.None;
            fallback = null;
            if (!navigation || !truck || navigation.SavePending) return;
            if (!initialized || flow != navigation.Offers?.Active || (store != null && profile != store.Active))
            {
                try { Bind(store, null); }
                catch (Exception ex) when (StorageError(ex))
                {
                    initialized = false;
                    navigation.SaveError("Nie odczytano rozliczenia", ex, RetryBind);
                    return;
                }
            }
            if (settlement == null) return;
            if (settlement.PaidReceipt.HasValue)
            {
                if ((store ?? navigation.Companies)?.Active?.Id != profile.Id) return;
                Finish(settlement.FinishPaidUnload());
                return;
            }
            if (!Observe(out var box))
            {
                ClearDock();
                Present(false, null);
                return;
            }
            var nav = navigation.nav;
            double dx = dock.X - box.X, dz = dock.Z - box.Z;
            double distance = Math.Sqrt(dx * dx + dz * dz);
            // WORKING_VALUE: retain the original close manoeuvre range even without GPS.
            bool close = distance <= dock.Length + box.Length;
            if (nav && nav.Trip != null)
                approaching |= ReachedDeliveryGoal(flow.DefinitionId, nav.Trip.Id,
                    nav.Trip.Current + 1 == nav.Trip.Legs.Length, nav.Guidance.Arrived);
            if (!close && !InDockArea(approaching, distance))
            {
                ClearDock();
                Present(false, null);
                return;
            }
            if (nav)
            {
                if (!nav.DeliveryDock.HasValue && nav.VoicePlayer) nav.VoicePlayer.Stop();
                nav.DeliveryDock = new Vector2((float)(dock.X - nav.AnchorX), (float)(dock.Z - nav.AnchorY));
                nav.ReverseStart = null;
            }
            bool eligible = settlement.CanConfirm(key, dock, box, 0);
            bool ready = UnloadPrompt(eligible, Time.deltaTime, ref readyFor);
            if (nav) nav.ReadyToUnload = ready;
            if (ready)
            {
                stoppedFor = 0;
                Phase = FirstCourseGuide.Dock.Ready;
                Present(true, null, Key);
                return;
            }
            var result = settlement.Evaluate(key, dock, box, 0);
            if (eligible || (result == UnloadGate.Result.Moving && truck.Input.ParkingBrake &&
                NearStill(truck.Body) && NearStill(truck.Trailer.Body)))
            {
                stoppedFor = 0;
                Phase = FirstCourseGuide.Dock.Stop;
                Present(false, "Poczekaj na zatrzymanie zestawu.");
                return;
            }
            // The suspension can cross the standstill threshold several times
            // after braking. Filter only the prompt, never permission to unload.
            bool settling = result == UnloadGate.Result.Moving && !truck.Input.ParkingBrake &&
                NearStill(truck.Body) && NearStill(truck.Trailer.Body);
            if (ParkingPrompt(result, Time.deltaTime, ref stoppedFor, settling))
                result = UnloadGate.Result.ParkingBrakeReleased;
            else if (result == UnloadGate.Result.ParkingBrakeReleased) result = UnloadGate.Result.Moving;
            string correction = result switch
            {
                UnloadGate.Result.OutsideEnvelope when !close => null,
                UnloadGate.Result.OutsideEnvelope when Math.Cos(box.Yaw - dock.Yaw) <= 0 => NavText.ReverseTrailer,
                UnloadGate.Result.OutsideEnvelope => NavText.FitTrailer,
                UnloadGate.Result.Moving => NavText.StopRig,
                UnloadGate.Result.ParkingBrakeReleased => NavText.ApplyBrake,
                _ => NavText.AttachCargo
            };
            bool setup = false;
            if (nav && nav.HasPosition && !positioned && trip.reverseX > 0 && trip.reverseY > 0 &&
                result == UnloadGate.Result.OutsideEnvelope)
            {
                var start = new Vector2((float)(trip.reverseX - nav.AnchorX), (float)(trip.reverseY - nav.AnchorY));
                var delta = start - nav.Position;
                positioned = AtReverseStart(delta, nav.HeadingDeg, trip.reverseHeadingDeg) || distance <= dock.Length / 2;
                if (!positioned)
                {
                    nav.ReverseStart = start;
                    nav.ReverseHeadingDeg = trip.reverseHeadingDeg;
                    setup = true;
                    distance = delta.magnitude;
                    correction = NavText.AlignTractor;
                }
            }
            if (positioned && result == UnloadGate.Result.OutsideEnvelope && distance > dock.Length / 2)
            {
                correction = ReverseCorrection(box.Yaw, dock.Yaw);
                Phase = FirstCourseGuide.Dock.BackUp;
            }
            else Phase = setup ? FirstCourseGuide.Dock.Setup
                : result == UnloadGate.Result.Moving ? FirstCourseGuide.Dock.Stop
                : result == UnloadGate.Result.ParkingBrakeReleased ? FirstCourseGuide.Dock.Park
                : FirstCourseGuide.Dock.Adjust;
            // A stale coaching line must not ask the driver to back up facing the wrong way.
            if (correction == NavText.ReverseTrailer) Phase = FirstCourseGuide.Dock.Adjust;
            // No bearing or second distance while backing up. Keep the line until a displayed value changes.
            int metres = setup || correction == null ? (int)Math.Round(distance) : 0;
            fallback = correction;
            PresentHint(setup, metres, correction);
        }

        static bool NearStill(Rigidbody body) =>
            body.linearVelocity.sqrMagnitude < .05f * .05f && body.angularVelocity.sqrMagnitude < .05f * .05f;

        // A brief rebound after applying the brake must not flash an actionable
        // button. Require continuous eligibility and withdraw it immediately on loss.
        public static bool UnloadPrompt(bool eligible, float dt, ref float stable)
        {
            stable = eligible ? stable + dt : 0;
            return stable >= .75f;
        }

        public static bool ParkingPrompt(UnloadGate.Result result, float dt, ref float stopped, bool settling = false)
        {
            if (settling && stopped >= .45f && result == UnloadGate.Result.Moving) return true;
            stopped = result == UnloadGate.Result.ParkingBrakeReleased ? stopped + dt : 0;
            return stopped >= 0.45f;
        }

        void PresentHint(bool setup, int metres, string correction)
        {
            if (correction != NavText.ReverseTrailer) correction = Instruction ?? correction;
            if (hint != null && setup == lastSetup && metres == lastMetres && correction == lastCorrection) return;
            lastSetup = setup;
            lastMetres = metres;
            lastCorrection = correction;
            Present(false, setup ? SetupHint(metres, correction) : NavText.DockHint(gateId, 0, metres, correction));
        }

        // Build once, when the adapter is installed. No interpolation per metre while driving.
        const int SetupLimit = 200;
        static readonly string coachSetup = FirstCourseGuide.Text(FirstCourseGuide.Step.StopAtReverseStart, default);
        static readonly string[] setupLines = new string[SetupLimit + 2], coachLines = new string[SetupLimit + 2];

        static DeliveryDockAdapter()
        {
            for (int i = 0; i <= SetupLimit; i++)
            {
                setupLines[i] = NavText.DockHint(null, 0, i, NavText.AlignTractor, true);
                coachLines[i] = NavText.DockHint(null, 0, i, coachSetup, true);
            }
            setupLines[SetupLimit + 1] = $"{NavText.ReverseStart} · > {SetupLimit} m · {NavText.AlignTractor}";
            coachLines[SetupLimit + 1] = $"{NavText.ReverseStart} · > {SetupLimit} m · {coachSetup}";
        }

        public static string SetupHint(int metres, string instruction)
        {
            int index = Math.Min(SetupLimit + 1, Math.Max(0, metres));
            if (instruction == NavText.AlignTractor) return setupLines[index];
            if (instruction == coachSetup) return coachLines[index];
            return NavText.DockHint(null, 0, metres, instruction, true);
        }

        // A previous visit to the setup point does not guarantee the current trailer heading.
        public static string ReverseCorrection(double trailerYaw, double dockYaw) =>
            Math.Abs(Math.IEEERemainder(trailerYaw - dockYaw, 2 * Math.PI)) < Math.PI / 2
                ? NavText.BackToDock : NavText.ReverseTrailer;

        // WORKING_VALUE: guidance only. The unload gate always uses the actual trailer envelope.
        public static bool AtReverseStart(Vector2 delta, float heading, float target) =>
            delta.sqrMagnitude <= 4f * 4f && Mathf.Abs(Mathf.DeltaAngle(heading, target)) <= 15f;

        // WORKING_VALUE: both surveyed approaches and reverse starts fit within 70 m.
        // Leave room for the rig and corrections, but give navigation back beyond the yard.
        public static bool InDockArea(bool arrived, double distance) => arrived && distance <= 150;

        public static bool ReachedDeliveryGoal(string delivery, string route, bool finalLeg, bool arrived) =>
            arrived && finalLeg && delivery == route;

        public static int ClockHour(double dx, double dz, Vector3 forward)
        {
            double angle = Math.Atan2(dx, dz) - Math.Atan2(forward.x, forward.z);
            return ((int)Math.Round(angle * 6 / Math.PI) + 23) % 12 + 1;
        }

        // A successful retry is proof of arrival even after loading without a GPS arrival event.
        // On the return course the surveyed start lies outside the close manoeuvre range.
        internal void ReturnedToStart() => approaching = positioned = true;

        void ClearDock()
        {
            stoppedFor = readyFor = 0;
            fallback = null;
            approaching = positioned = false;
            if (navigation && navigation.nav)
            {
                navigation.nav.DeliveryDock = null;
                navigation.nav.ReadyToUnload = false;
                navigation.nav.ReverseStart = null;
            }
        }

        Action confirm, confirmFinale, openJobs;
        PcInputBridge input;

        // The whole course works without a mouse: the same key confirms the unload and then opens the next jobs.
        void Update()
        {
            if (Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            if (finale && finale.PlayingReplay)
            {
                openFrame = -1;
                ReleaseKeys();
                return;
            }
            if (openFrame >= 0 && Time.frameCount >= openFrame) ShowJobs();
            confirm ??= Confirm;
            confirmFinale ??= Finale.Confirm;
            openJobs ??= OpenJobs;
            PcInputBridge.Confirm = visible ? confirm : Finale.Waiting ? confirmFinale : null;
            PcInputBridge.OpenJobs = openJobs;
        }

        void ReleaseKeys() => PcInputBridge.Confirm = PcInputBridge.OpenJobs = null;

        string Key => input || TryGetComponent(out input) ? input.ConfirmLabel : "Enter";

        // Not in the same frame: the Enter that opens the board must not also press a button on it.
        void OpenJobs() => openFrame = Time.frameCount + 2;
        int openFrame = -1;

        void ShowJobs()
        {
            openFrame = -1;
            var map = GetComponentInChildren<FullMapView>(true);
            if (!map) return;
            var active = navigation ? navigation.Offers?.Active : null;
            bool driving = active != null && active.Current != DeliveryFlow.Stage.Unloaded && active.Current != DeliveryFlow.Stage.Abandoned;
            if (driving) map.Open();
            else map.OpenOffer(null);
        }

        // The clickable retry prompt replaces the regular instruction while stopped.
        public void SetRetryPrompt(bool shown)
        {
            if (retryPrompt == shown) return;
            retryPrompt = shown;
            if (visible || hint == null || view == null) return;
            if (shown) view.Hide();
            else view.ShowReason(hint);
        }

        string displayedKey;

        void Present(bool ready, string reason, string shortcut = null)
        {
            if (ready == visible && hint == reason && shortcut == displayedKey) return;
            displayedKey = shortcut;
            // PcInputBridge samples the next frame before our Update. Publish the action with the button.
            if (ready) openFrame = -1;
            if (ready != visible)
                PcInputBridge.Confirm = ready ? (confirm ??= Confirm) : null;
            visible = ready;
            hint = reason;
            if (ready) (view ??= new DeliveryReceiptView(Confirm)).ShowReady(shortcut);
            else if (reason != null && !retryPrompt) (view ??= new DeliveryReceiptView(Confirm)).ShowReason(reason);
            else view?.Hide();
        }

        bool Observe(out Footprint box)
        {
            box = default;
            var world = WorldStreamer.Active;
            var trailer = truck.Trailer;
            if (!world || navigation.CurrentTile != region || !trailer || !trailer.Initialized) return false;
            var body = trailer.Body;
            var rotation = body.rotation;
            var forward = rotation * Vector3.forward;
            double left = double.PositiveInfinity, rear = left, right = -left, front = -left;
            foreach (var part in trailer.Model.Def.bodyBoxes)
            {
                left = Math.Min(left, part.center.x - part.size.x / 2);
                right = Math.Max(right, part.center.x + part.size.x / 2);
                rear = Math.Min(rear, part.center.z - part.size.z / 2);
                front = Math.Max(front, part.center.z + part.size.z / 2);
            }
            if (!(left < right && rear < front)) return false;
            var center = body.position + rotation * new Vector3((float)((left + right) / 2), 0,
                (float)((rear + front) / 2));
            box = new Footprint(world.AnchorX + center.x, world.AnchorY + center.z,
                Math.Atan2(forward.x, forward.z), right - left, front - rear);
            return true;
        }

        /// <summary>The place, the trailer and the course while the player is at the dock (<see cref="DockManoeuvre"/>).</summary>
        public bool TryManoeuvre(out Footprint place, out Footprint trailer, out NavTripData course)
        {
            place = dock;
            course = trip;
            trailer = default;
            return settlement != null && !settlement.PaidReceipt.HasValue && navigation && navigation.nav &&
                navigation.nav.DeliveryDock.HasValue && Observe(out trailer);
        }

        /// <summary>Trailer in the dock, stopped, parking brake on.</summary>
        public bool CanUnload => visible && settlement != null;

        /// <summary>Moves the message line below the reversing camera. 0 = usual place, else a fraction of the screen height.</summary>
        public void LowerView(float below)
        {
            if (view == null) return;
            var size = view.Root.layout;
            if (!(size.width > 0 && size.height > 0)) return;
            // The view puts its first line at 12 % of the panel width.
            float shift = below <= 0 ? 0 : Mathf.Round(Mathf.Max(0, (below + 0.01f) * size.height - 0.12f * size.width));
            if (view == loweredView && shift == lowered) return;
            loweredView = view;
            lowered = shift;
            view.Root.style.translate = new UnityEngine.UIElements.Translate(0, shift);
        }

        DeliveryReceiptView loweredView;
        float lowered;

        static bool StorageError(Exception ex) => ex is System.IO.IOException ||
            ex is System.IO.InvalidDataException || ex is UnauthorizedAccessException || ex is NotSupportedException;

        void RetryBind() => initialized = false;

        void Confirm()
        {
            if (!visible || settlement == null || navigation.SavePending) return;
            try
            {
                if (Active?.Id != profile.Id || !Observe(out var box)) return;
                Finish(settlement.Confirm(key, dock, box, 0, Time.timeAsDouble));
            }
            catch (Exception ex) when (StorageError(ex))
            {
                navigation.SaveError("Nie potwierdzono wypłaty", ex, Confirm);
            }
        }

        void Finish(RampSettlement.Receipt? result)
        {
            if (result.HasValue || settlement.PaidReceipt.HasValue) ClearDock();
            if (!result.HasValue)
            {
                if (settlement.PaidReceipt.HasValue)
                    Present(false, NavText.PaidStop);
                return;
            }
            visible = false;
            settlement = null;
            recorder.Observe(truck, dock, last: true);
            Show(result.Value.Entry, recorder.Trail);
        }

        void Show(DeliveryReceipt receipt, DockTrail trail = null)
        {
            view?.Hide();
            Finale.Show(profile, receipt, trip, courseLabel, trail, dock);
        }
    }
}
