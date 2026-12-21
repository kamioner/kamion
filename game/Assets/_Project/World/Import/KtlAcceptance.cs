using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Game.Rendering;
using Game.World.Streaming;
using TileLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.World.Import
{
    // Batch-only EditMode acceptance. Exercise the actual private streaming stages
    // without an Update loop or adding test entry points to the player.
    public static class KtlAcceptance
    {
        const string Id = "podlaskie-055-095";
        const string Dir = "../artifacts/codex-ktl-odbior-unity-s25/";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static void Check(bool ok, string step)
        {
            if (!ok) throw new InvalidOperationException(step);
            File.AppendAllText(Dir + "activation.txt", "PASS " + step + Environment.NewLine);
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.WriteAllText(Dir + "activation.txt", Id + Environment.NewLine);
            var factory = WorldStreamer.KtlRootFactory;
            var oldDir = WorldStreamer.KtlRootOverride;
            var oldFlag = WorldStreamer.KtlOverride;
            try
            {
                WorldStreamer.KtlRootOverride = Dir;
                Check(!WorldStreamer.KtlTileAvailable(Id), "default scenes");
                WorldStreamer.KtlOverride = true;
                Check(factory != null && WorldStreamer.KtlTileAvailable(Id), "registered editor factory");
                var watch = System.Diagnostics.Stopwatch.StartNew();
                byte[] data = KtlReader.ReadTile(Dir + Id + ".ktl", WorldStreamer.KtlExpectedLibrarySha256, CancellationToken.None);
                watch.Stop();
                var tile = new KtlReader.Tile(data, 2, 1, WorldStreamer.KtlExpectedLibrarySha256);
                File.WriteAllText(Dir + "read.csv", "tile,bytes,raw_bytes,read_validate_ms\n" +
                    FormattableString.Invariant($"{Id},{data.Length},{tile.Info.RawBytes},{watch.Elapsed.TotalMilliseconds:F3}\n"));
                File.WriteAllText(Dir + "audit.txt", $"KTL2 grid={tile.Info.GridId} CRC32 library SHA256 LZ4 PASS\n");
                for (int i = 0; i < tile.Info.SectionCount; i++)
                    File.AppendAllText(Dir + "audit.txt", $"section={tile[i].Type} records={tile[i].Count} raw={tile[i].RawBytes}\n");

                double x = tile.Info.EastCm / 100d, y = tile.Info.NorthCm / 100d;
                var start = new GameObject("start").AddComponent<WorldRegionRoot>();
                start.anchorX = x;
                start.anchorY = y;
                start.regionId = "west";
                var ws = new GameObject("stream").AddComponent<WorldStreamer>();
                void Call(string method, params object[] args) =>
                    typeof(WorldStreamer).GetMethod(method, Private).Invoke(ws, args);
                Call("OnEnable");
                ws.vehicle = start.transform;
                ws.contentTier = "High";
                ws.Init(new TileGraph(new TileGraphData { tiles = new[] {
                    new TileData { id = "west", xmin = x-2048, xmax = x, ymin = y, ymax = y+2048,
                        anchorX = x, anchorY = y, neighbors = new[] { new NeighborData { id = Id, side = "E" } } },
                    new TileData { id = Id, xmin = x, xmax = x+2048, ymin = y, ymax = y+2048,
                        anchorX = x+1024, anchorY = y+1024, neighbors = new[] { new NeighborData { id = "west", side = "W" } } }
                }}), 0, start);
                var t = ((Array)typeof(WorldStreamer).GetField("m_Tiles", Private).GetValue(ws)).GetValue(1);
                Task<byte[]> Load()
                {
                    ws.Policy.SetState(1, TileState.Loading);
                    Call("BeginLoad", t);
                    return (Task<byte[]>)t.GetType().GetField("ktlRead").GetValue(t);
                }
                void Unload()
                {
                    ws.Policy.SetState(1, TileState.Unloading);
                    Call("BeginUnload", t);
                }
                var pending = Load();
                Unload();
                try { pending.GetAwaiter().GetResult(); } catch (OperationCanceledException) { }
                Call("ProgressKtlLoads");
                Check(ws.StateOf(Id) == TileState.Unloaded && ws.FrameOf(1) == null &&
                    !Object.FindAnyObjectByType<KtlTerrain>(FindObjectsInactive.Include), "cancel before publication");

                GameObject retired = null;
                WorldStreamer.KtlRootFactory = (id, bytes) =>
                {
                    retired = factory(id, bytes);
                    Unload();
                    return retired;
                };
                Load().GetAwaiter().GetResult();
                Call("ProgressKtlLoads");
                Check(!ReferenceEquals(retired, null) && !retired && ws.StateOf(Id) == TileState.Unloaded,
                    "cancel during factory callback");
                WorldStreamer.KtlRootFactory = factory;

                SetupCamera(out var camera, out var env);
                var direct = factory(Id, data);
                direct.transform.position = new Vector3(1024, 0, 1024);
                direct.SetActive(true);
                Capture(camera, env, "before");
                Object.DestroyImmediate(direct);
                Load().GetAwaiter().GetResult();
                watch.Restart();
                Call("ProgressKtlLoads");
                watch.Stop();
                File.AppendAllText(Dir + "audit.txt", FormattableString.Invariant($"publish_ms={watch.Elapsed.TotalMilliseconds:F3}\n"));
                Check(ws.StateOf(Id) == TileState.Activating && ws.FrameOf(1) == null, "Activating");
                Call("ProgressActivation");
                Transform frame = ws.FrameOf(1);
                Check(frame && frame.gameObject.activeInHierarchy, "Ready");
                var mesh = frame.GetComponent<MeshFilter>().sharedMesh;
                var material = frame.GetComponent<MeshRenderer>().sharedMaterial;
                var collider = frame.GetComponent<MeshCollider>();
                Check(collider.sharedMesh == mesh && collider.Raycast(
                    new Ray(mesh.bounds.center + frame.position + Vector3.up * mesh.bounds.size.y, Vector3.down),
                    out _, mesh.bounds.size.y * 2), "shared mesh and center raycast");
                File.AppendAllText(Dir + "audit.txt", $"vertices={mesh.vertexCount} triangles={mesh.GetIndexCount(0)/3}\n");
                Capture(camera, env, "after");
                Unload();
                Check(ws.StateOf(Id) == TileState.Unloaded && !frame, "unload");
                Check(!mesh && !material, "free native objects");
                GameObject bad = null;
                var empty = new Mesh();
                bool emptyAssigned = false;
                WorldStreamer.KtlRootFactory = (id, bytes) =>
                {
                    bad = factory(id, bytes);
                    var broken = bad.GetComponent<MeshCollider>();
                    broken.sharedMesh = empty;
                    emptyAssigned = broken.sharedMesh == empty;
                    return bad;
                };
                Load().GetAwaiter().GetResult();
                Call("ProgressKtlLoads");
                Object.DestroyImmediate(empty);
                Check(emptyAssigned && !ReferenceEquals(bad, null) && !bad && ws.StateOf(Id) == TileState.Unloaded &&
                    !ws.FrameOf(1), "reject empty collider and destroy incomplete root");
                Call("OnDisable");
                Object.DestroyImmediate(ws.gameObject);
            }
            finally
            {
                WorldStreamer.KtlRootFactory = factory;
                WorldStreamer.KtlOverride = oldFlag;
                WorldStreamer.KtlRootOverride = oldDir;
            }
        }

        static void SetupCamera(out Camera camera, out EnvironmentLighting env)
        {
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "High"));
            Check(QualitySettings.names[QualitySettings.GetQualityLevel()] == "High", "High quality");
            env = new GameObject("weather").AddComponent<EnvironmentLighting>();
            env.sun = new GameObject("sun").AddComponent<Light>();
            env.sun.type = LightType.Directional;
            const string path = "Assets/_Project/Rendering/Settings/Lighting/LP_";
            env.presets = new[] { AssetDatabase.LoadAssetAtPath<LightingPreset>(path+"Clear.asset"),
                AssetDatabase.LoadAssetAtPath<LightingPreset>(path+"Overcast.asset") };
            camera = new GameObject("QA").AddComponent<Camera>();
            camera.transform.position = new Vector3(1024, 160, 500);
            camera.transform.LookAt(new Vector3(1024, 110, 690));
            camera.farClipPlane = 3000;
        }

        static void Capture(Camera camera, EnvironmentLighting env, string phase)
        {
            foreach (string weather in new[] { "clear", "overcast" })
            {
                if (!env.SetPreset(weather)) throw new InvalidOperationException(weather);
                env.Apply();
                var rt = RenderTexture.GetTemporary(960, 540, 24);
                var old = RenderTexture.active;
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                File.WriteAllBytes(Dir + phase + "-High-" + weather + ".png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                camera.targetTexture = null;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
