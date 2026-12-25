using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Game.Core;
using Game.Core.Navigation;
using Game.Editor.Audio;
using Game.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// ADR 0328: GPS voice "Kamion GPS" - every clip <see cref="NavVoice"/> can order exists in the pack (manifest, WAV,
    /// imported AudioClip, bank lookup), the playback queue never overlaps announcements and the player plays in order.
    /// </summary>
    public sealed class NavVoicePlayer0328Tests
    {
        [Test]
        public void Invalid_Manifest_Copy_Leaves_The_Previous_Bank_Intact()
        {
            Assert.IsTrue(GpsVoiceImporter.Import());
            var bank = AssetDatabase.LoadAssetAtPath<NavVoiceBank>(GpsVoiceImporter.BankPath);
            var original = bank.clips;
            var copy = GpsVoiceImporter.ReadManifest();
            var entries = new List<GpsVoiceImporter.Clip>(copy.clips);
            const string key = "GPS_B07_02";
            int index = entries.FindIndex(c => c.key == key);
            var middle = entries[index];
            entries.RemoveAt(index);
            Reject("Missing");
            entries.Add(middle);
            entries.Add(middle);
            Reject("Duplicate");
            entries.RemoveAt(entries.Count - 1);
            middle.sha256 = "bad";
            Reject("SHA-256");

            void Reject(string reason)
            {
                copy.clips = entries.ToArray();
                copy.clip_count = entries.Count;
                var error = Assert.Throws<InvalidDataException>(() => GpsVoiceImporter.ImportManifest(copy));
                StringAssert.Contains(reason, error.Message);
                StringAssert.Contains(key, error.Message);
                Assert.AreSame(original, bank.clips);
                Assert.IsNotNull(bank.Get(7, 2));
            }
        }

        [Test]
        public void Manifest_Covers_Every_Orderable_Key_With_A_Valid_Wav()
        {
            var man = GpsVoiceImporter.ReadManifest();
            Assert.IsNotNull(man, GpsVoiceImporter.ManifestPath);
            var have = new Dictionary<VoiceClip, GpsVoiceImporter.Clip>();
            foreach (var c in man.clips)
            {
                var k = new VoiceClip((byte)c.block, (byte)c.index);
                Assert.IsFalse(have.ContainsKey(k), "duplicate key " + c.key);
                have[k] = c;
                Assert.AreEqual($"GPS_B{c.block:00}_{c.index:00}", c.key);
                Assert.IsFalse(string.IsNullOrEmpty(c.text), c.key);
                Assert.That(c.lufs, Is.InRange(-17.5f, -15.5f), c.key + " loudness");
            }
            foreach (var k in GpsVoiceImporter.RequiredKeys())
            {
                Assert.IsTrue(have.TryGetValue(k, out var c), "no clip for " + k);
                string wav = Path.Combine(EditorTools.ProjectRoot, GpsVoiceImporter.VoiceDir, c.file);
                Assert.IsTrue(File.Exists(wav), wav);
                var bytes = File.ReadAllBytes(wav);
                Assert.Greater(bytes.Length, 1000, wav + " (LFS pointer instead of audio?)");
                using var sha = SHA256.Create();
                string hex = System.BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                Assert.AreEqual(c.sha256, hex, wav);
            }
            var required = GpsVoiceImporter.RequiredKeys();
            Assert.AreEqual(98, required.Count);
            var extra = new HashSet<VoiceClip>(have.Keys);
            extra.ExceptWith(required);
            CollectionAssert.AreEquivalent(new[] { new VoiceClip(14, 1), new VoiceClip(14, 2) }, extra);
        }

        [Test]
        public void Imported_Bank_Resolves_Every_Orderable_Key()
        {
            Assert.IsTrue(GpsVoiceImporter.Import());
            var bank = AssetDatabase.LoadAssetAtPath<NavVoiceBank>(GpsVoiceImporter.BankPath);
            Assert.IsNotNull(bank);
            Assert.IsNotNull(MonoScript.FromScriptableObject(bank), "NavVoiceBank must live in NavVoiceBank.cs (player serialisation)");
            bank.Build();
            var host = new GameObject("gps-complete");
            try
            {
                var player = NavVoicePlayer.Install(host, new NavVoiceAnnouncer(), bank);
                foreach (var key in GpsVoiceImporter.RequiredKeys())
                {
                    player.Enqueue(new[] { key }, 1);
                    Assert.AreEqual(1, player.Queue.Count, key.ToString());
                    player.Queue.Clear();
                }
                Assert.Zero(player.Missing);
            }
            finally { Object.DestroyImmediate(host); }
            foreach (var k in GpsVoiceImporter.RequiredKeys())
            {
                var clip = bank.Get(k);
                Assert.IsNotNull(clip, "bank misses " + k);
                Assert.AreEqual(1, clip.channels, k.ToString());
                Assert.That(clip.length, Is.InRange(0.3f, 4f), k.ToString());
            }
            Assert.IsNull(bank.Get(11, 1), "B11 is not ordered by the code and not in the pack");
            Assert.IsNull(bank.Get(0, 0));
            var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(bank.Get(new VoiceClip(4, 1))));
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, imp.defaultSampleSettings.loadType);
            Assert.AreEqual(AudioCompressionFormat.PCM, imp.GetOverrideSampleSettings(VehicleAudioPostprocessor.PcGroup).compressionFormat);
        }

        [Test]
        public void Queue_Plays_In_Order_And_Newer_Pending_Announcement_Replaces_Older()
        {
            var q = new NavVoiceClipQueue();
            q.Begin(); q.Add(new VoiceClip(4, 1)); q.Add(new VoiceClip(12, 1));
            Assert.IsTrue(q.TryNext(out var c, out bool first));
            Assert.AreEqual(new VoiceClip(4, 1), c); Assert.IsTrue(first);
            // a new announcement while the first one speaks: the first finishes, then the new one
            q.Begin(); q.Add(new VoiceClip(1, 1));
            Assert.IsTrue(q.TryNext(out c, out bool n2)); Assert.AreEqual(new VoiceClip(12, 1), c); Assert.IsFalse(n2);
            // another announcement before the waiting one started: the waiting one is dropped
            q.Begin(); q.Add(new VoiceClip(8, 2)); q.Add(new VoiceClip(9, 1));
            Assert.IsTrue(q.TryNext(out c, out bool n3)); Assert.AreEqual(new VoiceClip(8, 2), c); Assert.IsTrue(n3);
            Assert.IsTrue(q.TryNext(out c, out _)); Assert.AreEqual(new VoiceClip(9, 1), c);
            Assert.IsFalse(q.TryNext(out _, out _));
            Assert.AreEqual(1, q.Dropped);
        }

        [Test]
        public void Queue_Is_Bounded_And_Ignores_Empty_Keys()
        {
            var q = new NavVoiceClipQueue();
            q.Begin();
            Assert.IsFalse(q.Add(default));
            for (int i = 0; i < NavVoiceClipQueue.Capacity; i++) Assert.IsTrue(q.Add(new VoiceClip(2, 1)));
            Assert.IsFalse(q.Add(new VoiceClip(2, 2)));
            Assert.AreEqual(NavVoiceClipQueue.Capacity, q.Count);
        }

        [Test]
        public void Overflow_Preserves_Playing_Tail_Without_Adding_A_Prefix()
        {
            var q = new NavVoiceClipQueue();
            var full = new VoiceClip[NavVoiceClipQueue.Capacity];
            for (int i = 0; i < full.Length; i++) full[i] = new VoiceClip(1, 1);
            Assert.IsTrue(q.TryEnqueue(full, full.Length));
            Assert.IsTrue(q.TryNext(out _, out _));
            Assert.IsFalse(q.TryEnqueue(full, 2));
            Assert.AreEqual(full.Length - 1, q.Count);
        }

        [Test]
        public void Player_Rejects_Broken_Announcement_And_Plays_Next_Turn_Once()
        {
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            var a = AudioClip.Create("a", 4410, 1, 44100, false);
            var b = AudioClip.Create("b", 4410, 1, 44100, false);
            bank.blocks = new byte[] { 4, 12 }; bank.indices = new byte[] { 1, 1 }; bank.clips = new[] { a, b };
            var go = new GameObject("navvoice-test");
            try
            {
                var ann = new NavVoiceAnnouncer();
                var p = NavVoicePlayer.Install(go, ann, bank);
                Assert.IsNotNull(p);
                Assert.IsTrue(ann.Active, "player subscribes to Spoken");
                var buf = new[] { new VoiceClip(4, 1), new VoiceClip(7, 2), new VoiceClip(12, 1) };
                ann.Spoken(buf, 3);
                p.Step(0.02f);
                Assert.Zero(p.Played);
                Assert.Zero(p.Queue.Count);
                Assert.IsNull(p.Pending);
                Assert.Zero(p.Duck01);
                ann.Spoken(new[] { buf[0], buf[2] }, 2);
                var seen = new List<AudioClip>();
                AudioClip last = null;
                for (int i = 0; i < 200; i++)
                {
                    p.Step(0.02f);
                    if (p.Source.clip != last) { last = p.Source.clip; seen.Add(last); }
                    if (p.Speaking) p.Source.Stop();   // EditMode: end the clip at once, the gap logic still applies
                }
                CollectionAssert.AreEqual(new[] { a, b }, seen);
                Assert.AreEqual(1, p.Missing, "one missing middle clip");
                Assert.AreEqual(2, p.Played);
                Assert.AreEqual(0f, p.Source.spatialBlend, "2D cab voice");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(bank);
                Object.DestroyImmediate(a); Object.DestroyImmediate(b);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MapPause_FreezesEngineAndAmbientDuckAndClipGap(bool moreClips)
        {
            bool paused = AudioListener.pause, gps = AudioMixLevels.GpsVoice;
            float master = AudioMixLevels.Master, ui = AudioMixLevels.Ui, duck = AudioMixLevels.VoiceDuck01;
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            var clip = AudioClip.Create("map-gap", 4410, 1, 44100, false);
            bank.blocks = new byte[] { 4 }; bank.indices = new byte[] { 1 }; bank.clips = new[] { clip };
            var go = new GameObject("map-pause");
            try
            {
                AudioListener.pause = false;
                AudioMixLevels.Set(1f, AudioMixLevels.Engine, AudioMixLevels.Ambient, 1f);
                AudioMixLevels.SetGpsVoice(true);
                var p = NavVoicePlayer.Install(go, new NavVoiceAnnouncer(), bank);
                var key = new VoiceClip(4, 1);
                p.Enqueue(new[] { key, key }, moreClips ? 2 : 1);
                p.Step(moreClips ? 0.02f : NavVoicePlayer.DuckAttackS);
                p.Source.Stop(); // end of the first clip
                p.Step(0.02f);
                if (moreClips) Assert.AreSame(clip, p.Pending);
                float before = AudioMixLevels.DuckGain;
                AudioListener.pause = true;
                for (int i = 0; i < 10; i++) p.Step(0.02f);
                TestContext.WriteLine($"before={before} paused={AudioMixLevels.DuckGain} played={p.Played}");
                Assert.AreEqual(before, AudioMixLevels.DuckGain);
                Assert.AreEqual(1, p.Played);
                if (moreClips) Assert.AreSame(clip, p.Pending);
                AudioListener.pause = false;
                p.Step(0.02f);
                Assert.AreEqual(1, p.Played);
                if (moreClips)
                {
                    p.Step(0.05f);
                    Assert.AreEqual(2, p.Played);
                }
                else Assert.Greater(AudioMixLevels.DuckGain, before);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(bank);
                Object.DestroyImmediate(clip);
                AudioListener.pause = paused;
                AudioMixLevels.Set(master, AudioMixLevels.Engine, AudioMixLevels.Ambient, ui);
                AudioMixLevels.SetGpsVoice(gps);
                AudioMixLevels.SetVoiceDuck(duck);
            }
        }

        [Test]
        public void Duck_Rises_In_150ms_Falls_In_400ms_And_Is_Published_To_The_Mix()
        {
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            var a = AudioClip.Create("a", 4410, 1, 44100, false);
            bank.blocks = new byte[] { 4 }; bank.indices = new byte[] { 1 }; bank.clips = new[] { a };
            var go = new GameObject("navvoice-duck");
            try
            {
                var p = NavVoicePlayer.Install(go, new NavVoiceAnnouncer(), bank);
                Assert.AreEqual(1f, AudioMixLevels.DuckGain, 1e-5f, "silent GPS: no ducking");
                p.Enqueue(new[] { new VoiceClip(4, 1) }, 1);
                p.Step(NavVoicePlayer.DuckAttackS * 0.5f);
                Assert.AreEqual(0.5f, p.Duck01, 0.01f, "half-way after half of the attack");
                p.Step(NavVoicePlayer.DuckAttackS);
                Assert.AreEqual(1f, p.Duck01, 1e-4f);
                Assert.AreEqual(1f - AudioMixLevels.DuckDepth, AudioMixLevels.DuckGain, 1e-4f, "engine / ambient gain at full duck");
                p.Stop();
                p.Step(NavVoicePlayer.DuckReleaseS * 0.5f);
                Assert.AreEqual(0.5f, p.Duck01, 0.01f);
                p.Step(NavVoicePlayer.DuckReleaseS);
                Assert.AreEqual(0f, p.Duck01, 1e-4f);
                Assert.AreEqual(1f, AudioMixLevels.DuckGain, 1e-4f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(bank); Object.DestroyImmediate(a); AudioMixLevels.SetVoiceDuck(0f); }
        }

        [Test]
        public void Zero_Ui_Before_Announcement_Leaves_The_Mix_At_Full_Gain()
        {
            CheckSilentDuck("UI", silenceBeforeAnnouncement: true);
        }

        [TestCase("UI")]
        [TestCase("Volume")]
        [TestCase("Muted")]
        [TestCase("Master")]
        [TestCase("GPS off")]
        public void Silencing_An_Announcement_Releases_Duck_And_Restoring_Resumes_Normally(string control)
        {
            CheckSilentDuck(control, silenceBeforeAnnouncement: false);
        }

        static void CheckSilentDuck(string control, bool silenceBeforeAnnouncement)
        {
            float master = AudioMixLevels.Master, engine = AudioMixLevels.Engine;
            float ambient = AudioMixLevels.Ambient, ui = AudioMixLevels.Ui, originalDuck = AudioMixLevels.VoiceDuck01;
            bool gpsVoice = AudioMixLevels.GpsVoice;
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            var clip = AudioClip.Create("duck-test", 44100, 1, 44100, false);
            bank.blocks = new byte[] { 4 }; bank.indices = new byte[] { 1 }; bank.clips = new[] { clip };
            var go = new GameObject("navvoice-silent-duck");
            try
            {
                var p = NavVoicePlayer.Install(go, new NavVoiceAnnouncer(), bank);
                var key = new VoiceClip(4, 1);
                // Keep one multi-clip announcement active even when EditMode audio does not run in real time.
                var announcement = new[] { key, key, key, key, key };
                const float audibleUi = 0.5f;
                float volume = p.Volume;
                AudioMixLevels.Set(1f, engine, ambient, silenceBeforeAnnouncement ? 0f : audibleUi);
                AudioMixLevels.SetGpsVoice(true);
                p.Enqueue(announcement, announcement.Length);
                p.Step(NavVoicePlayer.DuckAttackS);
                Assert.AreEqual(1, p.Played);
                float started = AudioMixLevels.VoiceDuck01;

                switch (control)
                {
                    case "UI": AudioMixLevels.Set(1f, engine, ambient, 0f); break;
                    case "Volume": p.Volume = 0f; break;
                    case "Muted": p.Muted = true; break;
                    case "Master": AudioMixLevels.Set(0f, engine, ambient, audibleUi); break;
                    case "GPS off": AudioMixLevels.SetGpsVoice(false); break;
                }
                p.Step(NavVoicePlayer.DuckReleaseS * 0.5f);
                float halfRelease = AudioMixLevels.VoiceDuck01;
                p.Step(NavVoicePlayer.DuckReleaseS * 0.5f);
                float released = AudioMixLevels.VoiceDuck01;
                float silentGain = AudioMixLevels.DuckGain;
                float silentVolume = p.Source.volume;
                bool activeWhileSilent = p.Speaking || p.Pending != null || p.Queue.Count > 0;

                AudioMixLevels.Set(1f, engine, ambient, audibleUi);
                AudioMixLevels.SetGpsVoice(true);
                p.Volume = volume;
                p.Muted = false;
                if (control == "GPS off") p.Enqueue(announcement, announcement.Length);
                p.Step(NavVoicePlayer.DuckAttackS * 0.5f);
                float halfAttack = AudioMixLevels.VoiceDuck01;
                p.Step(NavVoicePlayer.DuckAttackS * 0.5f);
                float restored = AudioMixLevels.VoiceDuck01;
                float audibleGain = AudioMixLevels.DuckGain;

                TestContext.WriteLine(System.FormattableString.Invariant(
                    $"B-232 control={control} silentAtStart={silenceBeforeAnnouncement} duck=[{started:F4}, {halfRelease:F4}, {released:F4}, {halfAttack:F4}, {restored:F4}] gain=[{silentGain:F4}, {audibleGain:F4}]"));
                Assert.AreEqual(silenceBeforeAnnouncement ? 0f : 1f, started, "end of initial attack");
                Assert.AreEqual(silenceBeforeAnnouncement ? 0f : 0.5f, halfRelease, 1e-5f, "middle of release");
                Assert.AreEqual(0f, released, "end of release");
                Assert.AreEqual(1f, silentGain, "full engine / ambient gain at zero duck");
                Assert.AreEqual(control != "GPS off", activeWhileSilent, "only the GPS switch clears the announcement");
                if (control != "Master" && control != "GPS off")
                {
                    Assert.AreEqual(0f, silentVolume, "voice source is silent");
                }
                Assert.AreEqual(0.5f, halfAttack, 1e-5f, "middle of attack after restoration");
                Assert.AreEqual(1f, restored, "end of attack after restoration");
                Assert.AreEqual(1f - AudioMixLevels.DuckDepth, audibleGain);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(bank);
                Object.DestroyImmediate(clip);
                AudioMixLevels.Set(master, engine, ambient, ui);
                AudioMixLevels.SetGpsVoice(gpsVoice);
                AudioMixLevels.SetVoiceDuck(originalDuck);
            }
        }

        [Test]
        public void GpsVoice_Switch_Silences_Player_And_Is_Saved_With_The_Settings()
        {
            var bank = ScriptableObject.CreateInstance<NavVoiceBank>();
            var a = AudioClip.Create("a", 4410, 1, 44100, false);
            bank.blocks = new byte[] { 4 }; bank.indices = new byte[] { 1 }; bank.clips = new[] { a };
            var go = new GameObject("navvoice-switch");
            try
            {
                var p = NavVoicePlayer.Install(go, new NavVoiceAnnouncer(), bank);
                AudioMixLevels.SetGpsVoice(false);
                p.Enqueue(new[] { new VoiceClip(4, 1) }, 1);
                Assert.AreEqual(0, p.Queue.Count, "switched off: nothing is queued");
                AudioMixLevels.SetGpsVoice(true);
                p.Enqueue(new[] { new VoiceClip(4, 1) }, 1);
                Assert.AreEqual(1, p.Queue.Count);
                AudioMixLevels.SetGpsVoice(false);
                p.Step(0.02f);
                Assert.AreEqual(0, p.Queue.Count, "switched off while queued: queue cleared");
            }
            finally { AudioMixLevels.SetGpsVoice(true); Object.DestroyImmediate(go); Object.DestroyImmediate(bank); Object.DestroyImmediate(a); }
            // Settings: default on, round trip through JSON, older file without the field keeps on, SameAs sees the change.
            var d = Game.Core.Settings.PcSettingsData.Defaults();
            Assert.IsTrue(d.volumes.gpsVoice);
            var off = d.Clone(); off.volumes.gpsVoice = false;
            Assert.IsFalse(off.SameAs(d));
            var back = JsonUtility.FromJson<Game.Core.Settings.PcSettingsData>(JsonUtility.ToJson(off));
            Assert.IsFalse(back.volumes.gpsVoice);
            var old = JsonUtility.FromJson<Game.Core.Settings.PcSettingsData>("{\"volumes\":{\"master\":0.5}}");
            Assert.IsTrue(old.volumes.gpsVoice, "file from before the switch: voice stays on");
        }
    }
}
