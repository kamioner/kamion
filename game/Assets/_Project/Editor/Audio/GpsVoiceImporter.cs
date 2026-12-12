using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using Game.Core.Navigation;
using Game.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Builds the GPS voice bank (ADR 0328) from Assets/_Project/Audio/Voice/gps_manifest.json (tools/audio/gps/process_pack.py):
    /// one <see cref="NavVoiceBank"/> entry per manifest clip (key GPS_Bxx #i -> AudioClip under Audio/Voice/Gps, WAVs in git
    /// via LFS), written to Assets/_Project/Audio/Generated/Resources/GpsVoice/NavVoiceBank.asset (gitignored). Called by
    /// <see cref="VehicleAudioImporter.RequireLibraryForBuild"/> before every build. Batchmode:
    /// -executeMethod Game.Editor.Audio.GpsVoiceImporter.ImportBatch
    /// </summary>
    public static class GpsVoiceImporter
    {
        public const string VoiceDir = "Assets/_Project/Audio/Voice";
        public const string ClipsDir = VoiceDir + "/Gps";
        public const string BankPath = VehicleAudioImporter.GeneratedDir + "/Resources/GpsVoice/NavVoiceBank.asset";
        public static string ManifestPath => Path.Combine(EditorTools.ProjectRoot, VoiceDir, "gps_manifest.json");

        [Serializable] public class Manifest
        {
            public string generator, pack, processed;
            public Voice voice;
            public float target_lufs;
            public int clip_count;
            public Clip[] clips;
        }
        [Serializable] public class Voice { public string name, voice_id, tts_model, plan, date; }
        [Serializable] public class Clip { public string key, text, file, sha256; public int block, index; public float duration_s, lufs; }

        public static Manifest ReadManifest() =>
            File.Exists(ManifestPath) ? JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)) : null;

        public static void ImportBatch()
        {
            int exit = 0;
            try { Debug.Log("GPSVOICEIMPORT_RESULT: " + (Import() ? "OK" : "NO_MANIFEST")); }
            catch (Exception e) { Debug.LogException(e); Debug.Log("GPSVOICEIMPORT_RESULT: FAILED"); exit = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        static readonly string[] Streets =
        {
            "Generała Władysława Andersa", "Generała Stanisława Maczka", "Aleja Tysiąclecia Państwa Polskiego",
            "Bitwy Białostockiej", "Białostoczek", "Kombatantów", "Michała Motoszko", "Stefana Batorego",
            "Władysława Bełzy", "Wileńska", "Sokólska", "Grodzieńska", "Brzeska", "Buska", "Kowieńska",
            "Lidzka", "Olsztyńska", "Racławicka", "Sitarska", "Skidelska", "Wołkowyska", "Łańcucka", "Świsłocka",
        };
        static readonly string[] Rings =
        {
            "Rondo Krzysztofa Jakuba Putry", "Rondo Pamięci Bieżeństwa",
            "Rondo Jana Nowaka-Jeziorańskiego", "Rondo Pamięci Męczeństwa Kresowian",
        };

        // Use the planner itself for distance fallbacks, arrival rules and roundabout grammar.
        public static HashSet<VoiceClip> RequiredKeys()
        {
            var required = new HashSet<VoiceClip>();
            var maneuvers = (Maneuver[])Enum.GetValues(typeof(Maneuver));
            foreach (var maneuver in maneuvers)
                for (int band = 0; band <= NavVoice.NowBand; band++)
                    Add(maneuver, band);
            foreach (float angle in new[] { -151f, -150f, 150f, 151f })
                for (byte exit = 0; exit <= 6; exit++)
                    Add(Maneuver.Roundabout, NavVoice.NowBand, angle, exit);
            foreach (string ring in Rings)
                Add(Maneuver.Roundabout, NavVoice.NowBand, exit: 2, ring: ring);
            foreach (string street in Streets)
                Add(Maneuver.Right, NavVoice.NowBand, street: street);
            foreach (var then in maneuvers)
                Add(Maneuver.Right, NavVoice.NowBand, then: then);
            foreach (uint mask in new uint[] { 0, 4, 1, 2, 6, 3 })
                Add(Maneuver.Right, NavVoice.NowBand, lanes: mask);
            return required;

            void Add(Maneuver maneuver, int band, float angle = 0, byte exit = 0, string ring = "",
                string street = "", Maneuver? then = null, uint lanes = 0)
            {
                var graph = new RouteGraph { Names = new[] { "", ring, street } };
                var path = new RoutePath(1, 0) { Count = 1 };
                path.Name[0] = 1;
                path.AddManeuver(0, maneuver, angle, exit, 2);
                if (then.HasValue) path.AddManeuver(0, then.Value, 0, 0, 0);
                var guidance = new NavGuidance
                {
                    Next = 0,
                    NextExit = exit,
                    Then = then.HasValue ? 1 : -1,
                    NextLaneCount = 3,
                    NextLanesRec = lanes,
                };
                var buffer = new VoiceClip[6];
                int count = NavVoice.PlanBand(graph, path, ref guidance, band, buffer);
                for (int i = 0; i < count; i++) required.Add(buffer[i]);
            }
        }

        static string Key(int block, int index) => FormattableString.Invariant($"GPS_B{block:00}_{index:00}");

        static void Validate(Manifest man)
        {
            if (man?.clips == null) throw new InvalidDataException("gps_manifest.json has no clips");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in man.clips)
            {
                if (c == null) throw new InvalidDataException("Null GPS manifest entry");
                string key = Key(c.block, c.index);
                if (c.block <= 0 || c.block > NavVoiceBank.MaxBlock || c.index <= 0 || c.index > NavVoiceBank.MaxIndex ||
                    c.key != key || c.file != "Gps/" + key + ".wav")
                    throw new InvalidDataException($"Invalid GPS entry {c.key}: expected {key}, got {c.file}");
                if (!seen.Add(key)) throw new InvalidDataException("Duplicate GPS key " + key);
            }
            foreach (var k in RequiredKeys())
                if (!seen.Contains(Key(k.Block, k.Index)))
                    throw new InvalidDataException("Missing GPS key " + Key(k.Block, k.Index));
            if (man.clip_count != man.clips.Length) throw new InvalidDataException("GPS clip_count mismatch");

            using var sha = SHA256.Create();
            foreach (var c in man.clips)
            {
                string path = Path.Combine(EditorTools.ProjectRoot, VoiceDir, c.file);
                if (!File.Exists(path)) throw new InvalidDataException("Missing WAV " + c.key);
                using var stream = File.OpenRead(path);
                using var reader = new BinaryReader(stream);
                if (stream.Length < 12 || reader.ReadUInt32() != 0x46464952 || reader.ReadUInt32() != stream.Length - 8 ||
                    reader.ReadUInt32() != 0x45564157)
                    throw new InvalidDataException("Invalid RIFF/WAVE " + c.key);
                stream.Position = 0;
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                if (!string.Equals(hash, c.sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 mismatch " + c.key);
            }
        }

        // A bank timestamp alone cannot detect missing or modified WAVs.
        public static bool ImportIfNeeded()
        {
            string bank = Path.Combine(EditorTools.ProjectRoot, BankPath);
            if (!File.Exists(ManifestPath)) return File.Exists(bank);
            return ImportManifest(ReadManifest(), reuse: true);
        }

        [MenuItem("Kamion/Audio/Import GPS voice (Audio/Voice/gps_manifest.json)")]
        public static bool Import()
        {
            var man = ReadManifest();
            if (man == null) { Debug.LogWarning("[AUDIO] " + ManifestPath + " not found (tools/audio/gps/process_pack.py)"); return false; }
            return ImportManifest(man);
        }

        public static bool ImportManifest(Manifest man, bool reuse = false)
        {
            Validate(man);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            int n = man.clips.Length;
            var blocks = new byte[n];
            var indices = new byte[n];
            var clips = new AudioClip[n];
            for (int i = 0; i < n; i++)
            {
                var c = man.clips[i];
                string path = VoiceDir + "/" + c.file;
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clips[i] == null) throw new InvalidDataException("GPS clip not imported as AudioClip: " + path);
                blocks[i] = (byte)c.block;
                indices[i] = (byte)c.index;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(EditorTools.ProjectRoot, BankPath)));
            var bank = AssetDatabase.LoadAssetAtPath<NavVoiceBank>(BankPath);
            if (reuse && bank != null && bank.Count == n &&
                File.GetLastWriteTimeUtc(Path.Combine(EditorTools.ProjectRoot, BankPath)) >= File.GetLastWriteTimeUtc(ManifestPath))
            {
                bank.Build();
                int j = 0;
                while (j < n && bank.Get(blocks[j], indices[j]) == clips[j]) j++;
                if (j == n) return true;
            }
            if (bank == null) { bank = ScriptableObject.CreateInstance<NavVoiceBank>(); AssetDatabase.CreateAsset(bank, BankPath); }
            bank.blocks = blocks;
            bank.indices = indices;
            bank.clips = clips;
            bank.sourceInfo = $"{n} clips, voice '{man.voice?.name}' ({man.voice?.tts_model}), {man.generator}";
            bank.Build();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AUDIO] GPS voice imported: {n} clips -> {BankPath}");
            return true;
        }
    }

    /// <summary>
    /// Import settings of the GPS voice clips (Audio/Voice/Gps, ADR 0328): mono, Decompress On Load (short, decoded once,
    /// ~13 MB PCM for the 100 clips on PC), preload. Default (Android): Vorbis q 0.6; Standalone: PCM (ADR 0286).
    /// </summary>
    public sealed class GpsVoicePostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        public static bool Owns(string assetPath) => assetPath.StartsWith(GpsVoiceImporter.ClipsDir + "/", StringComparison.Ordinal);

        void OnPreprocessAudio()
        {
            if (!Owns(assetPath)) return;
            var imp = (AudioImporter)assetImporter;
            imp.forceToMono = true;
            imp.loadInBackground = false;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            imp.defaultSampleSettings = s;
            imp.SetOverrideSampleSettings(VehicleAudioPostprocessor.PcGroup, VehicleAudioPostprocessor.PcSettings(s));
        }
    }
}
