using System.IO;
using System.Linq;
using Game.Editor.Build;
using Game.Editor.Setup;
using Game.Rendering;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Json = Game.Editor.Setup.TruckAssetBuilder.Json;

namespace Game.Tests.EditMode
{
    // Graybox has only L/R. Re-aim its cameras using the same convex optics as TruckAssetBuilder.
    // Diagnostic sampling of MirrorFieldOfVisionTests rectangles, not certification of the art cab.
    public class G12MirrorOcclusionTests
    {
        const string Prefab = "Assets/_Project/Vehicle/Runtime/Prefabs/Tractor4x2_Graybox.prefab";
        const float Side = 1.275f; // WORKING_VALUE, shared field convention
        const int Glass = 30, Cab = 29, Target = 28, Screen = 27; // temporary scene only
        const int Height = 512; // WORKING_VALUE diagnostic resolution

        static Vector3 Vector(object value)
        {
            var a = Json.Arr(value);
            return new Vector3((float)Json.Num(a[0]), (float)Json.Num(a[1]), (float)Json.Num(a[2]));
        }

        [TestCase(4, "WideL")]
        [TestCase(4, "WideR")]
        [TestCase(5, "Kerb")]
        [TestCase(6, "Front")]
        public void Measure(int kind, string mirror)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            Assert.IsNotNull(prefab);
            string role = "MIRROR_" + mirror;
            var manifest = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(EditorTools.RepoRoot,
                "art-source/truck/exterior/export/truck_exterior_manifest.json"))));
            var lod = Json.Obj(Json.Obj(manifest["lods"])["LOD0"]);
            var eye = Vector(Json.Obj(Json.Obj(lod["empties"])["EYE_POINT"])["position_unity_vehicle"]);
            var o = Json.Obj(lod["objects"]).Values.Select(Json.Obj).Single(x => Json.Str(x["role"]) == role);
            var q = Vector(o["pivot_unity_vehicle"]);
            var normal = Vector(o["normal_unity_vehicle"]).normalized;
            var up = Vector(Json.Obj(o["axes_unity_vehicle"])["Y"]).normalized;
            var size = Json.Arr(o["size_m"]);
            float w = (float)Json.Num(size[0]), h = (float)Json.Num(size[1]);
            var turn = TruckAssetBuilder.MirrorAdjustment(role, eye, q, normal, Quaternion.identity, out _, out bool clamped);
            Assert.IsFalse(clamped);
            var view = MirrorOptics.Build(eye, q, turn * normal, turn * up, w, h, TruckAssetBuilder.MirrorRadius(role));

            int quality = QualitySettings.GetQualityLevel();
            var active = SceneManager.GetActiveScene();
            var previous = RenderTexture.active;
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            // Batch EditMode starts with an untitled scene that prevents additive loading.
            bool single = string.IsNullOrEmpty(active.path);
            if (single)
            {
                Assert.AreEqual(1, SceneManager.sceneCount);
                Assert.IsFalse(active.isDirty, "Refusing to replace unsaved changes");
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                single ? NewSceneMode.Single : NewSceneMode.Additive);
            Material marker = null, black = null;
            Texture2D pixels = null;
            RenderTexture rt = null;
            try
            {
                SceneManager.SetActiveScene(scene);
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, "High"));
                Assert.AreEqual("High", QualitySettings.names[QualitySettings.GetQualityLevel()]);
                var truck = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                string side = mirror == "WideL" ? "L" : "R";
                var cam = truck.GetComponentsInChildren<Camera>(true).SingleOrDefault(c => c.name == "Mirror_" + side + "Camera");
                Assert.IsNotNull(cam, "Missing reflection camera " + side);
                var pivot = truck.GetComponentsInChildren<Transform>().Single(t => t.name == "CabPivot");
                // All prefab parts share layer 8. Separate glass on the instance before culling.
                foreach (var r in pivot.GetComponentsInChildren<Renderer>())
                    r.gameObject.layer = r.name == "Mirror_LGlass" || r.name == "Mirror_RGlass" ? Glass : Cab;
                Assert.AreEqual(2, pivot.GetComponentsInChildren<Renderer>().Count(r => r.gameObject.layer == Glass));
                cam.transform.SetPositionAndRotation(view.position, Quaternion.LookRotation(view.forward, view.up));
                RenderTextureMirror.ConfigureCheapCamera(cam, 2 * view.HalfVDeg,
                    MirrorOptics.NearClipFor(kind, view.distance), VehicleCameraBudget.MirrorFarClip);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                int width = Mathf.RoundToInt(Height * w / h);
                rt = RenderTexture.GetTemporary(width, Height, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.aspect = view.tanHalfH / view.tanHalfV;
                pixels = new Texture2D(width, Height, TextureFormat.RGB24, false);
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                Assert.IsNotNull(shader);
                marker = new Material(shader) { color = Color.green };
                black = new Material(shader) { color = Color.black };

                void Field(float x0, float x1, float z0, float z1)
                {
                    var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    plane.layer = Target;
                    plane.transform.SetPositionAndRotation(new Vector3((x0+x1)/2, 0, (z0+z1)/2), Quaternion.Euler(90, 0, 0));
                    plane.transform.localScale = new Vector3(Mathf.Abs(x1-x0), Mathf.Abs(z1-z0), 1);
                    plane.GetComponent<Renderer>().sharedMaterial = marker;
                }

                float front = new TractorDimensions().FrontFaceZ;
                if (kind == 4)
                {
                    int s = side == "L" ? -1 : 1;
                    Field(s * Side, s * (Side + 15), eye.z - 25, eye.z - 10);
                    Field(s * Side, s * (Side + 4.5f), eye.z - 10, eye.z - 1.5f);
                }
                else if (kind == 5) Field(Side, Side + 2, eye.z - 1.75f, Mathf.Min(front, eye.z + 1));
                else Field(-Side, Side + 2, front, front + 2);

                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screen.layer = Screen;
                screen.GetComponent<Renderer>().sharedMaterial = black;
                float depth = cam.nearClipPlane + 0.01f; // WORKING_VALUE
                screen.transform.SetPositionAndRotation(view.position + depth * view.forward, cam.transform.rotation);
                screen.transform.localScale = new Vector3(3 * depth * view.tanHalfH, 3 * depth * view.tanHalfV, 1);

                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                var env = new GameObject("Lighting").AddComponent<EnvironmentLighting>();
                env.sun = sun;
                foreach (string weather in new[] { "Clear", "Overcast" })
                {
                    var preset = AssetDatabase.LoadAssetAtPath<LightingPreset>(
                        "Assets/_Project/Rendering/Settings/Lighting/LP_" + weather + ".asset");
                    Assert.IsNotNull(preset);
                    env.presets = new[] { preset };
                    Assert.IsTrue(env.SetPreset(weather));
                    env.Apply();
                    string dir = Path.Combine(System.Environment.GetEnvironmentVariable("G12_MIRROR_OUTPUT")
                        ?? Path.Combine(EditorTools.RepoRoot, "artifacts/codex-g12-lustra-s25"), "High-" + weather, mirror);
                    Directory.CreateDirectory(dir);
                    bool[] Capture(string name, int extra)
                    {
                        cam.cullingMask = (1 << Target) | extra;
                        cam.Render();
                        RenderTexture.active = rt;
                        pixels.ReadPixels(new Rect(0, 0, width, Height), 0, 0);
                        pixels.Apply();
                        File.WriteAllBytes(Path.Combine(dir, name + ".png"), pixels.EncodeToPNG());
                        // WORKING_VALUE green dominance tolerates fog on unlit markers.
                        return pixels.GetPixels32().Select(p => p.g > p.r + 64 && p.g > p.b + 64).ToArray();
                    }

                    var control = Capture("before", 0);
                    int total = control.Count(b => b);
                    Assert.Greater(total, 0, "Empty control " + dir);
                    var blocked = Capture("full", 1 << Screen);
                    Assert.IsFalse(blocked.Any(b => b), "Full screen leaked " + dir);
                    var cab = Capture("after", 1 << Cab);
                    var mask = new Color32[control.Length];
                    int visible = 0;
                    for (int i = 0; i < mask.Length; i++)
                    {
                        if (!control[i]) continue;
                        if (cab[i]) visible++;
                        mask[i] = cab[i] ? Color.green : Color.red;
                    }
                    pixels.SetPixels32(mask);
                    pixels.Apply();
                    File.WriteAllBytes(Path.Combine(dir, "mask.png"), pixels.EncodeToPNG());
                    string line = $"{kind},{mirror},{weather},{total},{visible},{total-visible}";
                    File.WriteAllText(Path.Combine(dir, "pixels.csv"), "class,mirror,weather,control,visible,occluded\n" + line + "\n");
                    TestContext.WriteLine(line);
                }
            }
            finally
            {
                RenderTexture.active = previous;
if (single) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                {
                    SceneManager.SetActiveScene(active);
                    EditorSceneManager.CloseScene(scene, true);
                }
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(marker);
                Object.DestroyImmediate(black);
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                QualitySettings.SetQualityLevel(quality);
            }
        }
    }
}
