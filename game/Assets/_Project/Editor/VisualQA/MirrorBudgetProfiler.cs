using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.Editor.Build;
using Game.Rendering;
using Game.Vehicle.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.VisualQA
{
    /// <summary>
    /// Editor A/B of the mirror refresh policy (ADR 0046 addendum): opens the world scene with the TRAKT truck, applies the
    /// tier, and runs N simulated frames per policy with cab-frustum visibility: MirrorRefreshSchedule picks the mirrors,
    /// the picked real mirror cameras render (RenderNow), then the cab-driver control camera renders at the phone size.
    /// Every frame is GPU-synchronised (1-pixel readback). Prints MIRRORBUDGET lines and writes
    /// artifacts/perf/mirrorbudget-&lt;tier&gt;-&lt;ts&gt;.tsv. Desktop editor: ratios only, phone ms UNVERIFIED.
    ///   Unity.exe -batchmode -projectPath game -executeMethod Game.Editor.VisualQA.MirrorBudgetProfiler.Run
    ///     [-mbScene WorldC_High] [-mbTier High] [-mbFrames 240] [-mbFps 30] [-mbWeather overcast] [-mbWidth 3120 -mbHeight 1440]
    /// </summary>
    public static class MirrorBudgetProfiler
    {
        public static void Run()
        {
            int exit = 1;
            try
            {
                exit = Profile(EditorTools.Arg("-mbScene", "WorldC_High"), EditorTools.Arg("-mbTier", "High"),
                    int.Parse(EditorTools.Arg("-mbFrames", "240")), int.Parse(EditorTools.Arg("-mbWidth", "3120")),
                    int.Parse(EditorTools.Arg("-mbHeight", "1440"))) ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            Debug.Log("MIRRORBUDGET_RESULT: " + (exit == 0 ? "OK" : "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        static bool Profile(string sceneName, string tierName, int frames, int w, int h)
        {
            int fps = int.Parse(EditorTools.Arg("-mbFps", "30"));
            if (fps <= 0 || frames < 3) throw new ArgumentException("Expected positive fps and at least three frames");
            string weather = EditorTools.Arg("-mbWeather", "overcast");
            if (weather != "clear" && weather != "overcast") throw new ArgumentException("Invalid weather");
            string scenePath = AssetDatabase.FindAssets("t:Scene " + sceneName).Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
            if (scenePath == null) throw new FileNotFoundException(sceneName);
            QualityTiers.Apply(tierName);
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var env = UnityEngine.Object.FindAnyObjectByType<EnvironmentLighting>();
            if (env != null) { env.SetPreset(weather); env.Apply(); }
            var mirrors = UnityEngine.Object.FindObjectsByType<RenderTextureMirror>(FindObjectsSortMode.None).OrderBy(m => m.phase).ToArray();
            if (mirrors.Length == 0) { Debug.LogError("MIRRORBUDGET no mirrors"); return false; }
            var qa = UnityEngine.Object.FindObjectsByType<ControlCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(c => c.id == "cab-driver");
            if (qa == null) { Debug.LogError("MIRRORBUDGET no cab-driver camera"); return false; }
            var body = UnityEngine.Object.FindAnyObjectByType<TrailerBody>();
            if (body == null) throw new InvalidOperationException("MIRRORBUDGET no trailer");
            var trailer = body.transform;
            qa.gameObject.SetActive(true);
            var cam = qa.GetComponent<Camera>();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
            var previousTarget = cam.targetTexture;
            cam.targetTexture = rt;
            var one = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            void Sync() { RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); one.Apply(); RenderTexture.active = null; }



            var straight = trailer.rotation;
            var gaze = cam.transform.rotation;
            float oldAngle = RenderTextureMirror.TrailerArticulationLeftDeg;
            var cameras = mirrors.Select(m => m.GetComponent<Camera>()).ToArray();
            var counts = new int[mirrors.Length];
            void Count(UnityEngine.Rendering.ScriptableRenderContext context, Camera rendered)
            {
                int i = Array.IndexOf(cameras, rendered);
                if (i >= 0) counts[i]++;
            }

            var sb = new StringBuilder();
            var trace = new StringBuilder();
            double budget = 1000d / fps;
            int level = VehicleCameraBudget.Level;
            bool due = VehicleCameraBudget.DueScheduleWith(false);
            bool fill = VehicleCameraBudget.FillSpare(level, false, false);
            int slots = VehicleCameraBudget.MainMirrorSlots;
            bool valid = true;
            sb.AppendLine($"# tier={tierName} scene={sceneName} weather={weather} {w}x{h} msaa={rt.antiAliasing} frames={frames} fps={fps} budget_ms={budget:F4} due={due} gpu={SystemInfo.graphicsDeviceName} editor unpaced, phone UNVERIFIED");
            sb.AppendLine("# WORKING_VALUE left articulation 0..35..0 deg, gaze 0..-45..0 deg, physical glass frustum only, no HUD or occlusion");
            sb.Append("run\tcap\trenders_per_frame\tcap_violations\tmirror_ms_p50\tmirror_ms_p95\tframe_ms_p50\tframe_ms_p95\tframe_ms_p99\tframes_over_budget\tII_max_frames\tIV_max_frames\tII_max_nominal_ms\tIV_max_nominal_ms");
            foreach (var m in mirrors) sb.Append($"\tc{m.Class}_p{m.phase}_max_frames");
            sb.AppendLine();
            trace.Append("run\tcap\tframe\tturn_deg\trenders\tover_cap\tframe_ms\tover_budget\tselected");
            foreach (var m in mirrors)
                trace.Append($"\tc{m.Class}_p{m.phase}_visible\tc{m.Class}_p{m.phase}_renders\tc{m.Class}_p{m.phase}_gap_frames");
            trace.AppendLine();
            var planes = new Plane[6];
            var mirrorMs = new double[frames];
            var frameMs = new double[frames];
            var sw = new System.Diagnostics.Stopwatch();

            try
            {
                for (int run = 1; run <= 4; run++)
                {
                    // Reset stale textures from the previous run outside the measured frames.
                    trailer.rotation = straight;
                    cam.transform.rotation = gaze;
                    RenderTextureMirror.TrailerArticulationLeftDeg = 0;
                    foreach (var m in mirrors) m.RenderNow();
                    cam.Render(); Sync();
                    int cap = run % 2 == 1 ? 3 : 2;
                    var entries = mirrors.Select(m => new MirrorRefreshSchedule.Entry {
                        phase = m.phase, main = m.main, weight = m.weight, fill = m.Class <= 4,
                        interval = VehicleCameraBudget.MirrorIntervalFor(level, m.Class, false, false)
                    }).ToArray();
                    var gaps = mirrors.Select(m => new Gap()).ToArray();
                    int total = 0, violations = 0;
                    UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
                    for (int f = 0; f < frames; f++)
                    {
                        // TrailerBody origin is below the kingpin. Replay absolute poses, independent of render time.
                        float bend = Mathf.Sin(Mathf.PI * f / (frames - 1));
                        float angle = 35f * bend;
                        trailer.rotation = straight * Quaternion.Euler(0, angle, 0);
                        RenderTextureMirror.TrailerArticulationLeftDeg = angle;
                        cam.transform.rotation = gaze * Quaternion.Euler(0, -45f * bend, 0);
                        GeometryUtility.CalculateFrustumPlanes(cam, planes);
                        Array.Clear(counts, 0, counts.Length);
                        for (int i = 0; i < mirrors.Length; i++)
                        {
                            var g = mirrors[i].glass;
                            entries[i].candidate = g != null && g.enabled && !g.forceRenderingOff && g.gameObject.activeInHierarchy
                                && (cam.cullingMask & (1 << g.gameObject.layer)) != 0 && GeometryUtility.TestPlanesAABB(planes, g.bounds);
                        }
                        sw.Restart();
                        int selected = due ? MirrorRefreshSchedule.StepDue(entries, entries.Length, cap, fill)
                            : MirrorRefreshSchedule.Step(entries, entries.Length, cap, slots);
                        RenderTexture target = null;
                        for (int i = 0; i < mirrors.Length; i++)
                        {
                            if (!entries[i].selected) continue;
                            mirrors[i].RenderNow();
                            target = mirrors[i].Texture;
                        }
                        if (target != null) { RenderTexture.active = target; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); one.Apply(); RenderTexture.active = null; }
                        mirrorMs[f] = sw.Elapsed.TotalMilliseconds;
                        cam.Render(); Sync();
                        frameMs[f] = sw.Elapsed.TotalMilliseconds;
                        int renders = counts.Sum();
                        total += renders;
                        if (renders > cap) violations++;
                        trace.Append($"{run}\t{cap}\t{f}\t{angle:F3}\t{renders}\t{renders > cap}\t{frameMs[f]:F4}\t{frameMs[f] > budget}\t{selected}");
                        for (int i = 0; i < mirrors.Length; i++)
                        {
                            if (counts[i] != (entries[i].selected ? 1 : 0)) valid = false;
                            bool visible = entries[i].candidate;
                            int gap = gaps[i].Observe(f, visible, counts[i] > 0);
                            trace.Append($"\t{visible}\t{counts[i]}\t{Frames(gap)}");
                        }
                        trace.AppendLine();
                    }
                    UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
                    int MaxGap(int cls) => gaps.Where((g, i) => mirrors[i].Class == cls).Select(g => g.Max).DefaultIfEmpty().Max();
                    int ii = MaxGap(2), iv = MaxGap(4);
                    valid &= violations == 0 && ii > 0 && iv > 0;
                    string Nominal(int n) => n > 0 ? (n * budget).ToString("F3") : "NA";
                    string line = $"{run}\t{cap}\t{total / (double)frames:F3}\t{violations}\t{P(mirrorMs, 50):F3}\t{P(mirrorMs, 95):F3}\t{P(frameMs, 50):F3}\t{P(frameMs, 95):F3}\t{P(frameMs, 99):F3}\t{frameMs.Count(t => t > budget)}\t{Frames(ii)}\t{Frames(iv)}\t{Nominal(ii)}\t{Nominal(iv)}";
                    foreach (var gap in gaps) line += "\t" + Frames(gap.Max);
                    sb.AppendLine(line);
                    Debug.Log("MIRRORBUDGET " + line);
                }
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
                trailer.rotation = straight;
                cam.transform.rotation = gaze;
                RenderTextureMirror.TrailerArticulationLeftDeg = oldAngle;
                cam.targetTexture = previousTarget;
                rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(one);
            }
            string outDir = Path.Combine(EditorTools.RepoRoot, "artifacts", "perf");
            Directory.CreateDirectory(outDir);
            string file = Path.Combine(outDir, $"mirrorbudget-{tierName}-{weather}-{DateTime.Now:yyyyMMdd-HHmmss}.tsv");
            File.WriteAllText(file, sb.ToString());
            Debug.Log("MIRRORBUDGET file " + file);
            File.WriteAllText(Path.ChangeExtension(file, ".frames.tsv"), trace.ToString());
            return valid;
        }

        static string Frames(int n) => n > 0 ? n.ToString() : "NA";

        sealed class Gap
        {
            int last = -1;
            public int Max { get; private set; }

            public int Observe(int frame, bool visible, bool rendered)
            {
                if (!visible) last = -1;
                if (!visible || !rendered) return 0;
                int gap = last < 0 ? 0 : frame - last;
                last = frame;
                Max = Math.Max(Max, gap);
                return gap;
            }
        }

        static double P(double[] a, double pct)
        {
            var s = (double[])a.Clone();
            Array.Sort(s);
            int i = Mathf.Clamp(Mathf.CeilToInt((float)(pct / 100.0 * s.Length)) - 1, 0, s.Length - 1);
            return s[i];
        }
    }
}
