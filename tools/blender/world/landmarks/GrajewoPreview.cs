using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Editor.Build;
using Game.Editor.VisualQA;
using Game.Rendering;
using Game.Rendering.Editor;
using Game.World;
using Game.World.Import;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static Game.World.Import.MiniJson;

public static class GrajewoPreview
{
    const string Artifact = "artifacts/codex-hero-grajewo-s25";
    static readonly MethodInfo Factory = typeof(RegionImporter).GetMethod("CreateMaterial", BindingFlags.Static | BindingFlags.NonPublic);
    static readonly MethodInfo Policy = typeof(InstanceImporter).GetMethod("Policy", BindingFlags.Static | BindingFlags.NonPublic);
    static readonly WorldMeshBake.Options Channels = new WorldMeshBake.Options { Uv0 = true, Uv1 = true, Colors = true };

    [Serializable] public sealed class CameraEntry { public string id; public float[] pos, look_at; public float fov_deg; }
    [Serializable] public sealed class InstanceEntry { public string p; public float[] pos; }
    [Serializable] public sealed class Site { public CameraEntry[] cameras; public InstanceEntry[] preview_instances; }

    public static void Run()
    {
        RunSite(Artifact, "Grajewo", "dk65-grajewo-23", new[] { "fence", "paving" });
    }

    public static void RunRevision()
    {
        RunSite(Artifact, "Grajewo", "dk65-grajewo-23", new[] { "fence", "paving" }, new[] { true });
    }

    public static void RunKorycin()
    {
        RunSite("artifacts/codex-hero-korycin-s25", "Korycin", "dk8-korycin-17", new[] { "fence" });
    }

    public static void RunSuprasl()
    {
        RunSite("artifacts/codex-hero-suprasl-s25", "Suprasl", "dw676-suprasl-08", new[] { "after" },
            beforeNodes: new[] { "before" });
    }

    public static void RunGoniadz()
    {
        RunSite("artifacts/codex-hero-goniadz-s25", "Goniadz", "dw670-02", Array.Empty<string>(),
            beforeNodes: new[] { "baseline" }, farClip: 950f);
    }

    public static void RunSuchowola()
    {
        RunSite("artifacts/codex-hero-suchowola-s25", "Suchowola", "dw670-20", Array.Empty<string>(),
            beforeNodes: new[] { "baseline" }, farClip: 3000f, cameras: "suchowola_dk8_forward,suchowola_dk8_right");
        RunSite("artifacts/codex-hero-suchowola-s25", "SuchowolaDetail", "dw670-20", Array.Empty<string>(),
            beforeNodes: new[] { "baseline" }, cameras: "suchowola_church_west,suchowola_arch_south",
            contextNode: "context_detail");
    }

    static void RunSite(string artifact, string siteName, string regionId, string[] afterNodes,
                        bool[] variants = null, string[] beforeNodes = null, float farClip = 500f,
                        string cameras = null, string contextNode = "context")
    {
        string root = EditorTools.RepoRoot;
        string materials = Path.Combine(root, artifact, "preview-materials.json");
        if (!File.Exists(materials))
            materials = Path.Combine(root, "art-source/world/materials/streetscape_materials.json");
        var catalog = Obj(Parse(File.ReadAllText(materials)));
        var site = JsonUtility.FromJson<Site>(File.ReadAllText(Path.Combine(root, artifact, "gis-placement.json")));
        var stage = GlbReader.Load(Path.Combine(root, artifact, "preview.glb"));
        string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        int total = 0;
        variants ??= new[] { false, true };
        beforeNodes ??= new[] { "baseline", "baseline_fence" };
        foreach (bool after in variants)
        {
            string tag = after ? "after" : "before";
            string scene = $"{siteName}_{stamp}_{tag}";
            Build(scene, stage, site, catalog, siteName, regionId, after ? afterNodes : beforeNodes, after, farClip, contextNode);
            foreach (string preset in new[] { "clear", "overcast" })
            {
                string output = Path.Combine(root, artifact, "unity", tag, preset);
                total += VisualQaRunner.Render(scene, 1280, 720, "High", output, preset, cameras);
                if (cameras != null)
                    File.Copy(Path.Combine(output, "stats.txt"), Path.Combine(output, $"stats-{siteName}.txt"), true);
            }
        }
        int expected = (cameras?.Split(',').Length ?? site.cameras.Length) * variants.Length * 2;
        if (total != expected)
            throw new InvalidOperationException($"Expected {expected} images, rendered {total}");
        Debug.Log($"{siteName.ToUpperInvariant()}_QA_RESULT OK rendered={total}");
    }

