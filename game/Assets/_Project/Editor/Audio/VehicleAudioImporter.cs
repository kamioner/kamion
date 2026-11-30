using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Game.Editor.Build;
using TruckSim.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Builds the vehicle audio assets from tools/audio's output (docs/AUDIO_DESIGN.md §5 "Import do Unity"):
    /// reads art-source/audio/generated/manifest.json, copies the WAVs into Assets/_Project/Audio/Generated/Clips
    /// (tracked; Library caches the compressed imports), and writes four <see cref="EngineSoundBank"/>s plus a
    /// <see cref="VehicleAudioLibrary"/> into Assets/_Project/Audio/Generated/Resources/VehicleAudio.
    /// Import settings (<see cref="VehicleAudioPostprocessor"/>): ADPCM, Compressed In Memory for the engine loops
    /// (≈ 13 MB RAM), Decompress On Load for short one-shots, preload on, mono, original 48 kHz.
    /// Regenerate the WAVs with: cd tools/audio; uv run python render_all.py
    /// Batchmode: -executeMethod Game.Editor.Audio.VehicleAudioImporter.ImportBatch
    /// </summary>
    public static class VehicleAudioImporter
    {
        public const string GeneratedDir = "Assets/_Project/Audio/Generated";
        public const string ClipsDir = GeneratedDir + "/Clips";
        public const string ResourcesDir = GeneratedDir + "/Resources/VehicleAudio";
        public static string ManifestPath => Path.Combine(EditorTools.RepoRoot, "art-source", "audio", "generated", "manifest.json");
        /// <summary>ElevenLabs layers (ADR 0137): WAVs tracked in git under this folder, manifest from tools/audio/el_prepare.py.</summary>
        public const string ElevenLabsDir = "Assets/_Project/Audio/ElevenLabs";
        public static string ElevenLabsManifestPath => Path.Combine(EditorTools.ProjectRoot, ElevenLabsDir, "el_manifest.json");

        [Serializable] class Manifest
        {
            public string generator;
            public int sample_rate;
            public int[] rpm_grid, ebrake_rpm_grid;
            public Clip[] clips;
            public Sfx[] sfx;
        }
        [Serializable] class Clip { public string name, file, kind, perspective, layer; public int rpm, cycles, samples; public float load, rpm_exact; }
        [Serializable] class Sfx { public string name, file; public bool loop; public int samples; }

        static bool SameContent(string source, string destination)
        {
            using var hash = SHA256.Create();
            using var src = File.OpenRead(source);
            using var dst = File.OpenRead(destination);
            return hash.ComputeHash(src).SequenceEqual(hash.ComputeHash(dst));
        }

        public static void ImportBatch()
        {
            int exit = 0;
            try { Import(); Debug.Log("AUDIOIMPORT_RESULT: OK"); }
            catch (Exception e) { Debug.LogException(e); Debug.Log("AUDIOIMPORT_RESULT: FAILED"); exit = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        /// <summary>Player builds consume the committed, mastered vehicle bank. ImportBatch is the authoring entry point.</summary>
        public static void RequireLibraryForBuild()
        {
            GpsVoiceImporter.ImportIfNeeded();
            string path = ResourcesDir + "/VehicleAudioLibrary.asset";
            if (AssetDatabase.LoadAssetAtPath<VehicleAudioLibrary>(path) == null)
                throw new FileNotFoundException("Missing vehicle audio library. Restore the committed audio assets.", path);
        }

        [MenuItem("Kamion/Audio/Import vehicle audio (tools/audio manifest)")]
        public static bool Import()
        {
            if (!File.Exists(ManifestPath))
            {
                throw new FileNotFoundException("Run tools/audio/render_all.py before importing vehicle audio.", ManifestPath);
            }
            var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (man?.clips == null || man.clips.Length == 0) throw new InvalidDataException("manifest.json has no clips");

            // 1) copy WAVs (only when changed) -------------------------------------------------------------
            int copied = 0;
            var assetPathOf = new Dictionary<string, string>();
            void Copy(string name, string repoRelative, string sub)
            {
                string src = Path.Combine(EditorTools.RepoRoot, repoRelative.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(src)) throw new FileNotFoundException("manifest lists a missing WAV", src);
                string assetPath = $"{ClipsDir}/{sub}/{name}.wav";
                string dst = Path.Combine(EditorTools.ProjectRoot, assetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                if (!File.Exists(dst) || !SameContent(src, dst))
                {
                    File.Copy(src, dst, true);
                    copied++;
                }
                assetPathOf[name] = assetPath;
            }
            foreach (var c in man.clips) Copy(c.name, c.file, (c.kind == "ebrake" ? "ebrake/" : "engine/") + c.perspective);
            foreach (var s in man.sfx) Copy(s.name, s.file, "sfx");
            Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, ResourcesDir));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2) banks ------------------------------------------------------------------------------------
            AudioClip Load(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPathOf[name]);
                if (clip == null) throw new InvalidDataException("not imported as AudioClip: " + assetPathOf[name]);
                return clip;
            }
            EngineSoundBank Bank(string file, string kind, string persp, float spatial)
            {
                var sel = new List<Clip>();
                foreach (var c in man.clips) if (c.kind == kind && c.perspective == persp) sel.Add(c);
                var rpms = new SortedSet<int>(); var loads = new SortedSet<float>();
                foreach (var c in sel) { rpms.Add(c.rpm); loads.Add(kind == "ebrake" ? 0f : c.load); }
                var rp = new List<int>(rpms); var lp = new List<float>(loads);
                int n = rp.Count * lp.Count;
                var bank = LoadOrCreate<EngineSoundBank>($"{ResourcesDir}/{file}.asset");
                bank.rpmPoints = rp.ConvertAll(r => (float)r).ToArray();
                bank.loadPoints = lp.ToArray();
                bank.clips = new AudioClip[n];
                bank.clipRpmExact = new float[n];
                bank.clipCycles = new int[n];
                bank.spatialBlend = spatial;
                foreach (var c in sel)
                {
                    int i = lp.IndexOf(kind == "ebrake" ? 0f : c.load) * rp.Count + rp.IndexOf(c.rpm);
                    bank.clips[i] = Load(c.name);
                    bank.clipRpmExact[i] = c.rpm_exact;
                    bank.clipCycles[i] = c.cycles;
                }
                if (!bank.Validate(out string err)) throw new InvalidDataException(err);
                EditorUtility.SetDirty(bank);
                return bank;
            }
            var lib = LoadOrCreate<VehicleAudioLibrary>($"{ResourcesDir}/VehicleAudioLibrary.asset");
            lib.exteriorEngine = Bank("EngineBank_ext", "engine", "ext", 1f);
            lib.cabEngine = Bank("EngineBank_cab", "engine", "cab", 0f);
            lib.exteriorEngineBrake = Bank("EngineBrakeBank_ext", "ebrake", "ext", 1f);
            lib.cabEngineBrake = Bank("EngineBrakeBank_cab", "ebrake", "cab", 0f);
            AudioClip Sfx(string name) => assetPathOf.ContainsKey(name) ? Load(name) : null;
            lib.turboWhistleLoop = Sfx("turbo_whistle_loop");
            lib.turboLiftoff = Sfx("turbo_liftoff");
            lib.airBrakeRelease = Sfx("air_brake_release");
            lib.parkingBrakeSet = Sfx("parking_brake_set");
            lib.airDryerPurge = Sfx("air_dryer_purge");
            lib.gearshiftAir = Sfx("gearshift_air");
            lib.roadRollLoop = Sfx("road_roll_loop");
            lib.windLoop = Sfx("wind_loop");
            lib.gearWhineLoop = Sfx("gear_whine_loop");
            // cabin perspectives + the audio-layers pass (all optional: an older manifest just leaves them null)
            lib.airBrakeReleaseCab = Sfx("air_brake_release_cab");
            lib.parkingBrakeSetCab = Sfx("parking_brake_set_cab");
            lib.airDryerPurgeCab = Sfx("air_dryer_purge_cab");
            lib.gearshiftAirCab = Sfx("gearshift_air_cab");
            lib.roadRollLoopCab = Sfx("road_roll_cab_loop");
            lib.windLoopCab = Sfx("wind_cab_loop");
            lib.parkingBrakeRelease = Sfx("parking_brake_release");
            lib.parkingBrakeReleaseCab = Sfx("parking_brake_release_cab");
            lib.airDryerPurgeB = Sfx("air_dryer_purge_b");
            lib.airDryerPurgeBCab = Sfx("air_dryer_purge_b_cab");
            VehicleAudioLibrary.PerspectivePair Pair(string ext, string cab) =>
                new VehicleAudioLibrary.PerspectivePair { ext = Sfx(ext), cab = Sfx(cab) };
            lib.tyreSurface = new[]
            {
                Pair("road_roll_loop", "road_roll_cab_loop"), Pair("tyre_wet_loop", "tyre_wet_cab_loop"),
                Pair("tyre_concrete_loop", "tyre_concrete_cab_loop"), Pair("tyre_cobbles_loop", "tyre_cobbles_cab_loop"),
                Pair("tyre_gravel_loop", "tyre_gravel_cab_loop"), Pair("tyre_grass_loop", "tyre_grass_cab_loop"),
            };
            lib.tyreSqueal = Pair("tyre_squeal_loop", "tyre_squeal_cab_loop");
            lib.tyreScrub = Pair("tyre_scrub_loop", "tyre_scrub_cab_loop");
            lib.retarder = Pair("retarder_loop", "retarder_cab_loop");
            lib.compressor = Pair("compressor_loop", "compressor_cab_loop");
            lib.ambientBed = Pair("ambient_bed_loop", "ambient_bed_cab_loop");
            lib.forklift = Pair("forklift_loop", "forklift_cab_loop");
            lib.crowCaw = Pair("bird_crow_caw", "bird_crow_caw_cab");
            lib.indicatorTick = Pair("indicator_tick", "indicator_tick_cab");
            lib.indicatorTock = Pair("indicator_tock", "indicator_tock_cab");
            WireCabMechanisms(lib);
            WireHornRattle(lib);
            lib.birdSparrow = Sfx("bird_sparrow");
            lib.birdTit = Sfx("bird_tit");
            // ADR 0176 (tools/audio/synth0176.py)
            lib.retarderTone = Pair("retarder_tone_loop", "retarder_tone_cab_loop");
            lib.retarderFlow = Pair("retarder_flow_loop", "retarder_flow_cab_loop");
            lib.ebrakeEngage = Pair("ebrake_engage", "ebrake_engage_cab");
            lib.ebrakeRelease = Pair("ebrake_release", "ebrake_release_cab");
            lib.amtDisengage = Pair("amt_disengage", "amt_disengage_cab");
            lib.amtEngage = Pair("amt_engage", "amt_engage_cab");
            lib.amtEngageB = Pair("amt_engage_b", "amt_engage_b_cab");
            lib.amtClutchChuff = Pair("amt_clutch_chuff", "amt_clutch_chuff_cab");
            lib.airDryerPurgeV2 = Pair("air_dryer_purge_v2", "air_dryer_purge_v2_cab");
            lib.airDryerPurgeV2B = Pair("air_dryer_purge_v2b", "air_dryer_purge_v2b_cab");
            int el =ImportElevenLabs(lib);
            lib.sourceInfo = $"{man.clips.Length} engine loops + {man.sfx.Length} sfx, {man.generator}; ElevenLabs {el} clips";
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AUDIO] vehicle audio imported: {man.clips.Length} loops, {man.sfx.Length} sfx, {copied} WAVs copied → {ResourcesDir}");
            return true;
        }

        /// <summary>
        /// Adds the ElevenLabs set (ADR 0137) to the library: engine and exhaust-brake banks (incoherent crossfade) and
        /// the event clips. Returns the number of clips, 0 when el_manifest.json is absent (fields stay null, the game
        /// falls back to the procedural engine).
        /// </summary>
        static int ImportElevenLabs(VehicleAudioLibrary lib)
        {
            lib.elExteriorEngine = lib.elCabEngine = lib.elExteriorEngineBrake = lib.elCabEngineBrake = null;
            lib.elEngineStart = lib.elEngineStop = lib.elIdleClatter = lib.elRetarder = lib.elTurboWastegate = default;
            lib.elAirBrakeRelease = lib.elParkingBrakeSet = lib.elParkingBrakeRelease = lib.elAirDryerPurge = lib.elAirDryerPurgeB = default;
            lib.elGearshiftUp = lib.elGearshiftDown = lib.elTrailerCouple = lib.elSuspBump = lib.elIndicatorTick = lib.elIndicatorTock = default;
            lib.elCabSwitch = lib.elDoorOpen = lib.elDoorClose = lib.elCompressor = lib.elHorn = lib.elReverseBeeper = default;
            lib.elAmbientBed = lib.elTurboWhine = lib.elTurboRush = default;
            lib.elTyreDryCab = lib.elWindCab = lib.elGearWhineCab = null;
            lib.elTyreSurface = new VehicleAudioLibrary.PerspectivePair[6];
            lib.elTyreScrub = lib.elTyreSqueal = default;
            if (!File.Exists(ElevenLabsManifestPath)) return 0;
            var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(ElevenLabsManifestPath));
            string AssetPath(string repoRelative) => repoRelative.StartsWith("game/", StringComparison.Ordinal) ? repoRelative.Substring(5) : repoRelative;
            AudioClip Load(string repoRelative)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetPath(repoRelative));
                if (clip == null) throw new InvalidDataException("ElevenLabs clip not imported: " + repoRelative);
                return clip;
            }
            EngineSoundBank Bank(string file, string kind, string persp, float spatial)
            {
                var sel = new List<Clip>();
                foreach (var c in man.clips) if (c.kind == kind && c.perspective == persp) sel.Add(c);
                var rpms = new SortedSet<int>(); var loads = new SortedSet<float>();
                foreach (var c in sel) { rpms.Add(c.rpm); loads.Add(kind == "ebrake" ? 0f : c.load); }
                var rp = new List<int>(rpms); var lp = new List<float>(loads);
                int n = rp.Count * lp.Count;
                var bank = LoadOrCreate<EngineSoundBank>($"{ResourcesDir}/{file}.asset");
                bank.rpmPoints = rp.ConvertAll(r => (float)r).ToArray();
                bank.loadPoints = lp.ToArray();
                bank.clips = new AudioClip[n];
                bank.clipRpmExact = new float[n];
                bank.clipCycles = new int[n];
                bank.spatialBlend = spatial;
                bank.incoherent = true;
                foreach (var c in sel)
                {
                    int i = lp.IndexOf(kind == "ebrake" ? 0f : c.load) * rp.Count + rp.IndexOf(c.rpm);
                    bank.clips[i] = Load(c.file);
                    bank.clipRpmExact[i] = c.rpm_exact;
                    bank.clipCycles[i] = c.cycles;
                }
                if (!bank.Validate(out string err)) throw new InvalidDataException(err);
                EditorUtility.SetDirty(bank);
                return bank;
            }
            lib.elExteriorEngine = Bank("EngineBank_el_ext", "engine", "ext", 1f);
            lib.elCabEngine = Bank("EngineBank_el_cab", "engine", "cab", 0f);
            lib.elExteriorEngineBrake = Bank("EngineBrakeBank_el_ext", "ebrake", "ext", 1f);
            lib.elCabEngineBrake = Bank("EngineBrakeBank_el_cab", "ebrake", "cab", 0f);
            var sfx = new Dictionary<string, string>();
            foreach (var s in man.sfx) sfx[s.name] = s.file;
            AudioClip Sfx(string name) => sfx.TryGetValue(name, out var f) ? Load(f) : null;
            VehicleAudioLibrary.PerspectivePair Pair(string ext, string cab) =>
                new VehicleAudioLibrary.PerspectivePair { ext = Sfx(ext), cab = Sfx(cab) };
            lib.elEngineStart = Pair("el_engine_start_ext", "el_engine_start_cab");
            lib.elEngineStop = Pair("el_engine_stop_ext", "el_engine_stop_cab");
            lib.elIdleClatter = Pair("el_idle_clatter_loop", "el_idle_clatter_cab_loop");
            lib.elRetarder = Pair("el_retarder_loop", "el_retarder_cab_loop");
            lib.elTurboWastegate = Pair("el_turbo_wastegate", "el_turbo_wastegate_cab");
            // ADR 0142 effects (tools/audio/el_fx.py). "Both" sounds: one clip for both perspectives.
            VehicleAudioLibrary.PerspectivePair Both(string name) { var c = Sfx(name); return new VehicleAudioLibrary.PerspectivePair { ext = c, cab = c }; }
            lib.elAirBrakeRelease = Pair("el_air_brake_release", "el_air_brake_release_cab");
            lib.elParkingBrakeSet = Pair("el_parking_brake_set", "el_parking_brake_set_cab");
            lib.elParkingBrakeRelease = Pair("el_parking_brake_release", "el_parking_brake_release_cab");
            lib.elAirDryerPurge = Pair("el_air_dryer_purge", "el_air_dryer_purge_cab");
            lib.elAirDryerPurgeB = Pair("el_air_dryer_purge_b", "el_air_dryer_purge_b_cab");
            lib.elGearshiftUp = Both("el_gearshift_up");
            lib.elGearshiftDown = Both("el_gearshift_down");
            lib.elTrailerCouple = Pair("el_trailer_couple", "el_trailer_couple_cab");
            lib.elSuspBump = Pair("el_susp_bump", "el_susp_bump_cab");
            lib.elIndicatorTick = Both("el_indicator_tick");
            lib.elIndicatorTock = Both("el_indicator_tock");
            lib.elCabSwitch = Both("el_cab_switch");
            lib.elDoorOpen = Both("el_door_open");
            lib.elDoorClose = Both("el_door_close");
            lib.elCompressor = Pair("el_compressor_loop", "el_compressor_cab_loop");
            lib.elHorn = Pair("el_horn_loop", "el_horn_cab_loop");
            lib.elReverseBeeper = Pair("el_reverse_beeper_loop", "el_reverse_beeper_cab_loop");
            lib.elAmbientBed = Pair("el_ambient_bed_loop", "el_ambient_bed_cab_loop");
            lib.elTurboWhine = Pair("el_turbo_whine_loop", "el_turbo_whine_cab_loop");
            lib.elTurboRush = Pair("el_turbo_rush_loop", "el_turbo_rush_cab_loop");
            lib.elTyreDryCab = Sfx("el_tyre_dry_cab_loop");
            lib.elWindCab = Sfx("el_wind_cab_loop");
            lib.elGearWhineCab = Sfx("el_gear_whine_cab_loop");
            lib.elTyreSurface = new[]
            {
                default, Pair("el_tyre_wet_loop", "el_tyre_wet_cab_loop"), Pair("el_tyre_concrete_loop", "el_tyre_concrete_cab_loop"),
                default, Pair("el_tyre_gravel_loop", "el_tyre_gravel_cab_loop"), default,
            };
            // ADR 0145 REGEN-03: absent until el_fx.py found passing takes (fields stay invalid -> procedural loops)
            lib.elTyreScrub = Pair("el_tyre_scrub_loop", "el_tyre_scrub_cab_loop");
            lib.elTyreSqueal = Pair("el_tyre_squeal_loop", "el_tyre_squeal_cab_loop");
            Debug.Log($"[AUDIO] ElevenLabs set imported: {man.clips.Length} loops, {man.sfx.Length} sfx ({man.generator})");
            return man.clips.Length + man.sfx.Length;
        }

        /// <summary>Refresh the four procedural pairs without regenerating the rest of the bank.</summary>
        public static void ImportCabMechanismsBatch()
        {
            var lib = AssetDatabase.LoadAssetAtPath<VehicleAudioLibrary>(ResourcesDir + "/VehicleAudioLibrary.asset");
            if (lib == null) throw new InvalidOperationException("VehicleAudioLibrary missing; run ImportBatch first");
            WireCabMechanisms(lib);
            WireHornRattle(lib);
            if (!lib.wiperDry.IsValid || !lib.wiperWet.IsValid || !lib.wiperPark.IsValid || !lib.brakeServiceSqueal.IsValid ||
                lib.wiperDry.cab == null || lib.wiperWet.cab == null || lib.wiperPark.cab == null || lib.brakeServiceSqueal.cab == null)
                throw new InvalidDataException("Missing procedural WAVs in " + ClipsDir + "/sfx");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
        }

        static void WireCabMechanisms(VehicleAudioLibrary lib)
        {
            AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipsDir}/sfx/{name}.wav");
            VehicleAudioLibrary.PerspectivePair Pair(string name) =>
                new VehicleAudioLibrary.PerspectivePair { ext = LoadClip(name), cab = LoadClip(name + "_cab") };
            lib.wiperDry = Pair("wiper_dry");
            lib.wiperWet = Pair("wiper_wet");
            lib.wiperPark = Pair("wiper_park");
            lib.brakeServiceSqueal = Pair("brake_service_squeal");
        }

        /// <summary>Refresh the procedural horn and trailer-rattle clips without regenerating the rest of the bank.</summary>
        public static void ImportHornRattleBatch()
        {
            var lib = AssetDatabase.LoadAssetAtPath<VehicleAudioLibrary>(ResourcesDir + "/VehicleAudioLibrary.asset");
            if (lib == null) throw new InvalidOperationException("VehicleAudioLibrary missing; run ImportBatch first");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            WireHornRattle(lib);
            if (!lib.hornAir.IsValid || lib.hornAir.cab == null ||
                !lib.trailerRattleChainA.IsValid || lib.trailerRattleChainA.cab == null ||
                !lib.trailerRattleChainB.IsValid || lib.trailerRattleChainB.cab == null ||
                !lib.trailerRattleTarpA.IsValid || lib.trailerRattleTarpA.cab == null ||
                !lib.trailerRattleKingpin.IsValid || lib.trailerRattleKingpin.cab == null)
                throw new InvalidDataException("Missing procedural horn/rattle WAVs in " + ClipsDir + "/sfx");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log("[AUDIO] horn & trailer-rattle clips imported -> " + ResourcesDir);
        }

        static void WireHornRattle(VehicleAudioLibrary lib)
        {
            AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipsDir}/sfx/{name}.wav");
            VehicleAudioLibrary.PerspectivePair Pair(string name) =>
                new VehicleAudioLibrary.PerspectivePair { ext = LoadClip(name), cab = LoadClip(name + "_cab") };
            lib.hornAir = new VehicleAudioLibrary.PerspectivePair { ext = LoadClip("horn_air_loop"), cab = LoadClip("horn_air_cab_loop") };
            lib.trailerRattleChainA = Pair("trailer_rattle_chain_a");
            lib.trailerRattleChainB = Pair("trailer_rattle_chain_b");
            lib.trailerRattleTarpA = Pair("trailer_rattle_tarp_a");
            lib.trailerRattleKingpin = Pair("trailer_rattle_kingpin");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }
    }

    /// <summary>
    /// Import settings for the vehicle audio (applies only under Audio/Generated/Clips and Audio/ElevenLabs/Clips).
    /// Loops: ADPCM, Compressed In Memory (cheap decode for ~12 engine voices on the Helio G99, ADR 0007).
    /// One-shots: ADPCM Decompress On Load (procedural), Vorbis q 0.7 Decompress On Load (ElevenLabs events: longer,
    /// broadband, decoded once at load so no runtime Vorbis cost; ADR 0137).
    /// Standalone (Windows, the main platform since D73; ADR 0286): every clip PCM Decompress On Load - no ADPCM
    /// quantisation noise on the engine grid, no Vorbis seam/decode cost on short phase-aligned loops; ≈ 105 MB RAM for
    /// both sound sets (well inside the PC memory budget). The default (Android) settings stay as they were.
    /// </summary>
    public sealed class VehicleAudioPostprocessor : AssetPostprocessor
    {
        /// <summary>Platform name of the PC override (BuildTargetGroup.Standalone).</summary>
        public const BuildTargetGroup PcGroup = BuildTargetGroup.Standalone;

        // 2: Standalone PCM override (ADR 0286) - bumping the version reimports the clips in an existing Library.
        public override uint GetVersion() => 2;

        /// <summary>True for assets under the two vehicle clip roots this postprocessor owns.</summary>
        public static bool Owns(string assetPath) =>
            assetPath.StartsWith(VehicleAudioImporter.ElevenLabsDir + "/Clips/", StringComparison.Ordinal)
            || assetPath.StartsWith(VehicleAudioImporter.ClipsDir + "/", StringComparison.Ordinal);

        /// <summary>One-shot (event) clip: under sfx/ and not a *_loop.wav.</summary>
        public static bool IsOneShot(string assetPath) =>
            assetPath.Contains("/sfx/") && !assetPath.EndsWith("_loop.wav", StringComparison.Ordinal);

        void OnPreprocessAudio()
        {
            if (!Owns(assetPath)) return;
            bool el = assetPath.StartsWith(VehicleAudioImporter.ElevenLabsDir + "/Clips/", StringComparison.Ordinal);
            var imp = (AudioImporter)assetImporter;
            bool oneShot = IsOneShot(assetPath);
            imp.forceToMono = true;
            imp.loadInBackground = false;
            var s = imp.defaultSampleSettings;
            s.loadType = oneShot ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = el && oneShot ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            if (el && oneShot) s.quality = 0.7f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            imp.defaultSampleSettings = s;
            imp.SetOverrideSampleSettings(PcGroup, PcSettings(s));
        }

        /// <summary>Standalone override: PCM, Decompress On Load, original sample rate, preloaded (ADR 0286).</summary>
        public static AudioImporterSampleSettings PcSettings(AudioImporterSampleSettings d)
        {
            d.loadType = AudioClipLoadType.DecompressOnLoad;
            d.compressionFormat = AudioCompressionFormat.PCM;
            d.quality = 1f;
            d.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            d.preloadAudioData = true;
            return d;
        }
    }
}
