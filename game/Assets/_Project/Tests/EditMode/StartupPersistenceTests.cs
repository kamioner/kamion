using System;
using System.IO;
using Game.Controls;
using Game.Core.Settings;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Game.Tests
{
    public class StartupPersistenceTests
    {
        const string LegacyAction = "DrivingKeyboard/LegacyParkingBrake";
        const string CurrentAction = "DrivingKeyboard/ParkingBrake";

        string m_Directory;

        [SetUp]
        public void SetUp()
        {
            m_Directory = Path.Combine(Path.GetTempPath(), "kamion-startup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(m_Directory, true);

        [TestCase(null, false, false)]
        [TestCase("", true, false)]
        [TestCase("{\"volumes\":{\"master\":", true, false)]
        [TestCase("{\"volumes\":{\"master\":0.5}} trailing {}", true, false)]
        [TestCase("{\"volumes\":{\"master\":0.5}}", false, true)]
        [TestCase("{\"schemaVersion\":9,\"volumes\":{\"master\":0.5,\"later\":true},\"extra\":[{}]}", false, true)]
        public void PcSettings_LoadsDefaultsAndKnownFields(string json, bool corrupt, bool custom)
        {
            var store = new PcSettingsStore(m_Directory);
            if (json != null) File.WriteAllText(store.FilePath, json);
            var loaded = store.Load(out var report);
            Assert.AreEqual(custom ? 0.5f : 1f, loaded.volumes.master);
            Assert.AreEqual(1f, loaded.volumes.engine);
            Assert.IsTrue(loaded.volumes.gpsVoice);
            Assert.AreEqual(PcSettingsData.DefaultFpsCap, loaded.fpsCap);
            Assert.AreEqual(corrupt, report.Corrupt);
            Assert.AreEqual(corrupt, File.Exists(store.CorruptPath));
            if (corrupt) Assert.AreEqual(json, File.ReadAllText(store.CorruptPath));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{\"schema\":1 \"stickExponent\":2}")]
        [TestCase("{\"schema\":1,\"stickExponent\":2} trailing {}")]
        [TestCase("{\"schema\":1,\"newField\":[{\"x\":]}]")]
        public void Bindings_UnusableFilesUseDefaultsAndKeepEvidence(string json)
        {
            var feel = PadKeyboardFeel.Defaults();
            string path = Path.Combine(m_Directory, InputBindingsStore.FileName);
            if (json != null) File.WriteAllText(path, json);
            var loaded = InputBindingsStore.LoadFromFile(path, feel);
            Assert.AreEqual(feel.stickExponent, loaded.Tuning.StickExponent);
            Assert.IsEmpty(loaded.OverridesJson);
            Assert.AreEqual(json != null, File.Exists(path + ".bad"));
            if (json != null) Assert.AreEqual(json, File.ReadAllText(path + ".bad"));
        }

        [TestCase("{\"stickExponent\":2}")]
        [TestCase("{\"schema\":7,\"stickExponent\":2,\"unknown\":{\"nested\":[1,true,\"a]b\"]}}")]
        public void Bindings_KeepsKnownTuningAndDefaultsMissingFields(string json)
        {
            var feel = PadKeyboardFeel.Defaults();
            string path = Path.Combine(m_Directory, InputBindingsStore.FileName);
            File.WriteAllText(path, json);
            var loaded = InputBindingsStore.LoadFromFile(path, feel);
            Assert.AreEqual(2f, loaded.Tuning.StickExponent);
            Assert.AreEqual(feel.stickDeadZone, loaded.Tuning.StickDeadZone);
            Assert.IsFalse(File.Exists(path + ".bad"));
        }

        [Test]
        public void Bindings_BadEmbeddedJsonKeepsGoodTuningOnBothLoads()
        {
            var feel = PadKeyboardFeel.Defaults();
            string path = Path.Combine(m_Directory, InputBindingsStore.FileName);
            const string json = "{\"schema\":1,\"stickExponent\":2,\"overrides\":\"{broken\"}";
            File.WriteAllText(path, json);
            for (int i = 0; i < 2; i++)
            {
                var loaded = InputBindingsStore.LoadFromFile(path, feel);
                Assert.AreEqual(2f, loaded.Tuning.StickExponent);
                Assert.IsEmpty(loaded.OverridesJson);
                Assert.AreEqual(json, File.ReadAllText(path + ".bad"));
            }
        }

        [TestCase(0, "", "")]
        [TestCase(1, " ", "  ")]
        [TestCase(9, "\t", "\n\t ")]
        public void Bindings_RenameOnlyBindingActionAndUseSavedKey(int schema, string beforeColon, string afterColon)
        {
            var feel = PadKeyboardFeel.Defaults();
            string path = Path.Combine(m_Directory, InputBindingsStore.FileName);
            using var actions = new DrivingActions();
            string bindingId = actions.Keyboard.ParkingBrake.bindings[0].id.ToString();

            string Document(string action) =>
                "{\"bindings\":[{\"id\":\"" + bindingId + "\",\"action\"" + beforeColon + ":" + afterColon +
                "\"" + action + "\",\"path\":\"<Keyboard>/f8\",\"interactions\":\"null\",\"processors\":\"null\"," +
                "\"note\":\"" + LegacyAction + "\",\"objectText\":\"{\\\"action\\\":\\\"" + LegacyAction + "\\\"}\"," +
                "\"extra\":{\"action\":\"" + LegacyAction + "\",\"nested\":[null,true,9007199254740993,{\"x\":\"}\\\"[\"}]}}]," +
                "\"extra\":{\"bindings\":[{\"action\":\"" + LegacyAction + "\"}]}}";

            string legacy = Document(LegacyAction);
            if (schema == 0) File.WriteAllText(path, legacy);
            else
            {
                var store = InputBindingsStore.Defaults(feel);
                store.Tuning.StickExponent = 2f;
                store.OverridesJson = legacy;
                string wrapper = store.ToJson().Replace("\"schema\":1", "\"schema\":" + schema);
                File.WriteAllText(path, wrapper.Insert(wrapper.Length - 1, ",\"future\":{\"nested\":[true,{\"action\":\"" + LegacyAction + "\"}]}"));
            }

            string originalFile = File.ReadAllText(path);
            var loaded = InputBindingsStore.LoadFromFile(path, feel);
            Assert.AreEqual(schema == 0 ? feel.stickExponent : 2f, loaded.Tuning.StickExponent);
            Assert.AreEqual(legacy, loaded.OverridesJson);
            Assert.IsFalse(File.Exists(path + ".bad"));

            string migrated = InputBindingsStore.RenameActions(loaded.OverridesJson, new[,] { { LegacyAction, CurrentAction } });
            Assert.AreEqual(Document(CurrentAction), migrated, "Only the binding action value changes");
            Assert.AreEqual(originalFile, File.ReadAllText(path));
            Assert.IsTrue(actions.LoadOverrides(migrated));
            Assert.AreEqual("<Keyboard>/f8", actions.Keyboard.ParkingBrake.bindings[0].effectivePath);

            var originalSettings = InputSystem.settings;
            var settings = UnityEngine.Object.Instantiate(originalSettings);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                // Enable player updates only on the temporary EditMode settings.
                InputSystem.settings = settings;
                settings.SetInternalFeatureFlag("RUN_PLAYER_UPDATES_IN_EDIT_MODE", true);
                actions.Asset.devices = new InputDevice[] { keyboard };
                actions.Enable();
                InputSystem.Update();
                var intent = new DriverIntent();
                var view = new ViewCommands();
                actions.Keyboard.ReadCommands(ref intent, ref view);
                Assert.IsFalse(intent.ToggleParkingBrake);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F8));
                InputSystem.Update();
                Assert.IsTrue(keyboard.f8Key.isPressed);
                actions.Keyboard.ReadCommands(ref intent, ref view);
                Assert.IsTrue(intent.ToggleParkingBrake);
            }
            finally
            {
                actions.Disable();
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings = originalSettings;
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Bindings_RenamesEscapedActionAndKeepsOtherTokensVerbatim()
        {
            const string original = "{\"bind\\u0069ngs\":[{\"act\\u0069on\":\"DrivingKeyboard\\/LegacyParkingBrake\"}," +
                "{\"action\":\"DrivingKeyboard/LegacyParkingBrakeMore\"},{\"action\":null}]}";
            const string expected = "{\"bind\\u0069ngs\":[{\"act\\u0069on\":\"custom\\\"action\\\\name\\n\"}," +
                "{\"action\":\"DrivingKeyboard/LegacyParkingBrakeMore\"},{\"action\":null}]}";
            Assert.AreEqual(expected,
                InputBindingsStore.RenameActions(original, new[,] { { LegacyAction, "custom\"action\\name\n" } }));
        }

        [TestCase("{\"bindings\":[{\"action\":\"DrivingKeyboard/LegacyParkingBrake\"")]
        [TestCase("{\"bindings\":{\"action\":\"DrivingKeyboard/LegacyParkingBrake\"}}")]
        public void Bindings_InvalidOverridesAreNotPartiallyRenamed(string json)
        {
            Assert.AreEqual(json, InputBindingsStore.RenameActions(json, new[,] { { LegacyAction, CurrentAction } }));
            string path = Path.Combine(m_Directory, InputBindingsStore.FileName);
            File.WriteAllText(path, json);
            var loaded = InputBindingsStore.LoadFromFile(path, PadKeyboardFeel.Defaults());
            Assert.IsEmpty(loaded.OverridesJson);
            Assert.AreEqual(json, File.ReadAllText(path + ".bad"));
        }
    }
}
