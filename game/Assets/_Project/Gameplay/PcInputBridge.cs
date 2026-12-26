using System.Collections.Generic;
using UnityEngine.InputSystem;
using Game.Cameras;
using Game.Controls;
using Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// Installs the full PC inputs (ADR 0264) into a <see cref="DrivingLabBootstrap"/>: the rebindable keyboard and the
    /// gamepad take the old fixed-key keyboard's place in the <see cref="DriverInputMixer"/> (ahead of the touch wheel),
    /// the binding overrides and pad tuning are loaded from <see cref="InputBindingsStore"/>, and the view commands
    /// (camera, mirrors, look, horn) are applied each frame. Attached automatically after a scene load so the shared
    /// composition root (and its parallel edits, ADR 0261 / 0262) is not touched; the lead may replace the hook with
    /// one explicit <c>AddComponent&lt;PcInputBridge&gt;()</c> line in the bootstrap (ADR 0264, "Scalenie").
    /// Allocation-free per frame.
    /// </summary>
    [DefaultExecutionOrder(-150)]   // after the bootstrap's Awake (-200); before its Update reads the mixer
    public sealed class PcInputBridge : MonoBehaviour
    {
        /// <summary>Set by the bootstrap (one line, see ADR 0264) to toggle the mirror insets; null = command ignored.</summary>
        public static System.Action ToggleMirrorInsets;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ToggleMirrorInsets = null;
            Confirm = OpenJobs = null;
        }

        /// <summary>What the player can confirm now (unload, next job); null = nothing. Enter, or the camera button of the pad,
        /// which changes the camera only while there is nothing to confirm. The parking brake button stays a brake.</summary>
        public static System.Action Confirm;
        /// <summary>Enter while driving with nothing to confirm: the map with the jobs.</summary>
        public static System.Action OpenJobs;

        string lastConfirmPath, lastConfirmLabel;

        /// <summary>Controls of <see cref="Confirm"/> as they are bound now, for the button text.</summary>
        public string ConfirmLabel
        {
            get
            {
                if (UnityEngine.InputSystem.Gamepad.current == null || Actions == null) return "Enter";
                var bindings = Actions.Gamepad.CycleCamera.bindings;
                for (int i = 0; i < bindings.Count; i++)
                {
                    string path = bindings[i].effectivePath;
                    if (string.IsNullOrEmpty(path)) continue;
                    if (path != lastConfirmPath)
                    {
                        lastConfirmPath = path;
                        lastConfirmLabel = "Enter lub " + DrivingActionCatalog.GamepadControlLabel(path);
                    }
                    return lastConfirmLabel;
                }
                return "Enter";
            }
        }

        // Read effective paths on demand, including both keyboard pairs and player overrides.
        public IEnumerable<(string action, string keyboard, string pad)> PauseBindings()
        {
            yield return ("Pauza", "Esc lub prawy przycisk myszy", "Start");
            if (OpenJobs != null) yield return ("Mapa i zlecenia", "Enter", "—");
            if (Actions == null) yield break;
            if (OpenJobs != null || Confirm != null)
                yield return ("Potwierdzenie dostawy", "Enter", BindingNames(Actions.Gamepad.CycleCamera, true));
            foreach (var def in DrivingActionCatalog.All)
            {
                if (!def.Visible) continue;
                string keyboard = def.VisibleOn(false) ? BindingNames(Actions.Keyboard.Map.FindAction(def.Name), false) : "—";
                string pad = BindingNames(Actions.Gamepad.Map.FindAction(def.Name), true);
                string name = def.Name == DrivingActionCatalog.HudDetail ? "Więcej wskazań" : def.LabelPl;
                yield return (name, keyboard, pad);
            }
        }

        static string BindingNames(InputAction action, bool pad)
        {
            var labels = new List<string>();
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isComposite) continue;
                string path = binding.effectivePath;
                if (string.IsNullOrEmpty(path) && !binding.isPartOfComposite) continue;
                string label;
                if (pad)
                {
                    label = DrivingActionCatalog.GamepadControlLabel(path);
                    if (path.EndsWith("/" + label, System.StringComparison.Ordinal)) label = "—";
                }
                else
                {
                    label = DrivingActionCatalog.KeyboardControlLabel(path) ??
                        action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                    if (string.IsNullOrWhiteSpace(label) || label.Contains("<")) label = "—";
                }
                if (binding.isPartOfComposite && binding.name == "positive" && labels.Count > 0)
                    labels[labels.Count - 1] += " / " + label;
                else labels.Add(label);
            }
            return labels.Count == 0 ? "—" : string.Join("  ·  ", labels);
        }

        public DrivingLabBootstrap Bootstrap { get; private set; }
        public DrivingActions Actions { get; private set; }
        public GamepadDriverInput Pad { get; private set; }
        public KeyboardBindingsDriverInput Keys { get; private set; }
        public PadKeyboardFeel Feel { get; private set; }
        public InputBindingsStore Store { get; private set; }
        string m_Path;
        CameraRig m_Rig;
        bool m_Installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachAll();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => AttachAll();

        static void AttachAll()
        {
            foreach (var b in FindObjectsByType<DrivingLabBootstrap>(FindObjectsSortMode.None))
                if (b.GetComponent<PcInputBridge>() == null) b.gameObject.AddComponent<PcInputBridge>();
        }

        void Start()
        {
            Bootstrap = GetComponent<DrivingLabBootstrap>();
            if (Bootstrap == null) { enabled = false; return; }
            Feel = PadKeyboardFeel.LoadDefault();
            m_Path = InputBindingsStore.DefaultPath;
            Store = InputBindingsStore.LoadFromFile(m_Path, Feel);
            Actions = new DrivingActions();
            if (!Actions.LoadOverrides(Store.OverridesJson)) Store.OverridesJson = "";
            Actions.Enable();
            RefreshShortcuts();
            Pad = new GamepadDriverInput(Actions.Gamepad, Feel, Store.Tuning);
            Keys = new KeyboardBindingsDriverInput(Actions.Keyboard, Feel, Store.Tuning);
            var mixer = Bootstrap.Mixer;
            mixer.InsertBefore(Bootstrap.Keyboard, Pad);
            mixer.InsertBefore(Bootstrap.Keyboard, Keys);
            Bootstrap.Keyboard.Enabled = false;   // same default keys, now rebindable with ramps by speed (ADR 0264)
            m_Installed = true;
            ControlSettingsPanel.OpenInputBindings = OpenBindings;
            Debug.Log("[CONTROLS] pc-input installed schema=" + Store.Schema + " overrides=" + (Store.OverridesJson.Length > 0 ? "yes" : "no"));
        }

        void Update()
        {
            if (!m_Installed || Game.UI.Skins.MainMenu.MainMenuScreen.Paused) return;
            // View commands of the frame just sampled by the bootstrap's Update (it runs first, order -200).
            var v = Pad.View; var k = Keys.View;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool enter = kb != null && !Bootstrap.Mixer.MenuGateActive && !Game.UI.Layout.UiFocus.HasModal &&
                !kb.altKey.isPressed &&   // Alt+Enter switches the full screen
                (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (Confirm != null)
            {
                bool pressed = enter || v.CycleCamera;
                v.CycleCamera = false;
                if (pressed) Confirm();
            }
            else if (enter && ((!enterBound && kb.enterKey.wasPressedThisFrame) ||
                               (!numpadEnterBound && kb.numpadEnterKey.wasPressedThisFrame)))
                OpenJobs?.Invoke();
            if (m_Rig == null && Bootstrap.mainCamera != null) Bootstrap.mainCamera.TryGetComponent(out m_Rig);
            if (m_Rig != null)
            {
                if (v.CycleCamera || k.CycleCamera) m_Rig.NextMode();
                Vector2 look = v.LookDegS + k.LookDegS;
                if (look.sqrMagnitude > 0f && m_Rig.lookDegPerPixel > 1e-6f)
                    m_Rig.AddLookDelta(look * (Time.unscaledDeltaTime / m_Rig.lookDegPerPixel));
            }
            if ((v.ToggleMirrorInsets || k.ToggleMirrorInsets) && ToggleMirrorInsets != null) ToggleMirrorInsets();
            if (v.ToggleHudDetail || k.ToggleHudDetail) HudPreferences.ToggleDetail();   // ADR 0283: key I (rebindable), key press only
            if (v.CycleWipers || k.CycleWipers) Bootstrap.vehicle.Wipers.CycleMode();
            if (v.Horn || k.Horn) Game.Core.AudioCues.HornHeld = true;   // the bootstrap writes the K key each frame; OR the bindings in
        }

        void OpenBindings(Transform parent)
        {
            if (!m_Installed) return;
            InputBindingsPanel.Create(parent, Actions, Store, Feel, Save, ApplyTuning);
        }

        /// <summary>Copies the overrides from the actions into the store and writes the file (settings screen edits).</summary>
        public void Save()
        {
            RefreshShortcuts();
            Actions.SaveTo(Store, m_Path);
        }

        bool enterBound, numpadEnterBound;

        void RefreshShortcuts()
        {
            enterBound = Actions.UsesKey("<Keyboard>/enter");
            numpadEnterBound = Actions.UsesKey("<Keyboard>/numpadEnter");
            if (TryGetComponent(out NavStreamFollower follower) && follower.nav)
                follower.nav.GpsKeyInUse = Actions.UsesKey("<Keyboard>/n");
        }

        void ApplyTuning()
        {
            Pad.Tuning = Store.Tuning;
            Keys.Tuning = Store.Tuning;
            Save();
        }

        // Drop the pre-switch ramps even if there were no samples while the window was inactive.
        void OnApplicationFocus(bool focus)
        {
            Keys?.SampleBlocked(0f, default);
            Pad?.SampleBlocked(0f, default);
        }

        void OnDestroy()
        {
            if (ControlSettingsPanel.OpenInputBindings == (System.Action<Transform>)OpenBindings) ControlSettingsPanel.OpenInputBindings = null;
            Actions?.Dispose();
        }
    }
}
