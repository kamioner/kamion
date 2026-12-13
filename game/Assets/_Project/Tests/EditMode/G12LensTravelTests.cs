using System;
using System.IO;
using Game.Rendering;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class G12LensTravelTests
    {
        // WORKING_VALUE fixture: 4 x 2 PILLOW cups, fixed red emitter, perspective travel.
        const int Size = 320, Steps = 24;
        const float Pitch = 3.5f;

        [TestCase("High", "clear")]
        [TestCase("High", "overcast")]
        [TestCase("Low", "clear")]
        [TestCase("Low", "overcast")]
        public void ReturnMatchesRepeatNoise(string tier, string weather)
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int quality = QualitySettings.GetQualityLevel();
            var active = RenderTexture.active;
            var preset = weather == "clear" ? LightingPreset.CreateClear() : LightingPreset.CreateOvercast();
            var sky = preset.CreateModel();
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var mesh = Object.Instantiate(lamp.GetComponent<MeshFilter>().sharedMesh);
            var mat = new Material(Shader.Find("Kamion/Truck Exterior"));
            var state = new Texture2D(LampPhotometry.StateTexels, 1, TextureFormat.RGBAHalf, false, true);
            var cam = new GameObject("Lens camera").AddComponent<Camera>();
            var sun = new GameObject("Sun").AddComponent<Light>();
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var read = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
            var oldProbe = RenderSettings.ambientProbe;
            var mode = RenderSettings.ambientMode;
            try
            {
                int level = Array.IndexOf(QualitySettings.names, tier);
                Assert.That(level, Is.GreaterThanOrEqualTo(0));
                QualitySettings.SetQualityLevel(level, true);
                var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
                float scale = urp.renderScale;
                sun.type = LightType.Directional;
                sun.transform.forward = -sky.SunDirection;
                sun.intensity = sky.SunLightIntensity;
                RenderSettings.ambientMode = AmbientMode.Custom;
                RenderSettings.ambientProbe = sky.AmbientProbe(Color.gray);
                lamp.transform.localScale = new Vector3(.12f, .06f, 1);
                lamp.GetComponent<MeshFilter>().sharedMesh = mesh;
                mesh.uv2 = Array.ConvertAll(mesh.uv, uv => new Vector2(120.02f, 316.02f) + .96f * uv);
                mesh.uv3 = Array.ConvertAll(mesh.uv, _ => new Vector2(LampPhotometry.TailBrake, 1));
                mat.EnableKeyword("_KAMION_TRUCK_LAMPS");
                mat.SetFloat("_Lamps", 1);
                mat.SetFloat("_LensDetail", 1);
                state.SetPixel(LampPhotometry.TailBrake, 0, new Color(1, .02f, .01f, 1));
                state.Apply();
                mat.SetTexture("_TruckLightState", state);
                mat.SetFloat("_TruckLightNitsScale", 12000);
                mat.SetFloat("_KamionExposure", sky.Exposure);
                lamp.GetComponent<Renderer>().sharedMaterial = mat;
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = .01f;
                cam.fieldOfView = 60;
                cam.targetTexture = rt;
                string dir = Path.Combine(Application.dataPath, "../../artifacts/codex-g12-klosze-s25");
                Directory.CreateDirectory(dir);
                string prefix = Path.Combine(dir, tier + "-" + weather);
                using var log = new StreamWriter(prefix + ".csv");
                log.WriteLine("pass,step,z_m,pitch_over_fw,mean_linear_Y,max_rgb_delta,gpu_counter");
                var reference = new Color32[Steps + 1][];
                var noise = new int[Steps + 1];
                var timings = new FrameTiming[1];
                float previous = 0, jump = 0;
                int excess = 0;
                for (int pass = 0; pass < 3; pass++)
                for (int j = 0; j <= Steps; j++)
                {
                    int i = pass == 2 ? Steps - j : j;
                    float period = 4.5f - 3f * i / Steps;
                    // KamionLampLens uses length(fwidth(p)), so a frontal pixel spans sqrt(2) axis steps.
                    float pixelsPerMm = period * Mathf.Sqrt(2f) / (Pitch * scale);
                    float z = Size / (2000 * pixelsPerMm * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2));
                    lamp.transform.position = Vector3.forward * z;
                    if (j == 0) cam.Render();
                    FrameTimingManager.CaptureFrameTimings();
                    cam.Render();
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                    bool gpu = FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0;
                    var pixels = read.GetPixels32();
                    if (pass == 0) reference[i] = pixels;
                    int delta = 0;
                    double sum = 0;
                    // Central 90 x 30 mm excludes the gasket.
                    int w = Mathf.RoundToInt(45 * pixelsPerMm), h = Mathf.RoundToInt(15 * pixelsPerMm);
                    for (int k = 0; k < pixels.Length; k++)
                    {
                        Color32 p = pixels[k], b = reference[i][k];
                        delta = Math.Max(delta, Math.Max(Math.Abs(p.r - b.r),
                            Math.Max(Math.Abs(p.g - b.g), Math.Abs(p.b - b.b))));
                        if (Math.Abs(k % Size + .5f - Size / 2) < w && Math.Abs(k / Size + .5f - Size / 2) < h)
                            sum += .2126 * p.r + .7152 * p.g + .0722 * p.b;
                    }
                    float y = (float)(sum / (4 * w * h * 255));
                    Assert.That(y, Is.InRange(float.Epsilon, .99999f));
                    if (pass == 1) noise[i] = delta;
                    if (pass == 2) excess = Math.Max(excess, delta - noise[i]);
                    if (j > 0 && pass != 1) jump = Mathf.Max(jump, Mathf.Abs(y - previous));
                    previous = y;
                    string status = gpu ? "available" : "UNVERIFIED";
                    log.WriteLine(FormattableString.Invariant($"{pass},{i},{z:R},{period:R},{y:R},{delta},{status}"));
                    if (pass != 1 && i % 12 == 0)
                        File.WriteAllBytes($"{prefix}-{pass}-{i}.png", read.EncodeToPNG());
                }
                TestContext.WriteLine($"scale={scale} maxJump={jump} excess={excess}");
                Assert.That(jump, Is.Positive);
                Assert.That(excess, Is.Zero, "Return exceeded same-position repeat noise in RGB8");
            }
            finally
            {
                RenderTexture.active = active;
                cam.targetTexture = null;
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientProbe = oldProbe;
                foreach (var obj in new Object[] { lamp, cam.gameObject, sun.gameObject, mesh, mat, state, rt, read, preset })
                    Object.DestroyImmediate(obj);
                QualitySettings.SetQualityLevel(quality, true);
            }
        }
    }
}
