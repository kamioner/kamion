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

public static class BiebrzaPreview
{
    const string Artifact = "artifacts/codex-hero-biebrza-s25";
    static readonly MethodInfo Factory = typeof(RegionImporter).GetMethod("CreateMaterial", BindingFlags.Static | BindingFlags.NonPublic);
    static readonly WorldMeshBake.Options Channels = new WorldMeshBake.Options { Uv0 = true, Uv1 = true, Colors = true };
    [Serializable] public sealed class CameraEntry { public string id; public float[] pos, look_at; public float fov_deg; }
    [Serializable] public sealed class Site { public CameraEntry[] cameras; }

    public static void Run()
    {
        RunSite(Artifact, "Biebrza", "dk65-grajewo-09", new[] { "before", "after" });
    }

    public static void RunRevision()
    {
        RunSite(Artifact, "Biebrza", "dk65-grajewo-09", new[] { "after" });
    }

    public static void RunNarew()
    {
        RunSite("artifacts/codex-hero-fix-bridges-s25/narew", "Narew", "dw678-09", new[] { "after" });
    }

    static void RunSite(string artifact, string siteName, string regionId, string[] tags)
    {
        string path = Path.Combine(EditorTools.RepoRoot, artifact);
        var catalog = Obj(Parse(File.ReadAllText(Path.Combine(path, "materials.json"))));
        var site = JsonUtility.FromJson<Site>(File.ReadAllText(Path.Combine(path, "cameras.json")));
        var stage = GlbReader.Load(Path.Combine(path, "preview.glb"));
        string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        int total = 0;
        foreach (string tag in tags)
        {
            string scene = $"{siteName}_{stamp}_{tag}";
            Build(scene, stage, site, catalog, regionId, tag);
            foreach (string preset in new[] { "clear", "overcast" })
                total += VisualQaRunner.Render(scene, 1280, 720, "High", Path.Combine(path, "unity", tag, preset), preset);
        }
        int expected = site.cameras.Length * tags.Length * 2;
        if (total != expected)
            throw new InvalidOperationException($"Expected {expected} images, rendered {total}");
        Debug.Log($"{siteName.ToUpperInvariant()}_QA_RESULT OK rendered={total}");
    }

    static void Build(string name, GlbReader stage, Site site, Dictionary<string, object> catalog, string regionId, string tag)
    {
        string dir = $"Assets/_Generated/BridgePreview/{name}";
        Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, dir, "Materials"));
        Directory.CreateDirectory(Path.Combine(EditorTools.ProjectRoot, dir, "Textures"));
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var region = new RegionImporter.Result { Dir = dir, Region = regionId };
        WorldPbrMaterials.Reset();
        foreach (string layer in new[] { "site_context", tag + "_road", tag + "_bridge", tag + "_markings",
                                         tag + "_buildings", tag + "_furniture" })
        {
            var node = stage.Find(layer);
            if (node == null) continue;
            var mesh = WorldMeshBake.Compact(layer, node.Primitives, Channels);
            AssetDatabase.CreateAsset(mesh, $"{dir}/{layer}.asset");
            var go = new GameObject(layer);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials =
                node.Primitives.ConvertAll(p => Material(p.Material, region, catalog)).ToArray();
        }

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
            go.AddComponent<Camera>().fieldOfView = camera.fov_deg;
            go.transform.position = UnityPos(camera.pos);
            go.transform.LookAt(UnityPos(camera.look_at));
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

    static Vector3 UnityPos(float[] p) => new Vector3(p[0], p[2], p[1]);
}
