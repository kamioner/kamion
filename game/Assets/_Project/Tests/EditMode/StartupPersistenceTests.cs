using System;
using System.IO;
using Game.Controls;
using Game.Core.Settings;
using NUnit.Framework;

namespace Game.Tests
{
    public class StartupPersistenceTests
    {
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
    }
}
