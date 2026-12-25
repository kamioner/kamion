using System;
using System.IO;
using Game.Controls;
using Game.Core;
using Game.Core.Navigation;
using Game.Platform;
using Game.UI.Layout;
using Game.UI.Navigation;
using Game.Vehicle.Physics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// Thin layer of <see cref="FirstCourseGuide"/>: reads the drive, names the controls as they are bound now, proposes the
    /// course after the menu entry "Pierwszy kurs" and shows the hint through <see cref="DeliveryDockAdapter"/>.
    /// Allocates only when the hint, the device or a binding changes.
    /// </summary>
    [DefaultExecutionOrder(50)]   // after DeliveryDockAdapter.LateUpdate
    public sealed class FirstCourseCoach : MonoBehaviour
    {
        const string FileName = "first_course.txt";
        // WORKING_VALUE: the suspension settles and the GPS gets its position before the map pauses the game.
        const float ProposeAfterS = 1.5f;

        DrivingLabBootstrap lab;
        NavStreamFollower follower;
        DeliveryDockAdapter dock;
        PcInputBridge input;
        FirstCourseGuide guide;
        bool hadFile, settled, propose, offerHere, pad, deviceKnown, wheel;
        int savedVersion;
        float readyS;

        FirstCourseGuide.Step shownStep;
        string text;
        FirstCourseGuide.Controls controls;
        readonly string[] paths = new string[5];

        [Serializable]
        sealed class StartData { public string courseId; }

        static NavTripData start;

        /// <summary>The course of a new player: data in Resources/Nav/first_course.authored.json. Null = none accepted.</summary>
        public static NavTripData StartCourse
        {
            get
            {
                if (start != null) return start;
                var chosen = Resources.Load<TextAsset>("Nav/first_course.authored");
                var trips = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
                if (chosen == null || trips == null) return null;
                var trip = JsonUtility.FromJson<NavTripsData>(trips.text).Find(JsonUtility.FromJson<StartData>(chosen.text).courseId);
                if (trip == null || !trip.surveyAccepted || trip.tiles == null || trip.tiles.Length == 0)
                {
                    Debug.LogWarning("[GUIDE] start course missing or not accepted");
                    return null;
                }
                return start = trip;
            }
        }

        /// <summary>This start was made for the first course: from the menu, or -first_course 1 with -scene (evidence runs).</summary>
        public static bool Requested => StartRequest.FirstCourse || PlatformServices.Create().GetLaunchArgument("first_course") == "1";

        static string FilePath => Path.Combine(GameDataPath.Root, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            foreach (var bootstrap in FindObjectsByType<DrivingLabBootstrap>(FindObjectsSortMode.None))
            {
                if (bootstrap.gameObject.scene != scene || !bootstrap.TryGetComponent(out NavStreamFollower nav) ||
                    bootstrap.TryGetComponent<FirstCourseCoach>(out _)) continue;
                bool proposed = Requested;
                StartRequest.ConsumeFirstCourse();
                var loaded = Read(out bool exists);
                if (!loaded.Pending) continue;
                var coach = bootstrap.gameObject.AddComponent<FirstCourseCoach>();
                coach.lab = bootstrap;
                coach.follower = nav;
                coach.guide = loaded;
                coach.hadFile = exists;
                coach.savedVersion = loaded.Version;
                coach.propose = coach.offerHere = proposed;
            }
        }

        /// <summary>Menu entry for a player who has not finished the first course; null = no entry.</summary>
        public static string MenuLabel()
        {
            try
            {
                var saved = Read(out bool exists);
                if (!saved.Pending) return null;
                if (saved.State == FirstCourseGuide.Status.InProgress) return FirstCourseGuide.MenuResume;
                if (exists) return FirstCourseGuide.MenuNew;
                // Saves from before this guide: a ledger of the old single company or any delivery.
                if (File.Exists(Path.Combine(GameDataPath.Root, "deliveries.bin"))) return null;
                var company = new CompanyProfile.Store().Active;
                return company == null || company.ReadDeliveries().Deliveries.Count == 0 ? FirstCourseGuide.MenuNew : null;
            }
            catch (Exception e)
            {
                // A damaged company save has its own message. The menu must open anyway.
                Debug.LogWarning("[GUIDE] no first-course entry: " + e.Message);
                return null;
            }
        }

        static FirstCourseGuide Read(out bool exists)
        {
            exists = false;
            try
            {
                exists = File.Exists(FilePath);
                return FirstCourseGuide.Load(exists ? File.ReadAllText(FilePath) : null);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[GUIDE] progress not read: " + e.Message);
                return new FirstCourseGuide(FirstCourseGuide.Status.NotNeeded);
            }
        }

        void Save()
        {
            if (guide.Version == savedVersion) return;
            savedVersion = guide.Version;
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, guide.Save());
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[GUIDE] progress not saved: " + e.Message);
            }
        }

        void OnDisable() => Show(FirstCourseGuide.Step.None, false);

        void LateUpdate()
        {
            var nav = follower ? follower.nav : null;
            if (nav == null || lab.vehicle == null || !lab.vehicle.Initialized || !follower.Settled) return;
            if (dock == null && !TryGetComponent(out dock)) return;
            if (!settled)
            {
                settled = true;
                if (!hadFile) guide.SkipIfExperienced(follower.ActiveProfile?.ReadDeliveries().Deliveries.Count ?? 0);
            }

            var active = follower.Offers?.Active;
            bool paid = active != null && active.Current == DeliveryFlow.Stage.Unloaded;
            bool course = active != null && !paid && active.Current != DeliveryFlow.Stage.Abandoned;
            Propose(nav, course);

            var vehicle = lab.vehicle;
            var drive = vehicle.Input;
            var gps = nav.Guidance;
            var turn = Maneuver.Continue;
            if (gps.HasRoute && gps.OnRoute && gps.Next >= 0 && nav.Path != null && gps.Next < nav.Path.ManType.Length)
                turn = nav.Path.ManType[gps.Next];
            bool sharp = turn == Maneuver.Right || turn == Maneuver.SharpRight || turn == Maneuver.Left || turn == Maneuver.SharpLeft;
            var step = guide.Tick(new FirstCourseGuide.Observation
            {
                Course = course,
                Paid = paid,
                OfferHere = offerHere && !propose,
                ParkingBrake = drive.ParkingBrake,
                Drive = drive.Selector == GearSelector.Drive,
                Reverse = drive.Selector == GearSelector.Reverse,
                SpeedKmh = vehicle.SpeedKmh,
                OnRoute = gps.HasRoute && gps.OnRoute,
                SlowTurn = sharp || turn == Maneuver.Roundabout,
                SharpTurn = sharp,
                TurnM = gps.NextM,
                Dock = dock.Phase
            }, Time.deltaTime);
            Save();
            bool labels = ReadControls();
            Show(HudPreferences.Current.HintsOff ? FirstCourseGuide.Step.None : step, labels);
            if (!guide.Pending && step == FirstCourseGuide.Step.None) enabled = false;   // nothing more to teach
        }

        void Propose(NavigationService nav, bool course)
        {
            if (!propose) return;
            if (course) { propose = false; return; }
            if (!nav.Ready || !nav.HasPosition || nav.RefreshTripChoices == null || UiFocus.HasModal) return;
            readyS += Time.deltaTime;
            if (readyS < ProposeAfterS) return;
            propose = false;
            var map = GetComponentInChildren<FullMapView>(true);
            if (map != null) map.OpenOffer(StartCourse?.id);
        }

        void Show(FirstCourseGuide.Step step, bool labelsChanged)
        {
            if (dock == null) return;
            if (step != shownStep || labelsChanged)
            {
                shownStep = step;
                text = FirstCourseGuide.Text(step, controls);
            }
            bool line = FirstCourseGuide.InDockLine(step, dock.Phase);
            dock.Instruction = line ? text : null;
            dock.ShowGuide(line || FullMapView.IsOpen || UiFocus.HasModal ? null : text);
        }

        // ------------------------------------------------------------------ control names

        bool ReadControls()
        {
            if (input == null && !TryGetComponent(out input)) return false;
            if (input.Actions == null) return false;
            bool before = pad, wheelBefore = wheel;
            ReadDevice();
            wheel = lab.PcWheel.Input.Connected;
            var set = pad ? input.Actions.Gamepad : input.Actions.Keyboard;
            bool changed = before != pad || wheelBefore != wheel;
            changed |= Changed(0, set.ParkingBrake);
            changed |= Changed(1, set.Throttle);
            changed |= Changed(2, set.Brake);
            changed |= Changed(3, set.SelectDrive);
            changed |= Changed(4, set.SelectReverse);
            if (!changed) return false;
            controls.Parking = Label(0, set.ParkingBrake);
            controls.Throttle = Pedal("pedał gazu", Label(1, set.Throttle));
            controls.Brake = Pedal("pedał hamulca", Label(2, set.Brake));
            controls.Drive = Label(3, set.SelectDrive);
            controls.Reverse = Label(4, set.SelectReverse);
            return true;
        }

        // The device touched last. A resting stick drifts, so only clear input counts.
        void ReadDevice()
        {
            var gamepad = Gamepad.current;
            var keys = Keyboard.current;
            if (!deviceKnown)
            {
                deviceKnown = true;
                pad = gamepad != null && (keys == null || gamepad.lastUpdateTime > keys.lastUpdateTime);
            }
            if (keys != null && keys.anyKey.isPressed) pad = false;
            else if (gamepad == null) pad = false;
            else if (gamepad.leftStick.ReadValue().sqrMagnitude > 0.25f || gamepad.rightTrigger.isPressed || gamepad.leftTrigger.isPressed ||
                     gamepad.buttonSouth.isPressed || gamepad.buttonWest.isPressed || gamepad.buttonEast.isPressed ||
                     gamepad.buttonNorth.isPressed || gamepad.selectButton.isPressed) pad = true;
        }

        bool Changed(int slot, InputAction action)
        {
            string path = null;
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if (b.isComposite || string.IsNullOrEmpty(b.effectivePath)) continue;
                path = b.effectivePath;
                break;
            }
            if (paths[slot] == path) return false;
            paths[slot] = path;
            return true;
        }

        string Label(int slot, InputAction action)
        {
            string path = paths[slot];
            if (path == null) return null;
            if (pad) return DrivingActionCatalog.GamepadControlLabel(path);
            string label = DrivingActionCatalog.KeyboardControlLabel(path);
            if (label != null) return label;
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
                if (bindings[i].effectivePath == path)
                    return action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
            return path;
        }

        string Pedal(string pedal, string label) => !wheel ? label : label == null ? pedal : pedal + " lub " + label;
    }
}
