using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Editor.Build;
using Game.Editor.Setup;
using Game.Gameplay;
using Game.Platform;
using Game.Rendering;
using Game.UI;
using Game.UI.Driving;
using Game.Vehicle.Physics;
using UnityEditor;
using UnityEditor.SceneManagement;
using Game.Vehicle.Runtime;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.VisualQA
{
    /// <summary>
    /// Renders every <see cref="ControlCamera"/> of a scene to PNG. Batchmode (needs a GPU, so
    /// do NOT pass -nographics — the null device renders nothing):
    ///   Unity.exe -batchmode -quit -projectPath game
    ///     -executeMethod Game.Editor.VisualQA.VisualQaRunner.RenderControlCameras
    ///     -qaScene Boot [-qaWidth 2340 -qaHeight 1080] [-qaOutput dir] [-qaTier Medium]
    /// Output default: artifacts/visual-qa/&lt;scene&gt;/&lt;id&gt;.png. Prints "VISUALQA_RESULT: ...".
    /// </summary>
    public static class VisualQaRunner
    {
        static void PrepareDrivingLabPreview()
        {
            var lab = UnityEngine.Object.FindAnyObjectByType<DrivingLabBootstrap>();
            if (lab == null) throw new InvalidOperationException("DrivingLab has no bootstrap.");
            bool hadVehicleRef = lab.vehicle != null, hadTrailerRef = lab.trailer != null;
            lab.ResolveSceneVehicles();
            if (lab.vehicle == null || lab.trailer == null)
                throw new InvalidOperationException("DrivingLab requires both vehicle instances. Generate the tractor and trailer prefabs before rendering.");

            var truck = lab.vehicle.transform;
            var trailer = lab.trailer.transform;
            Vector3 previousTruck = truck.position, previousTrailer = trailer.position;
            DrivingLabSceneBuilder.PlaceVehiclesForPreview(lab.vehicle.Data, truck, trailer);
            if (EditorTools.Arg("-qaParkedTrailer", "") == "1")
                PrepareParkedTrailerPreview(lab, truck, trailer);
            if (!lab.AttachLabVehicleCameras() &&
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(truck.gameObject) == TruckAssetBuilder.PrefabPath)
                TruckAssetBuilder.AddControlCameras(truck);

            Debug.Log($"[VISUALQA] DrivingLab serialized refs tractor={hadVehicleRef} trailer={hadTrailerRef}; " +
                $"tractor {previousTruck:F3} -> {truck.position:F3}, trailer {previousTrailer:F3} -> {trailer.position:F3}");
        }

        static void PrepareParkedTrailerPreview(DrivingLabBootstrap lab, Transform truck, Transform trailer)
        {
            var model = lab.vehicle.Data.CreateTrailer();
            _ = new CombinationModel(lab.vehicle.Data.CreateModel(), model, false);
            CombinationPlacement.Parked(model, DrivingLabLayout.Spawn, Quaternion.identity, out var position, out var rotation);
            trailer.SetPositionAndRotation(position, rotation);
            truck.position += Vector3.forward * 14f;
            var visuals = trailer.GetComponent<TrailerVisuals>();
            for (int i = 0; i < visuals.wheelPivots.Length; i++)
                visuals.wheelPivots[i].localPosition = model.Wheels[i].HardpointLocal.ToUnity() - Vector3.up * (float)model.Wheels[i].S;
            foreach (var leg in visuals.legs)
            {
                var p = leg.localPosition;
                p.y = (float)model.Def.landingGear.loweredFootY;
                leg.localPosition = p;
            }
            Vector3 feet = (visuals.legs[0].position + visuals.legs[1].position) * 0.5f;
            var view = new GameObject("Parked trailer side").AddComponent<ControlCamera>();
            view.id = "lab-parked-supports";
            view.transform.SetPositionAndRotation(feet + new Vector3(4.8f, 0.75f, -1.8f),
                Quaternion.LookRotation(new Vector3(-4.8f, -0.55f, 1.8f)));
            var camera = view.GetComponent<Camera>();
            camera.fieldOfView = 42f;
            camera.enabled = false;
        }

        public static void RenderControlCameras()
        {
            int exit = 1;
            try
            {
                string scene = EditorTools.Arg("-qaScene", "Boot");
                int w = int.Parse(EditorTools.Arg("-qaWidth", "2340"));
                int h = int.Parse(EditorTools.Arg("-qaHeight", "1080"));
                string tier = EditorTools.Arg("-qaTier", "Medium");
                string outDir = EditorTools.Arg("-qaOutput", Path.Combine(EditorTools.RepoRoot, "artifacts", "visual-qa", scene));
                string lighting = EditorTools.Arg("-qaLighting", null);
                string only = EditorTools.Arg("-qaCameras", null);
                // ADR 0043 option (c) A/B: phone-style white-balance adaptation strength (not a default).
                string wb = EditorTools.Arg("-qaWbAdapt", null);
                if (!string.IsNullOrEmpty(wb)) EnvironmentLighting.WhiteBalanceOverride = float.Parse(wb, System.Globalization.CultureInfo.InvariantCulture);
                int count = 0;
                if (Environment.GetEnvironmentVariable("KAMION_QA_NAV_MATRIX") == "1")
                {
                    foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        foreach (var preset in new[] { "clear", "overcast", "night" })
                        {
                            string dir = Path.Combine(outDir, $"{size.x}x{size.y}-{preset}");
                            if (Render(scene, size.x, size.y, tier, dir, preset, only) != 1)
                                throw new InvalidOperationException("Expected one cab camera for " + dir);
                            count++;
                        }
                }
                else count = Render(scene, w, h, tier, outDir, lighting, only);
                exit = count > 0 ? 0 : 1;
                Debug.Log($"VISUALQA_RESULT: {(exit == 0 ? "OK" : "NO_CAMERAS")} rendered={count} dir={outDir}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.Log("VISUALQA_RESULT: FAILED");
            }
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        [MenuItem("Kamion/Visual QA/Render Boot control cameras")]
        static void MenuRenderBoot() =>
            Render("Boot", 2340, 1080, "Medium", Path.Combine(EditorTools.RepoRoot, "artifacts", "visual-qa", "Boot"));

        [MenuItem("Kamion/Visual QA/Render WorldC control cameras")]
        static void MenuRenderWorld() =>
            Render("WorldC", 2340, 1080, "Medium", Path.Combine(EditorTools.RepoRoot, "artifacts", "visual-qa", "WorldC"));

        [MenuItem("Kamion/Visual QA/Render DrivingLab control cameras")]
        static void MenuRenderLab() =>
            Render("DrivingLab", 2340, 1080, "Medium", Path.Combine(EditorTools.RepoRoot, "artifacts", "visual-qa", "DrivingLab"));

        public static int Render(string sceneName, int width, int height, string tier, string outDir, string lighting = null, string onlyCameras = null)
        {
            string scenePath = AssetDatabase.FindAssets("t:Scene " + sceneName)
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
            if (scenePath == null) throw new FileNotFoundException("Scene not found: " + sceneName);

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("No graphics device (-nographics?) — visual QA needs a GPU.");

            // ADR 0269 propozycja 2 (night-pc-s23): -qaPcTiers 1 renders the PC tier (URP_PC_<tier> asset + PcGraphicsTiers.Overlay
            // of the quality tier) instead of the phone tier; editor state is restored at the end.
            bool pc = EditorTools.Arg("-qaPcTiers", "0") == "1";
            string wide = EditorTools.Arg("-qaWideGlass", "");
            var hudPrefs = Game.Controls.HudPreferences.Current;
            if (wide.Length > 0)
            {
                var capturePrefs = hudPrefs;
                capturePrefs.MirrorWide = wide == "on";
                Game.Controls.HudPreferences.OverrideForSession(capturePrefs);
            }
            if (pc) PcGraphicsTiers.ForceEnabled = true;
            try
            {
                return RenderTier(sceneName, width, height, tier, outDir, lighting, onlyCameras, pc);
            }
            finally
            {
                if (pc) { PcGraphicsTiers.RestoreEditorState(); PcGraphicsTiers.ForceEnabled = null; }
                if (wide.Length > 0) Game.Controls.HudPreferences.OverrideForSession(hudPrefs);
            }
        }

        static int RenderTier(string sceneName, int width, int height, string tier, string outDir, string lighting, string onlyCameras, bool pc)
        {
            string scenePath = AssetDatabase.FindAssets("t:Scene " + sceneName)
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
            QualityTiers.Apply(tier);
            if (pc) Debug.Log($"[VISUALQA] PC tier {tier}: pipeline {QualitySettings.renderPipeline?.name}");
            ShaderUtil.allowAsyncCompilation = false; // avoid cyan placeholder shaders in captures
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            WorldNeighbourQa.Prepare(tier);
            Directory.CreateDirectory(outDir);

            // Look development (ADR 0010): lighting preset and the tier's camera-side settings (post, AA, far clip).
            var env = UnityEngine.Object.FindAnyObjectByType<EnvironmentLighting>();
            if (env != null)
            {
                var region = WorldNeighbourQa.StartRoot();
                if (region != null) env.SetCloudTile(region.anchorX, region.anchorY);
                if (!string.IsNullOrEmpty(lighting) && !env.SetPreset(lighting)) throw new ArgumentException("unknown lighting preset " + lighting);
                env.Apply();
            }
            var profile = QualityProfile.Load();
            QualityProfile.Tier tierSettings = default;
            bool hasTier = profile != null && profile.TryGet(tier, out tierSettings);
            if (hasTier && pc) tierSettings = PcGraphicsTiers.Overlay(tierSettings);
            // Diagnostic A/B (pc-visual-s23): -qaAniso 0|1|2 overrides QualitySettings.anisotropicFiltering for this render
            // (restored by PcGraphicsTiers.RestoreEditorState with -qaPcTiers 1; without it the editor value is put back below).
            string anisoArg = EditorTools.Arg("-qaAniso", null);
            AnisotropicFiltering anisoPrev = QualitySettings.anisotropicFiltering;
            if (!string.IsNullOrEmpty(anisoArg)) QualitySettings.anisotropicFiltering = (AnisotropicFiltering)int.Parse(anisoArg);
            // Ablation renders in the editor (same keys as the phone launch overrides): -qaRq "rq_hlod=0,rq_trees=0".
            string rq = EditorTools.Arg("-qaRq", null);

            if (hasTier && !string.IsNullOrEmpty(rq))
            {
                var kv = rq.Split(',').Select(s => s.Split('=')).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
                Debug.Log("[VISUALQA] overrides: " + RenderOverrides.Parse(k => kv.TryGetValue(k, out var v) ? v : null));
                tierSettings = RenderOverrides.ApplyTo(tierSettings);
                // The player applies rq_lod in play mode. PC preview saves/restores this level in Render's finally.
                if (pc && RenderOverrides.LodBias.HasValue)
                {
                    QualitySettings.lodBias = tierSettings.lodBias;
                    Debug.Log($"[VISUALQA] effective lodBias={QualitySettings.lodBias:R}");
                }
            }
            // The world volume carries the tonemapper; EnvironmentLighting adds a runtime look-grading volume (D23).
            var volume = UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)
                .FirstOrDefault(v => v.sharedProfile != null && v.sharedProfile.Has<UnityEngine.Rendering.Universal.Tonemapping>());
            var applier = UnityEngine.Object.FindAnyObjectByType<QualityProfileApplier>(FindObjectsInactive.Include);
            var worldTextures = applier != null ? applier.worldTextures : null;
            string[] filter = string.IsNullOrEmpty(onlyCameras) ? null : onlyCameras.Split(',');

            // -qaGate3 <gate3_cameras.json>: adds the Stage 3 gate cameras (same code as the phone's qacam_set=gate3,
            // re-seated on the road collision) so scripts/gate3-evidence.ps1 can render them in the editor.
            string gate3Json = EditorTools.Arg("-qaGate3", null);
            // Colliders are saved disabled and cooked by the player at load; do the same so the gate cameras seat and the
            // contact shadows ray-cast onto the road like on the phone (r5 E-N1: the edit-mode wheel-plane fallback hid the
            // trailer patch under the asphalt).
            foreach (var ck in UnityEngine.Object.FindObjectsByType<Game.World.WorldCollisionCooker>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ck.Cook();
            if (sceneName == DrivingLabLayout.SceneName) PrepareDrivingLabPreview();
            Physics.SyncTransforms();
            // D84 cab-view-s24: -qaTruckPose E,N,headingDeg moves the combination (e.g. onto a roundabout ring).
            CabViewQa.ApplyTruckPose(EditorTools.Arg("-qaTruckPose", null));
            if (!string.IsNullOrEmpty(gate3Json))
            {
                Game.Gameplay.Gate3Cameras.CreateAll(WorldNeighbourQa.StartRoot(), null, File.ReadAllText(gate3Json));
            }
            var cams = UnityEngine.Object.FindObjectsByType<ControlCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => filter == null || filter.Any(f => Game.Gameplay.Gate3Cameras.Norm(f) == Game.Gameplay.Gate3Cameras.Norm(c.id)))
                .OrderBy(c => c.id, StringComparer.Ordinal).ToArray();
            string skyView = EditorTools.Arg("-qaSkyView", "");
            if (skyView.Length > 0 && (cams.Length != 1 || cams[0].GetComponent<Camera>().orthographic ||
                cams[0].includeDiagnosticsOverlay || cams[0].includeDrivingHud))
                throw new ArgumentException("-qaSkyView requires exactly one perspective control camera without UI.");
            var skyRotation = skyView.Length > 0 ? ParseSkyView(skyView) : (Quaternion?)null;
            bool lightingAudit = EditorTools.Arg("-qaLightingAudit", "0") == "1";
            int msaa = 1; float scale = 1f;
            if (hasTier)
            {
                UnityEngine.Rendering.Universal.Tonemapping tm = null;
                foreach (var qa in cams)
                {
                    // Keep the authored far clip of lab cameras when it is shorter than the tier's.
                    var c = qa.GetComponent<Camera>();
                    float far = c.farClipPlane;
                    QualityProfileApplier.Apply(tierSettings, c, volume, worldTextures, ref tm);
                    c.farClipPlane = Mathf.Min(far, tierSettings.cameraFarClip);
                }
                // ADR 0010 A/B: -qaTonemap Neutral|ACES|None overrides the tier's tonemapper for comparison renders.
                string tmArg = EditorTools.Arg("-qaTonemap", null);
                if (tm != null && !string.IsNullOrEmpty(tmArg) && Enum.TryParse(tmArg, true, out UnityEngine.Rendering.Universal.TonemappingMode tmMode))
                {
                    tm.mode.value = tmMode;
                    tm.active = tmMode != UnityEngine.Rendering.Universal.TonemappingMode.None;
                }
                msaa = Mathf.Max(1, tierSettings.msaa);
                scale = tierSettings.renderScale;
                // -qaRenderScale 0.80: render at another scale than the tier's (ADR 0046 adaptive floor, wire / AA checks)
                if (float.TryParse(EditorTools.Arg("-qaRenderScale", ""), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float rsArg) && rsArg > 0.1f && rsArg <= 2f)
                    scale = rsArg;
            }
            // D84 cab-view-s24: -qaCabViewAudit <tsv> - mirror heads / windscreen top edge vs the cab-view frames.
            CabViewQa.Audit(EditorTools.Arg("-qaCabViewAudit", null), cams, width, height);
            var stats = new System.Text.StringBuilder();
            // Warm-up: the very first Camera.Render after opening a scene in batchmode can draw with
            // stale per-material SRP-batcher data (every object showed the ground material). Render
            // each camera once into a throwaway target before capturing.
            if (cams.Length > 0)
            {
                var warm = new RenderTexture(256, 128, 24);
                foreach (var qa in cams)
                {
                    var c = qa.GetComponent<Camera>();
                    bool active = qa.gameObject.activeSelf;
                    qa.gameObject.SetActive(true);
                    var prev = c.targetTexture;
                    c.targetTexture = warm;
                    c.Render();
                    c.targetTexture = prev;
                    qa.gameObject.SetActive(active);
                }
                warm.Release();
                UnityEngine.Object.DestroyImmediate(warm);
            }

            int rendered = 0;
            foreach (var qa in cams)
            {
                var cam = qa.GetComponent<Camera>();
                var previousRotation = cam.transform.rotation;
                var previousClearFlags = cam.clearFlags;
                bool wasActive = qa.gameObject.activeSelf;
                bool wasEnabled = cam.enabled;
                qa.gameObject.SetActive(true);

                // Vehicle mirrors and reversing cameras render into their textures first (LateUpdate does not run here).
                // ADR 0340 addendum 2: as in the game, the mirrors know whether their picture goes to HUD windows (grading).
                RenderTextureMirror.ForceRender = qa.includeDrivingHud && qa.drivingHudMirrorInsets;
                bool wide = Game.Controls.HudPreferences.Current.MirrorWide;
                RenderTextureMirror.ForceWide = RenderTextureMirror.ForceRender && wide;
                int wideCameras = 0, wideTextures = 0;
                foreach (var m in UnityEngine.Object.FindObjectsByType<RenderTextureMirror>(FindObjectsSortMode.None))
                {
                    bool classIV = m.Class == 4;
                    if (classIV)
                    {
                        // The preference also controls the physical glass when there are no HUD windows.
                        ++wideCameras;
                        m.SetCaptureEnabled(wide);
                    }
                    m.RenderNow();
                    if (classIV && m.Texture != null) ++wideTextures;
                }
                if (wideCameras > 0)
                {
                    int wideRenders = wide ? wideCameras : 0;
                    Debug.Log($"[VISUALQA] {qa.id}: class IV renders={wideRenders} cameras={wideCameras} textures={wideTextures}");
                }
                MirrorDump.BenchOnce();   // ADR 0342: KAMION_MIRROR_BENCH=1 - GPU cost of the mirror configurations (interleaved, synced)
                // Optional steering-wheel angle and wiper pose, matching VehicleVisuals.
                var savedSteer = new System.Collections.Generic.List<(Transform t, Quaternion rot)>();
                string steerArg = EditorTools.Arg("-qaSteerDeg", null);
                if (!string.IsNullOrEmpty(steerArg) && float.TryParse(steerArg, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float steerDeg))
                {
                    foreach (var vv in UnityEngine.Object.FindObjectsByType<VehicleVisuals>(FindObjectsSortMode.None))
                    {
                        if (vv.steeringWheel == null) continue;
                        savedSteer.Add((vv.steeringWheel, vv.steeringWheel.localRotation));
                        vv.steeringWheel.localRotation = vv.steeringWheel.localRotation * Quaternion.AngleAxis(-steerDeg, Vector3.forward);
                    }
                }
                string wiperArg = EditorTools.Arg("-qaWiperPhase", null);
                bool poseWipers = !string.IsNullOrEmpty(wiperArg);
                if (poseWipers || (WorldAtmosphere.WetOverride ?? env?.Active?.wetness ?? 0f) > 0f)
                {
                    float phase = poseWipers ? float.Parse(wiperArg, System.Globalization.CultureInfo.InvariantCulture) : 0f;
                    int found = 0;
                    foreach (var vv in UnityEngine.Object.FindObjectsByType<VehicleVisuals>(FindObjectsSortMode.None))
                    {
                        var (left, right) = vv.FindWipers();
                        if (left == null || right == null) continue;
                        found++;
                        if (vv.TryGetComponent<TruckVisualRig>(out var truck))
                        {
                            var drive = new WiperDrive();
                            drive.CycleMode();
                            drive.Step(0.001f);
                            drive.Step(WiperDrive.SlowSeconds * phase);
                            new WindscreenWipe(truck, left, right).Apply(drive);
                        }
                        if (!poseWipers) continue;
                        savedSteer.Add((left, left.localRotation));
                        savedSteer.Add((right, right.localRotation));
                        left.localRotation *= WiperDrive.Rotation(phase, WiperDrive.LeftSweepDegrees);
                        right.localRotation *= WiperDrive.Rotation(phase, WiperDrive.RightSweepDegrees);
                    }
                    if (poseWipers && found == 0) throw new InvalidOperationException("Wiper pose requested, but no TRAKT wiper pivots were found");
                }
                // Art truck (A7): tier binding, lamp state and the cab fill for this camera (LateUpdate does not run here).
                foreach (var rig in UnityEngine.Object.FindObjectsByType<TruckVisualRig>(FindObjectsSortMode.None)) rig.Apply();
                // ADR 0175 evidence: -qaTruckLamps rearfog,hazard,low forces lamp groups on for the render (default: solver state).
                // ADR 0178 lamp-hue check: "brake" lights the stop lamps; KAMION_QA_LAMPS (env) is accepted as the same list.
                string lampSet = EditorTools.Arg("-qaTruckLamps", "") + "," + (System.Environment.GetEnvironmentVariable("KAMION_QA_LAMPS") ?? "");
                var truckLights = UnityEngine.Object.FindObjectsByType<TruckLights>(FindObjectsSortMode.None);
                var lampFlags = lampSet.Split(',');
                bool lampMatrix = lampFlags.Contains("matrix");
                if (lampMatrix && truckLights.Length != 1)
                    throw new InvalidOperationException("The lamp matrix requires exactly one TruckLights instance.");
                foreach (var tl in truckLights)
                {
                    if (lampMatrix)
                    {
                        tl.forceLowBeam = lampFlags.Contains("low");
                        tl.forceLowBeamOff = !tl.forceLowBeam;
                        tl.rearFog = lampFlags.Contains("rearfog");
                        tl.forceBrake = lampFlags.Contains("brake");
                        tl.forceReverse = lampFlags.Contains("reverse");
                        tl.indicatorLever = lampFlags.Contains("hazard") || lampFlags.Contains("hazard-dark") ? 2 : 0;
                        tl.flasherLit = lampFlags.Contains("hazard");
                    }
                    else
                    {
                        if (lampFlags.Contains("low") || lampFlags.Contains("rearfog")) tl.forceLowBeam = true;
                        if (lampFlags.Contains("rearfog")) tl.rearFog = true;
                        if (lampFlags.Contains("brake")) tl.forceBrake = true;
                        if (lampFlags.Contains("reverse")) tl.forceReverse = true;   // ADR 0299: reversing-lamp halo
                        if (lampFlags.Contains("hazard")) { tl.indicatorLever = 2; tl.flasherLit = true; }
                    }
                    tl.forceRearOff = lampFlags.Contains("rearoff");
                    tl.Refresh();
                    if (lampMatrix)
                    {
                        var state = tl.StateTexture;
                        var groups = new[] { LampPhotometry.TailBrake, LampPhotometry.Tail, LampPhotometry.Stop,
                            LampPhotometry.MarkerRear, LampPhotometry.MarkerSide, LampPhotometry.Reverse, LampPhotometry.FogRear,
                            LampPhotometry.IndL, LampPhotometry.IndR };
                        string active = string.Join(",", groups.Where(group => state.GetPixel(group, 0).r > 0f));
                        float exposure = Shader.GetGlobalFloat("_KamionExposure");
                        stats.AppendLine(FormattableString.Invariant($"[B-067] camera={qa.id} exposure={exposure:R} active={active}"));
                    }
                }
                // ADR 0181 r2 (review s20 P1-3): camera ids ending in "-bobtail" show the tractor without its trailer (the
                // tractor's rear plate and plate lamp sit under the coupled trailer); its renderers are restored after the frame.
                var bobtailHidden = new System.Collections.Generic.List<Renderer>();
                bool bobtail = qa.id.EndsWith("-bobtail", StringComparison.Ordinal);
                if (bobtail)
                    foreach (var tb in UnityEngine.Object.FindObjectsByType<TrailerBody>(FindObjectsSortMode.None))
                        foreach (var r in tb.GetComponentsInChildren<Renderer>())
                            if (r.enabled) { r.enabled = false; bobtailHidden.Add(r); }
                if (lampFlags.Contains("nohalo"))
                    foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                        if (r.enabled && r.name == "LampHalo") { r.enabled = false; bobtailHidden.Add(r); }
                var rearTrailer = bobtail || EditorTools.Arg("-qaParkedTrailer", "") == "1"
                    ? null : UnityEngine.Object.FindAnyObjectByType<TrailerVisualRig>();
                foreach (var tl in truckLights) tl.RefreshRearSpill(rearTrailer);
                if (lampFlags.Contains("nohalo"))
                    Debug.Log($"[VISUALQA] {qa.id}: rear material emitters={Shader.GetGlobalVector("_KamionRearMin").w:F0}");
                // Live cab screens (cluster, navigation, DIN) drawn from the (parked) vehicle state for this light.
                foreach (var vb in UnityEngine.Object.FindObjectsByType<VehicleBody>(FindObjectsSortMode.None))
                {
                    var screens = Game.Gameplay.CabScreensInstaller.Install(vb);
                    if (screens == null) continue;
                    screens.RenderNow();
                    Debug.Log($"[VISUALQA] cab screens {vb.name}: refresh {screens.LastCpuMs:F3} ms CPU, cluster {screens.Cluster.VertexCount} verts, nav {screens.Nav.VertexCount} verts, night={screens.State.Night}, clock={screens.State.ClockMinutes / 60:D2}:{screens.State.ClockMinutes % 60:D2}");
                }
                // A8: contact shadows, the vehicle reflection capture and the dusk street-lamp lights (no LateUpdate here).
                ContactShadowCaster.RefreshAll();
                for (int ci = 0; ci < ContactShadowCaster.Count; ci++)
                {
                    var csc = ContactShadowCaster.Get(ci);
                    Debug.Log($"[QA] contact shadow {csc.name}: {csc.LastVertices} vertices, {csc.LastHits} ground hits; {csc.LastDiagnostics}");
                }
                if (VehicleReflectionCapture.Active != null) VehicleReflectionCapture.Active.RenderAllNow();
                // StreetLamps is added with HideFlags.DontSave, which FindObjectsByType skips (ADR 0062: the QA frames never
                // refreshed the lamp lights / pools before): take it from the EnvironmentLighting object.
                var lampsHost = UnityEngine.Object.FindAnyObjectByType<EnvironmentLighting>();
                var lamps = lampsHost != null ? lampsHost.GetComponent<StreetLamps>() : null;
                if (lamps != null) lamps.RefreshLights(cam);
                Debug.Log("[QA] street lamps: " + StreetLamps.Diagnostics);
                if (StreetLamps.PoolCount > 0) Debug.Log($"[QA] lamp pools {cam.name} @ {cam.transform.position}: " + StreetLamps.PoolDiagnostics);
                // -qaCabFill off: A/B frames without the cab fill and the cab-view lift (A7 before/after).
                if (EditorTools.Arg("-qaCabFill", "on") == "off")
                {
                    Shader.SetGlobalVector("_CabFill", Vector4.zero);
                    Shader.SetGlobalFloat("_CabGain", 1f);
                }
                else foreach (var cl in UnityEngine.Object.FindObjectsByType<CabInteriorLighting>(FindObjectsSortMode.None))
                {
                    // -qaCabView none: the phone path before ADR 0044 r9 (Camera.main null under qacam -> no cab-view
                    // state, A/B of the phone/editor mismatch). The build's per-frame path is RefreshForView (EditMode
                    // CabViewCameraTests); here the camera is passed explicitly.
                    if (EditorTools.Arg("-qaCabView", "explicit") == "none") cl.Refresh(null);
                    else cl.Refresh(cam);
                    Debug.Log($"[QA] cab light {qa.id}: fill {cl.LastFill.ToString("F4")} gain {cl.LastGain:F2} (meter {cl.LastMeterEv:F2} EV)");
                }
                // REVIEW r6 W-P0 measurement: -qaWires off hides the power-line conductors, -qaWires solid draws them at
                // full opacity in black (alpha = coverage of the >= 1.2 px core only); the differences of the three
                // renders give the expected wire path and the drawn wire (gaps per 100 px, wires-streaks-v2 evidence).
                string wiresArg = EditorTools.Arg("-qaWires", "on");
                if (wiresArg == "off" || wiresArg == "solid")
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var mats = r.sharedMaterials;
                        bool any = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            if (mats[mi] == null || mats[mi].shader == null || mats[mi].shader.name != "Kamion/World Wire") continue;
                            var g = new Material(mats[mi]) { hideFlags = HideFlags.DontSave };
                            if (wiresArg == "off") g.SetFloat("_MaxAlpha", 0f);
                            else { g.SetFloat("_MaxAlpha", 1f); g.SetFloat("_AlphaGamma", 0f); g.SetVector("_BaseColor", Vector4.zero); }
                            mats[mi] = g; any = true;
                        }
                        if (any) r.sharedMaterials = mats;
                    }
                // Parapet run-off A/B: -qaRunoff off renders the hall walls without the _RUNOFF streak layer.
                if (EditorTools.Arg("-qaRunoff", "on") == "off")
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var mats = r.sharedMaterials;
                        bool any = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            if (mats[mi] == null || !mats[mi].IsKeywordEnabled("_RUNOFF")) continue;
                            var g = new Material(mats[mi]) { hideFlags = HideFlags.DontSave };
                            g.DisableKeyword("_RUNOFF");
                            mats[mi] = g; any = true;
                        }
                        if (any) r.sharedMaterials = mats;
                    }
                // ADR 0043 diagnostic: -qaNoGlass leaves only the grey Fresnel loss of the glazing (no body absorption,
                // grime, film or interior reflection), so sky-through-glass can be compared with the real glass in one frame.
                if (EditorTools.Arg("-qaNoGlass", null) == "1")
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var mats = r.sharedMaterials;
                        bool any = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            if (mats[mi] == null || mats[mi].shader == null || mats[mi].shader.name != "Kamion/Truck Glass") continue;
                            var g = new Material(mats[mi]) { hideFlags = HideFlags.DontSave };
                            g.SetFloat("_Opacity", 0f); g.SetFloat("_Grime", 0f); g.SetFloat("_Wiper", 0f);
                            g.SetVector("_InteriorAlbedo", Vector4.zero);
                            mats[mi] = g; any = true;
                        }
                        if (any) { r.sharedMaterials = mats; Debug.Log($"[QA] no-glass: {r.name} enabled={r.enabled} visible={r.isVisible} layer={r.gameObject.layer}"); }
                    }

                // UI is rendered in its own pass (UI layer only, transparent clear) and composited over the world
                // image (premultiplied "over"), exactly like the runtime Screen Space - Overlay canvas: world geometry
                // can never draw over the HUD. (A Screen Space - Camera canvas on the world camera let non-static scene
                // objects - signs, cones - draw over HUD buttons, e.g. the "0 m" sign over the gear "−" button.)
                Camera uiCam = null;
                int prevMask = cam.cullingMask;
                bool ui = qa.includeDiagnosticsOverlay || qa.includeDrivingHud;
                if (ui)
                {
                    var uiGo = new GameObject("QA_UICamera");
                    uiGo.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
                    uiCam = uiGo.AddComponent<Camera>();
                    uiCam.enabled = false;
                    uiCam.fieldOfView = cam.fieldOfView; uiCam.nearClipPlane = 0.05f; uiCam.farClipPlane = 10f;
                    uiCam.cullingMask = 1 << 5;
                    uiCam.clearFlags = CameraClearFlags.SolidColor;
                    uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                    uiCam.allowHDR = false; uiCam.allowMSAA = false;
                    var ud = uiGo.AddComponent<UniversalAdditionalCameraData>();
                    ud.renderPostProcessing = false; ud.renderShadows = false; ud.antialiasing = AntialiasingMode.None;
                    cam.cullingMask = prevMask & ~(1 << 5);
                }
                if (skyRotation.HasValue)
                {
                    cam.transform.rotation = skyRotation.Value;
                    cam.clearFlags = CameraClearFlags.Skybox;
                    cam.cullingMask = 0;
                }

                DiagnosticsOverlay overlay = null;
                if (qa.includeDiagnosticsOverlay)
                {
                    overlay = DiagnosticsOverlay.Create(uiCam, new DefaultPlatformServices(), null);
                    // Simulate the A16 camera cutout in landscape (left edge, ~4 % of width).
                    overlay.OverrideSafeAreaNormalized(new Rect(0.04f, 0f, 0.96f, 1f));
                }

                Game.UI.Navigation.MiniMapView mini = null;
                DrivingHud hud = null;
                if (qa.includeDrivingHud)
                {
                    var ctx = new DrivingHudContext();
                    if (qa.drivingHudReverseCamera)
                    {
                        var trailer = UnityEngine.Object.FindAnyObjectByType<TrailerBody>();
                        var rc = trailer != null ? trailer.GetComponentInChildren<ReversingCamera>(true) : null;
                        if (rc != null)
                        {
                            rc.RenderNow();
                            var revTex = rc.Texture;
                            ctx.ReverseCameraTexture = () => revTex;
                            ctx.ReverseCameraLabel = () => "KAMERA COFANIA (naczepa)";
                        }
                    }
                    if (qa.drivingHudMirrorInsets)
                    {
                        foreach (var mir in UnityEngine.Object.FindObjectsByType<RenderTextureMirror>(FindObjectsSortMode.None))
                        {
                            var mt = mir.Texture;
                            if (!mir.main)
                            {
                                // ADR 0340 addendum: class IV pair for the lower glass of the mirror heads
                                if (mir.Class != 4 || mir.glass == null) continue;
                                var truck = mir.GetComponentInParent<Game.Vehicle.Runtime.TruckVisualRig>();
                                var rootT = truck != null ? truck.transform : mir.transform.root;
                                if (rootT.InverseTransformPoint(mir.glass.bounds.center).x < 0f) ctx.LeftWideMirrorTexture = () => mt;
                                else ctx.RightWideMirrorTexture = () => mt;
                                continue;
                            }
                            if (mir.phase == 0) ctx.LeftMirrorTexture = () => mt; else ctx.RightMirrorTexture = () => mt;
                            // ADR 0340 addendum 2: bracket of the HUD head to the cab mount as this control camera sees it
                            var mm = mir; var viewCam = cam; float viewAspect = width / (float)height;
                            Func<Vector3> mount = () => RenderTextureMirror.ViewportOf(viewCam, mm.CabMountWorld(), viewAspect);
                            if (Environment.GetEnvironmentVariable("KAMION_QA_MIRROR_MOUNT") == "0") mount = null;
                            if (mir.phase == 0) ctx.LeftMirrorMountViewport = mount; else ctx.RightMirrorMountViewport = mount;
                        }
                    }
                    // D90 / ADR 0294: cab control cameras render the cab-view HUD (no speed strip over the live dash cluster).
                    bool cabView = CabViewQa.IsCabCameraId(qa.id);
                    ctx.CameraModeOverride = () => cabView ? Game.Cameras.CameraMode.Cab : Game.Cameras.CameraMode.Chase;
                    // ADR 0344 addendum evidence: KAMION_QA_PARK=1 lights the parking-brake tile (no live vehicle in the editor run)
                    DrivingHud.QaParkingBrakeTile = Environment.GetEnvironmentVariable("KAMION_QA_PARK") == "1";
                    hud = DrivingHud.Create(uiCam, ctx);
                    hud.OverrideSafeAreaNormalized(new Rect(0.04f, 0f, 0.96f, 1f));
                    hud.SetTelemetryVisible(qa.drivingHudTelemetry);
                    if (Environment.GetEnvironmentVariable("KAMION_QA_NAV_MATRIX") == "1")
                    {
                        hud.OverrideDesktop(true);
                        var nav = Game.UI.Navigation.NavigationService.Install(hud.gameObject, null, null, null, "bialystok-industrial-c");
                        nav.NightSource = () => lighting == "night";
                        nav.SetPoseForTest(new Vector2(-1.7f, -897.8f), 270f, 0f);
                        mini = Game.UI.Navigation.MiniMapView.Create(hud, nav);
                    }
                    hud.RefreshNow();
                }

                s_DiagLegendPath = Path.Combine(outDir, qa.id + "_colorby.txt");
                ApplyDiagGlobals(cam);   // render-artifacts-s24: KAMION_QA_DIAG shader-global probes (no effect when unset)
                var prevTarget = cam.targetTexture;
                cam.enabled = true;
                var world = RenderToPixels(cam, width, height, out _, null, msaa, scale);
                if (lightingAudit)
                {
                    if (env?.Model == null) throw new InvalidOperationException("Lighting audit requires EnvironmentLighting.");
                    var p = cam.transform.position;
                    var d = cam.transform.forward;
                    var sun = Shader.GetGlobalVector("_KamionGISun");
                    var gi = Shader.GetGlobalVector("_KamionGIHeight");
                    var map = WorldSkyVisibility.Active;
                    string mapScene = map != null && map.map != null ? map.gameObject.scene.name : "none";
                    float ev = -Mathf.Log(1.2f * env.Model.Exposure, 2f);
                    stats.AppendLine(FormattableString.Invariant(
                        $"[LIGHTING] camera={qa.id} pos={p.x:R},{p.y:R},{p.z:R} dir={d.x:R},{d.y:R},{d.z:R} vfov={cam.fieldOfView:R} ev={ev:R} mapScene={mapScene} gi={gi.w:R} sunG={sun.x:R} sunB={sun.y:R} farSun={sun.z:R}"));
                }
                RestoreDiagPreset();
                string detailCamera = EditorTools.Arg("-qaStatsDetailCamera", null);
                string detailPath = EditorTools.Arg("-qaStatsDetailPath", null);
                stats.AppendLine(SceneStats.Estimate(cam, hasTier ? tierSettings.shadowDistance : QualitySettings.shadowDistance,
                    hasTier ? tierSettings.shadowCascades : 1, qa.id,
                    !string.IsNullOrEmpty(detailCamera) && qa.id == detailCamera ? detailPath : null));
                // -qaTimeFrames N: N more renders of this camera at the tier's size / MSAA, wall time with a 1-pixel readback
                // at the end (GPU-synchronised): an editor-GPU estimate of the frame cost for A/B comparisons (ADR 0023).
                int timeN = int.Parse(EditorTools.Arg("-qaTimeFrames", "0"));
                if (timeN > 0)
                {
                    int tw = Mathf.RoundToInt(width * scale), th = Mathf.RoundToInt(height * scale);
                    var trt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = msaa };
                    var one = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    cam.targetTexture = trt;
                    void Sync() { RenderTexture.active = trt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); one.Apply(); RenderTexture.active = null; }
                    cam.Render(); Sync();
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int k = 0; k < timeN; k++) cam.Render();
                    Sync();
                    double ms = sw.Elapsed.TotalMilliseconds / timeN;
                    cam.targetTexture = null;
                    trt.Release(); UnityEngine.Object.DestroyImmediate(trt); UnityEngine.Object.DestroyImmediate(one);
                    stats.AppendLine($"  {qa.id} editor frame time: {ms:F2} ms over {timeN} renders ({tw}x{th}, msaa {msaa}, {SystemInfo.graphicsDeviceName})");
                    Debug.Log($"VISUALQA_TIMING {qa.id} {ms:F3}");
                }
                var wi = Game.World.WorldInstances.Last;
                if (wi.Draws > 0)
                    stats.AppendLine($"  {qa.id} instanced (props+trees): draws {wi.Draws}, instances {wi.Instances}, triangles {wi.Triangles / 1000}k, cells {wi.VisibleCells}, forest HLOD cells {wi.HlodCells}, trianglesExact {wi.Triangles}, shadowCasterDraws {wi.ShadowDraws}, shadowCasterTriangles {wi.ShadowTriangles}");
                Color32[] pixels = world;
                if (ui)
                {
                    // Canvas roots must be on the UI layer for the UI-only camera; the camera must be enabled for canvases.
                    if (hud != null) SetLayer(hud.transform, 5);
                    if (overlay != null) SetLayer(overlay.transform, 5);
                    uiCam.enabled = true;
                    var over = RenderToPixels(uiCam, width, height, out _, () =>
                    {
                        // Lay the canvases out for the capture resolution (the camera now targets the texture).
                        if (overlay != null) overlay.RefreshNow();
                        if (hud != null)
                        {
                            // Capture the same pressed appearance as keyboard or a pointer hold in the player.
                            bool held = Game.Core.AudioCues.HornHudHeld;
                            try
                            {
                                if (Environment.GetEnvironmentVariable("KAMION_QA_HORN") == "1")
                                    Game.Core.AudioCues.HornHudHeld = true;
                                hud.RefreshNow();
                                if (mini != null)
                                {
                                    mini.Relayout(true);
                                    if (!mini.Visible) throw new InvalidOperationException("Minimap hidden in QA capture");
                                    mini.Draw(0f);
                                }
                                // adaptive layout (ADR 0079) follows the capture size
                            }
                            finally { Game.Core.AudioCues.HornHudHeld = held; }
                        }
                        Canvas.ForceUpdateCanvases();
                    });
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var u = over[i];
                        int inv = 255 - u.a;
                        pixels[i] = new Color32((byte)Mathf.Min(255, u.r + world[i].r * inv / 255), (byte)Mathf.Min(255, u.g + world[i].g * inv / 255),
                            (byte)Mathf.Min(255, u.b + world[i].b * inv / 255), 255);
                    }
                }
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.SetPixels32(pixels);
                tex.Apply();

                string file = Path.Combine(outDir, qa.id + ".png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Debug.Log($"[VISUALQA] {qa.id} → {file}");
                rendered++;
                // -qaEnvDump 1 (ADR 0056): the vehicle reflection cube used for this frame -> <id>_envcube.png (6 faces).
                if (EditorTools.Arg("-qaEnvDump", "0") == "1" && VehicleReflectionCapture.Active != null)
                    VehicleReflectionCapture.Active.DumpStrip(Path.Combine(outDir, qa.id + "_envcube.png"));
                // -qaMask <renderer>[:<slot>][;...]: one more render of the same camera with the matching renderer slots
                // drawn flat magenta (depth and every other surface unchanged) -> <id>_mask.png, so a measurement script
                // can select exactly e.g. the steering-wheel rim (STEERING_WHEEL:MI_Cab_Leather) instead of a hand box.
                string maskSpec = EditorTools.Arg("-qaMask", null);
                if (!string.IsNullOrEmpty(maskSpec)) WriteMask(cam, width, height, msaa, scale, maskSpec, Path.Combine(outDir, qa.id + "_mask.png"));

                cam.targetTexture = prevTarget;
                cam.enabled = wasEnabled;
                foreach (var r in bobtailHidden) r.enabled = true;
                foreach (var (t, rot) in savedSteer) if (t != null) t.localRotation = rot;
                cam.cullingMask = prevMask;
                if (skyRotation.HasValue)
                {
                    cam.transform.rotation = previousRotation;
                    cam.clearFlags = previousClearFlags;
                }
                if (uiCam != null) UnityEngine.Object.DestroyImmediate(uiCam.gameObject);
                qa.gameObject.SetActive(wasActive);
                UnityEngine.Object.DestroyImmediate(tex);
                if (hud != null) UnityEngine.Object.DestroyImmediate(hud.gameObject);
                RenderTextureMirror.ForceRender = RenderTextureMirror.ForceWide = false;
                if (overlay != null || hud != null)
                {
                    var es = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
                    if (es != null) UnityEngine.Object.DestroyImmediate(es.gameObject);
                    if (overlay != null) UnityEngine.Object.DestroyImmediate(overlay.gameObject);
                }
            }
            string lightName = lighting ?? "scene";
            if (stats.Length > 0) File.WriteAllText(Path.Combine(outDir, "stats.txt"), $"tier={tier} lighting={lightName} msaa={msaa} renderScale={scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}" + System.Environment.NewLine + stats);
            if (!string.IsNullOrEmpty(anisoArg)) QualitySettings.anisotropicFiltering = anisoPrev;
            return rendered;
        }

        static Quaternion ParseSkyView(string value)
        {
            var angles = value.Split(',');
            if (angles.Length != 2 ||
                !float.TryParse(angles[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float yaw) ||
                !float.TryParse(angles[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float elevation) ||
                !(yaw >= 0f && yaw < 360f && elevation > -90f && elevation < 90f))
                throw new ArgumentException("-qaSkyView expects yaw in [0, 360) and elevation in (-90, 90), in degrees.");
            return Quaternion.Euler(-elevation, yaw, 0f);
        }

        static void WriteMask(Camera cam, int width, int height, int msaa, float scale, string spec, string file)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var flat = new Material(sh) { hideFlags = HideFlags.DontSave };
            flat.SetColor("_BaseColor", new Color(1f, 0f, 1f, 1f));
            var saved = new System.Collections.Generic.List<(Renderer r, Material[] m)>();
            int slots = 0;
            foreach (var part in spec.Split(';'))
            {
                var kv = part.Split(':');
                string rn = kv[0], sn = kv.Length > 1 ? kv[1] : null;
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.name.Contains(rn)) continue;
                    var mats = r.sharedMaterials;
                    var copy = (Material[])mats.Clone();
                    bool any = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && (sn == null || mats[i].name.Contains(sn))) { mats[i] = flat; any = true; slots++; }
                    if (!any) continue;
                    saved.Add((r, copy));
                    r.sharedMaterials = mats;
                }
            }
            var px = RenderToPixels(cam, width, height, out _, null, msaa, scale);
            foreach (var (r, m) in saved) r.sharedMaterials = m;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(flat);
            Debug.Log($"[VISUALQA] mask '{spec}': {slots} slots on {saved.Count} renderers ({string.Join(", ", saved.Select(x => x.r.name))}) → {file}");
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        /// <summary>Renders a camera into a temporary sRGB target and reads the pixels back (bottom-up rows).</summary>
        /// <summary>
        /// Renders like the phone: at render scale (URP ignores the asset's render scale for render-texture targets) with
        /// the tier's MSAA on the target, then bilinear upscale to the output size (what URP's final blit does on device).
        /// </summary>
        /// <summary>render-artifacts-s24 diagnostics: env KAMION_QA_DIAG = "global=value;..." overrides float shader globals
        /// right before each camera renders (e.g. "_KamionClearSkySaturation=1", "_KamionClearCloudCover=0"); a 4-vector
        /// global takes "x,y,z,w" ("_KamionSkyCap=0,0,0,0"). Unset = no effect. Measurement only, never in a build.</summary>
        static readonly System.Collections.Generic.List<(UnityEngine.Object p, System.Reflection.FieldInfo f, float v)> s_DiagPresetRestore =
            new System.Collections.Generic.List<(UnityEngine.Object, System.Reflection.FieldInfo, float)>();

        static void RestoreDiagPreset()
        {
            for (int i = s_DiagPresetRestore.Count - 1; i >= 0; i--) s_DiagPresetRestore[i].f.SetValue(s_DiagPresetRestore[i].p, s_DiagPresetRestore[i].v);
            s_DiagPresetRestore.Clear();
            for (int i = s_DiagMatRestore.Count - 1; i >= 0; i--) if (s_DiagMatRestore[i].r != null) s_DiagMatRestore[i].r.sharedMaterials = s_DiagMatRestore[i].m;
            s_DiagMatRestore.Clear();
            foreach (var m in s_DiagFlat) UnityEngine.Object.DestroyImmediate(m);
            s_DiagFlat.Clear();
            foreach (var a in s_DiagLightRestore) a();
            s_DiagLightRestore.Clear();
            if (s_DiagCam != null) { s_DiagCam.renderPostProcessing = s_DiagCamPost; s_DiagCam = null; }
            if (s_DiagFogSaved) { RenderSettings.fog = s_DiagFog; s_DiagFogSaved = false; }
        }

        // bank-smear-s24: "colorby:renderer|material|slot" draws every renderer slot unlit in a flat colour keyed by the
        // renderer name, the material name or both (post-processing and fog off, so the PNG colour is the key colour within
        // a few LSB); the legend (key -> 8-bit sRGB) goes to <outDir>/<camera>_colorby.txt for a pixel -> mesh lookup.
        // GPU-instanced props/trees (WorldInstances) keep their own materials. Measurement only, restored after the render.
        static readonly System.Collections.Generic.List<(Renderer r, Material[] m)> s_DiagMatRestore = new System.Collections.Generic.List<(Renderer, Material[])>();
        static readonly System.Collections.Generic.List<Material> s_DiagFlat = new System.Collections.Generic.List<Material>();
        static readonly System.Collections.Generic.List<Action> s_DiagLightRestore = new System.Collections.Generic.List<Action>();
        static UniversalAdditionalCameraData s_DiagCam;
        static bool s_DiagCamPost, s_DiagFog, s_DiagFogSaved;
        internal static string s_DiagLegendPath;

        static Color32 DiagKeyColor(int i)
        {
            // Well-separated colours: hue by golden ratio, three value/saturation bands.
            float h = (i * 0.618034f) % 1f;
            float s = (i % 3) == 0 ? 0.95f : (i % 3) == 1 ? 0.6f : 0.85f;
            float v = ((i / 3) % 2) == 0 ? 0.95f : 0.6f;
            return Color.HSVToRGB(h, s, v);
        }

        static void ApplyDiagColorBy(Camera cam, string mode)
        {
            // prim / vcol / vcolb: per-triangle hash, COLOR_0.rgb, COLOR_0.b (DiagPrimitive.shader), keyed per renderer
            float diagMode = mode == "prim" ? 0f : mode == "vcol" ? 1f : mode == "vcolb" ? 2f : mode == "nrm" ? 3f : mode == "wpos" ? 4f : -1f;
            var sh = diagMode >= 0f ? Shader.Find("Hidden/Kamion/DiagPrimitive") : Shader.Find("Universal Render Pipeline/Unlit");
            if (diagMode >= 0f) mode = "renderer";
            var keys = new System.Collections.Generic.Dictionary<string, Material>();
            var legend = new System.Text.StringBuilder();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var mats = r.sharedMaterials;
                var copy = (Material[])mats.Clone();
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name : "null";
                    string key = mode == "material" ? mn : mode == "slot" ? r.name + " | " + mn + " #" + i : r.name;
                    if (!keys.TryGetValue(key, out var flat))
                    {
                        var c = DiagKeyColor(keys.Count);
                        flat = new Material(sh) { hideFlags = HideFlags.DontSave, name = "diag " + key };
                        flat.SetColor("_BaseColor", (Color)c);
                        if (diagMode >= 0f) flat.SetFloat("_Mode", diagMode);
                        keys[key] = flat;
                        s_DiagFlat.Add(flat);
                        legend.AppendLine($"{c.r},{c.g},{c.b}\t{key}");
                    }
                    mats[i] = flat;
                }
                s_DiagMatRestore.Add((r, copy));
                r.sharedMaterials = mats;
            }
            s_DiagCam = cam.GetUniversalAdditionalCameraData();
            s_DiagCamPost = s_DiagCam.renderPostProcessing;
            s_DiagCam.renderPostProcessing = false;
            s_DiagFog = RenderSettings.fog; s_DiagFogSaved = true; RenderSettings.fog = false;
            if (!string.IsNullOrEmpty(s_DiagLegendPath)) File.WriteAllText(s_DiagLegendPath, legend.ToString());
            Debug.Log($"[QA] diag colorby {mode}: {keys.Count} keys on {s_DiagMatRestore.Count} renderers -> {s_DiagLegendPath}");
        }

        static void ApplyDiagGlobals(Camera cam = null)
        {
            string spec = System.Environment.GetEnvironmentVariable("KAMION_QA_DIAG");
            if (string.IsNullOrEmpty(spec)) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var kv in spec.Split(';'))
            {
                if (kv.StartsWith("colorby:"))
                {
                    if (cam != null) ApplyDiagColorBy(cam, kv.Substring(8).Trim());
                    continue;
                }
                if (kv == "noshadows")
                {
                    // directional lights render without shadows (restored after the render)
                    foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional && l.shadows != LightShadows.None)
                        {
                            var prev = l.shadows; var light = l;
                            s_DiagLightRestore.Add(() => light.shadows = prev);
                            l.shadows = LightShadows.None;
                        }
                    Debug.Log($"[QA] diag noshadows on {s_DiagLightRestore.Count} lights");
                    continue;
                }
                if (kv.StartsWith("mat:"))
                {
                    // "mat:_RegionOriginEN=0,0,0,0" / "mat:_GroundTint=0": a material float / vector on every renderer slot
                    // that has the property (runtime copies, DontSave, restored after the render like colorby)
                    int e = kv.IndexOf('=');
                    string prop = kv.Substring(4, e - 4).Trim();
                    var vs = kv.Substring(e + 1).Split(',');
                    int n = 0;
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var mats = r.sharedMaterials;
                        bool any = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            if (mats[mi] == null || !mats[mi].HasProperty(prop)) continue;
                            var g = new Material(mats[mi]) { hideFlags = HideFlags.DontSave };
                            if (vs.Length == 4) g.SetVector(prop, new Vector4(float.Parse(vs[0], inv), float.Parse(vs[1], inv), float.Parse(vs[2], inv), float.Parse(vs[3], inv)));
                            else g.SetFloat(prop, float.Parse(vs[0], inv));
                            s_DiagFlat.Add(g);
                            mats[mi] = g; any = true; n++;
                        }
                        if (any) { s_DiagMatRestore.Add((r, r.sharedMaterials)); r.sharedMaterials = mats; }
                    }
                    Debug.Log($"[QA] diag material {prop} = {kv.Substring(e + 1)} on {n} slots");
                    continue;
                }
                if (kv.StartsWith("preset."))
                {
                    // "preset.clearSkySaturation=1": a float field of the active LightingPreset (EnvironmentLighting pushes
                    // the sky globals from the preset before every frame, so a shader global alone would be overwritten).
                    // The previous value is restored by RestoreDiagPreset after the render; the asset is never saved.
                    int e = kv.IndexOf('=');
                    var env = Game.Rendering.EnvironmentLighting.Instance;
                    var p = env != null ? env.Active : null;
                    var f = p != null ? p.GetType().GetField(kv.Substring(7, e - 7)) : null;
                    if (f == null || f.FieldType != typeof(float)) { Debug.LogWarning($"[QA] diag {kv}: no such float field"); continue; }
                    s_DiagPresetRestore.Add((p, f, (float)f.GetValue(p)));
                    f.SetValue(p, float.Parse(kv.Substring(e + 1), inv));
                    Debug.Log($"[QA] diag preset {p.name}.{f.Name} = {kv.Substring(e + 1)}");
                    continue;
                }
                if (kv.StartsWith("kwoff:"))
                {
                    // "kwoff:_ROADWEAR": that material keyword off on every renderer (runtime copies, DontSave)
                    string kw = kv.Substring(6).Trim();
                    int n = 0;
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        var mats = r.sharedMaterials;
                        bool any = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            if (mats[mi] == null || !mats[mi].IsKeywordEnabled(kw)) continue;
                            var g = new Material(mats[mi]) { hideFlags = HideFlags.DontSave };
                            g.DisableKeyword(kw);
                            mats[mi] = g; any = true; n++;
                        }
                        if (any) r.sharedMaterials = mats;
                    }
                    Debug.Log($"[QA] diag keyword {kw} off on {n} material slots");
                    continue;
                }
                int eq = kv.IndexOf('=');
                if (eq <= 0 || !kv.StartsWith("_")) continue;
                string name = kv.Substring(0, eq).Trim();
                var parts = kv.Substring(eq + 1).Split(',');
                if (parts.Length == 4)
                    Shader.SetGlobalVector(name, new Vector4(float.Parse(parts[0], inv), float.Parse(parts[1], inv), float.Parse(parts[2], inv), float.Parse(parts[3], inv)));
                else
                    Shader.SetGlobalFloat(name, float.Parse(parts[0], inv));
                Debug.Log($"[QA] diag global {name} = {kv.Substring(eq + 1)}");
            }
        }

        static Color32[] RenderToPixels(Camera cam, int width, int height, out int count, Action beforeRender = null, int msaa = 1, float scale = 1f)
        {
            int sw = Mathf.Max(16, Mathf.RoundToInt(width * scale)), sh = Mathf.Max(16, Mathf.RoundToInt(height * scale));
            // ADR 0299: URP takes the intermediate colour format of a camera with a target texture from that texture, so an
            // ARGB32 target rendered every HDR tier through an 8-bit sRGB scene buffer - a QA-only quantisation the player
            // (screen target, R11G11B10 intermediate) does not have: 1-level plateaus in the night sky that no dither could
            // break (smoothed steps 0.9 LSB). HDR cameras render into a half-float target; the 8-bit readback then quantises
            // the post output with URP's dither, as the backbuffer does. -qaLdrTarget 1 restores the old capture (A/B).
            bool hdrTarget = cam.allowHDR && EditorTools.Arg("-qaLdrTarget", "0") != "1";
            var src = hdrTarget
                ? new RenderTexture(sw, sh, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { antiAliasing = msaa }
                : new RenderTexture(sw, sh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = msaa };
            var prev = cam.targetTexture;
            cam.targetTexture = src;
            beforeRender?.Invoke();
            cam.Render();
            var rt = src;
            if (sw != width || sh != height || msaa > 1 || hdrTarget)
            {
                rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1, filterMode = FilterMode.Bilinear };
                src.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, rt);
            }
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            cam.targetTexture = prev;
            var px = tex.GetPixels32();
            count = px.Length;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            if (src != rt) { src.Release(); UnityEngine.Object.DestroyImmediate(src); }
            return px;
        }
    }
}
