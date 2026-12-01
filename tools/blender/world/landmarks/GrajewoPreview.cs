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
        string root = EditorTools.RepoRoot;
        var catalog = Obj(Parse(File.ReadAllText(Path.Combine(root, "art-source/world/materials/streetscape_materials.json"))));
        var site = JsonUtility.FromJson<Site>(File.ReadAllText(Path.Combine(root, Artifact, "gis-placement.json")));
        var stage = GlbReader.Load(Path.Combine(root, Artifact, "preview.glb"));
        string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        int total = 0;
        foreach (bool after in new[] { false, true })
        {
            string tag = after ? "after" : "before";
            string scene = $"Grajewo_{stamp}_{tag}";
            Build(scene, stage, site, catalog, after);
            foreach (string preset in new[] { "clear", "overcast" })
                total += VisualQaRunner.Render(scene, 1280, 720, "High", Path.Combine(root, Artifact, "unity", tag, preset), preset);
        }
        if (total != site.cameras.Length * 4)
            throw new InvalidOperationException($"Expected {site.cameras.Length * 4} images, rendered {total}");
        Debug.Log($"GRAJEWO_QA_RESULT OK rendered={total}");
    }

    static void Build(string name, GlbReader stage, Site site, Dictionary<string, object> catalog, bool after)
    {
        string dir = $"Assets/_Generated/GrajewoPreview/{name}";
        Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, dir, "Materials"));
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var region = new RegionImporter.Result { Dir = dir, Region = "dk65-grajewo-23" };
        WorldPbrMaterials.Reset();
        StaticMesh(stage, "context", region, catalog);
        foreach (string node in after ? new[] { "fence", "paving" } : new[] { "baseline", "baseline_fence" })
            StaticMesh(stage, node, region, catalog);
        if (after)
            foreach (var entry in site.preview_instances)
                Instance(entry, region, catalog);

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
            component.farClipPlane = 500f;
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

    static void Instance(InstanceEntry entry, RegionImporter.Result region, Dictionary<string, object> catalog)
    {
        string id = entry.p.Substring("landmark_".Length);
        string source = Path.Combine(EditorTools.RepoRoot, "art-source/world/landmarks", id, id + ".glb");
        var glb = GlbReader.Load(source);
        var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
        AssetDatabase.CreateAsset(set, $"{region.Dir}/{id}.asset");
        var meshes = new List<Mesh>();
        var materials = new List<Material>();
        var starts = new List<int>();
        int level = 0;
        while (true)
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
            Debug.Log($"GRAJEWO_MESH {nodeName} slots={mesh.subMeshCount} bounds={mesh.bounds}");
            level++;
        }
        if (meshes.Count < 2) throw new InvalidDataException($"Missing LOD in {source}");
        var (ends, mask) = ((float[], int))Policy.Invoke(null, new object[] { entry.p, meshes.Count });
        var position = UnityPos(entry.pos);
        var bounds = meshes[0].bounds;
        bounds.center += position;
        set.materials = materials.ToArray();
        set.prototypes = new[] { new WorldInstanceSet.Prototype {
            name = entry.p, lods = meshes.ToArray(), materialStart = starts.ToArray(),
            lodEndM = ends, shadowLodMask = mask, count = 1
        } };
        set.matrices = new[] { Matrix4x4.Translate(position) };
        set.runs = new[] { new WorldInstanceSet.Run { prototype = 0, start = 0, count = 1 } };
        set.cells = new[] { new WorldInstanceSet.Cell { bounds = bounds, runStart = 0, runCount = 1, hlod = -1 } };
        EditorUtility.SetDirty(set);
        new GameObject(id).AddComponent<WorldInstances>().set = set;
    }

    static Vector3 UnityPos(float[] p) => new Vector3(p[0], p[2], p[1]);
}