    static void Build(string name, GlbReader stage, Site site, Dictionary<string, object> catalog, string siteName,
                      string regionId, string[] nodes, bool after, float farClip, string contextNode)
    {
        string dir = $"Assets/_Generated/{siteName}Preview/{name}";
        Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, dir, "Materials"));
        Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, dir, "Textures"));
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var region = new RegionImporter.Result { Dir = dir, Region = regionId };
        WorldPbrMaterials.Reset();
        StaticMesh(stage, contextNode, region, catalog);
        foreach (string node in nodes)
            StaticMesh(stage, node, region, catalog);
        if (after)
            AddInstances(site.preview_instances, region, catalog);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        var env = new GameObject("EnvironmentLighting").AddComponent<EnvironmentLighting>();
        env.presets = LookDevAssets.Presets();
        env.skyMaterial = AssetDatabase.LoadAssetAtPath<Material>(LookDevAssets.SkyMaterial);
        env.sun = sun;
        env.Apply();
        var volume = new GameObject("WorldVolume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookDevAssets.WorldVolumeProfile);

        foreach (var camera in site.cameras)
        {
            var go = new GameObject(camera.id);
            var component = go.AddComponent<Camera>();
            go.transform.position = UnityPos(camera.pos);
            go.transform.LookAt(UnityPos(camera.look_at));
            component.fieldOfView = camera.fov_deg;
            component.farClipPlane = farClip;
            go.AddComponent<ControlCamera>().id = camera.id;
            go.SetActive(false);
        }
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, $"{dir}/{name}.unity"))
            throw new IOException($"Unable to save {name}");
    }

    static Material Material(string id, RegionImporter.Result region, Dictionary<string, object> catalog)
    {
        if (!region.Materials.TryGetValue(id, out var material))
        {
            var def = Obj(catalog[id]);
            material = (Material)Factory.Invoke(null, new object[] { region, id, def, Obj(catalog["road_asphalt"]) });
            region.Materials.Add(id, material);
            region.MaterialDefs.Add(id, def);
        }
        return material;
    }

    static void StaticMesh(GlbReader glb, string name, RegionImporter.Result region, Dictionary<string, object> catalog)
    {
        var node = glb.Find(name) ?? throw new InvalidDataException(name);
        var go = new GameObject(name);
        var mesh = WorldMeshBake.Compact(name, node.Primitives, Channels);
        AssetDatabase.CreateAsset(mesh, $"{region.Dir}/{name}.asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = node.Primitives.ConvertAll(p => Material(p.Material, region, catalog)).ToArray();
    }

    static void AddInstances(InstanceEntry[] entries, RegionImporter.Result region, Dictionary<string, object> catalog)
    {
        var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
        AssetDatabase.CreateAsset(set, $"{region.Dir}/Landmarks.asset");
        var prototypes = new List<WorldInstanceSet.Prototype>();
        var materials = new List<Material>();
        var matrices = new List<Matrix4x4>();
        var runs = new List<WorldInstanceSet.Run>();
        var cells = new List<WorldInstanceSet.Cell>();
        foreach (var entry in entries)
        {
            string id = entry.p.Substring("landmark_".Length);
            string source = Path.Combine(EditorTools.RepoRoot, "art-source/world/landmarks", id, id + ".glb");
            var glb = GlbReader.Load(source);
            var meshes = new List<Mesh>();
            var starts = new List<int>();
            for (int level = 0; ; level++)
            {
                string nodeName = entry.p + (level == 0 ? "" : ".lod" + level);
                var node = glb.Find(nodeName);
                if (node == null) break;
                starts.Add(materials.Count);
                foreach (var primitive in node.Primitives)
                    materials.Add(Material(primitive.Material, region, catalog));
                var mesh = WorldMeshBake.Compact(nodeName, node.Primitives, Channels);
                AssetDatabase.AddObjectToAsset(mesh, set);
                meshes.Add(mesh);
                Debug.Log($"LANDMARK_MESH {nodeName} slots={mesh.subMeshCount} bounds={mesh.bounds}");
            }
            if (meshes.Count < 2) throw new InvalidDataException($"Missing LOD in {source}");
            var (ends, mask) = ((float[], int))Policy.Invoke(null, new object[] { entry.p, meshes.Count });
            var position = UnityPos(entry.pos);
            var bounds = meshes[0].bounds;
            bounds.center += position;
            runs.Add(new WorldInstanceSet.Run { prototype = prototypes.Count, start = matrices.Count, count = 1 });
            cells.Add(new WorldInstanceSet.Cell { bounds = bounds, runStart = runs.Count - 1, runCount = 1, hlod = -1 });
            matrices.Add(Matrix4x4.Translate(position));
            prototypes.Add(new WorldInstanceSet.Prototype {
                name = entry.p, lods = meshes.ToArray(), materialStart = starts.ToArray(),
                lodEndM = ends, shadowLodMask = mask, count = 1
            });
        }
        set.materials = materials.ToArray();
        set.prototypes = prototypes.ToArray();
        set.matrices = matrices.ToArray();
        set.runs = runs.ToArray();
        set.cells = cells.ToArray();
        EditorUtility.SetDirty(set);
        new GameObject("Landmarks").AddComponent<WorldInstances>().set = set;
    }

    static Vector3 UnityPos(float[] p) => new Vector3(p[0], p[2], p[1]);
}
