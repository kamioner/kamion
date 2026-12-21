#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TileLab
{
    public static class LabBuild
    {
        const string Folder="Assets/_Generated/World/";
        const string Lab=Folder+"TileLab.unity";
        const string Output="../artifacts/codex-ktl-fabryka-s25/lab/";

        static Material Variant(string name,bool clip)
        {
            string path=Folder+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.enableInstancing=true;
            mat.SetFloat("_AlphaClip",clip ? 1 : 0);
            if (clip) mat.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var lab=new GameObject("Lab").AddComponent<KtlLab>();
            lab.solid=Variant("KtlSolid",false);
            lab.foliage=Variant("KtlFoliage",true);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Lab)) throw new IOException(Lab);
            BuildScenes(Output,new[]{Lab});
        }

        public static void Review()
        {
            const string output="../artifacts/codex-ktl-odbior-unity-s25/player/";
            const string path=Folder+"KtlReview.unity";
            Directory.CreateDirectory(output);
            var scene=EditorSceneManager.OpenScene(Folder+"dw678-11/World_dw678-11_High.unity");
            foreach(var root in scene.GetRootGameObjects())
                if(root.name!="Sun" && root.name!="WorldVolume" && root.name!="EnvironmentLighting")
                    Object.DestroyImmediate(root);
            new GameObject("ReviewCamera",typeof(Camera)).tag="MainCamera";
            var review=new GameObject("Review").AddComponent<KtlReview>();
            review.solid=Variant("KtlSolid",false);
            review.foliage=Variant("KtlFoliage",true);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,path,true)) throw new IOException(path);
            BuildScenes(output,new[]{path,Folder+"dw678-11/World_dw678-11_High_Tile.unity",
                Folder+"knyszyn-w/World_knyszyn-w_High_Tile.unity"});
        }

        static void BuildScenes(string output,string[] scenes)
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=scenes, locationPathName=output+"Probe.exe", target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.CompressWithLz4 });
            if (report.summary.result!=BuildResult.Succeeded) throw new IOException("Build failed");
            string dest=output+"Probe_Data/StreamingAssets/KTLVegetation/";
            Directory.CreateDirectory(dest);
            const string canopy="forest_canopy_mixed.png";
            File.Copy(Path.Combine(KtlRoot.Vegetation,canopy),dest+canopy,true);
            foreach (var species in new[]{"pine","birch","spruce"})
            for (int i=0;i<3;i++)
            {
                string name=$"impostor_tree_{species}_{i}.png";
                File.Copy(Path.Combine(KtlRoot.Vegetation,name),dest+name,true);
            }
        }
    }
}
#endif
