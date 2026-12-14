#if UNITY_EDITOR
using System.IO;
using System.Linq;
using Game.World;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TileLab
{
    public static class LabBuild
    {
        const string Folder = "Assets/_Generated/World/knyszyn-w/";
        const string Lab = "Assets/_Generated/World/TileLab.unity";
        const string Output = "../artifacts/codex-swiat-runtime-s25/";
        static Material Mat(string id) => AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/M_"+id+".mat");

        public static void Build()
        {
            var old = AssetDatabase.LoadAssetAtPath<BuildReport>("Assets/_Generated/World/Old.buildreport");
            if (old != null)
            {
                using var csv = File.CreateText(Output+"packed.tsv");
                Debug.Log("REPORT "+old.summary.outputPath+" "+old.summary.totalSize);
                foreach (var file in old.packedAssets)
                foreach (var item in file.contents)
                    if (item.sourceAssetPath != null && item.sourceAssetPath.StartsWith("Assets/_Generated/World/"))
                        csv.WriteLine($"{file.shortPath}\t{item.sourceAssetPath}\t{item.type?.Name}\t{item.packedSize}");
            }
            var scene = EditorSceneManager.OpenScene(Folder+"World_knyszyn-w_High.unity");
            foreach (var root in scene.GetRootGameObjects())
            {
                Debug.Log("LAB ROOT "+root.name);
                if (root.name!="Sun" && root.name!="WorldVolume" && root.name!="EnvironmentLighting")
                    Object.DestroyImmediate(root);
            }
            var camera = new GameObject("LabCamera",typeof(Camera));
            camera.tag="MainCamera";
            var probe = new GameObject("Lab").AddComponent<TileProbe>();
            probe.transform.position = new Vector3(0,-120.21f,0);
            probe.ground=Mat("terrain_grass");
            probe.road=Mat("road_asphalt");
            probe.wall=Mat("grajewo_plaster");
            probe.roof=Mat("grajewo_roof_graphite");
            var src = AssetDatabase.LoadAssetAtPath<WorldInstanceSet>(Folder+"Instances.asset");
            var lib = ScriptableObject.CreateInstance<WorldInstanceSet>();
            lib.materials=src.materials;
            lib.prototypes=src.prototypes;
            lib.noShadowMaterials=src.noShadowMaterials;
            AssetDatabase.CreateAsset(lib,"Assets/_Generated/World/LabLibrary.asset");
            probe.library=lib;
            if (!EditorSceneManager.SaveScene(scene,Lab,true)) throw new IOException(Lab);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{Lab,Folder+"World_knyszyn-w_High_Tile.unity"},
                locationPathName=Output+"lab/Probe.exe", target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.CompressWithLz4 });
            if (report.summary.result!=BuildResult.Succeeded) throw new IOException("Build failed");
        }
    }
}
#endif
