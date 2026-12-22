#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using Game.World;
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
            BakeTrees();
            BuildScenes(output,new[]{path,Folder+"dw678-11/World_dw678-11_High_Tile.unity",
                Folder+"knyszyn-w/World_knyszyn-w_High_Tile.unity"});
        }

        // Bake only references to imported scene trees. Never mutate the scene sets.
        public static void BakeTrees()
        {
            const string dir=Folder+"Resources";
            const string path=dir+"/KtlTrees.asset";
            var models=new List<WorldInstanceSet.Prototype>();
            var materials=new List<Material>();
            var sources=new List<WorldInstanceSet>();
            foreach (var id in new[]{"dw678-11","knyszyn-w"})
            foreach (var guid in AssetDatabase.FindAssets("t:WorldInstanceSet",new[]{Folder+id}))
            {
                var asset=AssetDatabase.LoadAssetAtPath<WorldInstanceSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset) sources.Add(asset);
            }
            sources.Sort((a,b)=>string.CompareOrdinal(AssetDatabase.GetAssetPath(a),AssetDatabase.GetAssetPath(b)));
            foreach (var species in new[]{"pine","birch","spruce"})
            for (int i=0;i<3;i++)
            {
                string name=$"tree_{species}_{i}";
                foreach (var source in sources)
                {
                    var model=System.Array.Find(source.prototypes,p=>p.name==name && p.lods.Length>=3);
                    if (model==null) continue;
                    var starts=new int[model.lods.Length];
                    for (int l=0;l<starts.Length;l++)
                    {
                        starts[l]=materials.Count;
                        for (int j=0;j<model.lods[l].subMeshCount;j++)
                            materials.Add(source.materials[model.materialStart[l]+j]);
                    }
                    models.Add(new WorldInstanceSet.Prototype { name=name,lods=model.lods,
                        lodEndM=model.lodEndM,materialStart=starts,shadowLodMask=model.shadowLodMask });
                    break;
                }
                if (!models.Exists(m=>m.name==name)) throw new IOException("Missing scene LODs for "+name);
            }
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"Resources");
            var library=AssetDatabase.LoadAssetAtPath<WorldInstanceSet>(path);
            if (!library)
            {
                library=ScriptableObject.CreateInstance<WorldInstanceSet>();
                AssetDatabase.CreateAsset(library,path);
            }
            library.materials=materials.ToArray();
            library.prototypes=models.ToArray();
            PointRenderer.ValidateLibrary(library);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        static void BuildScenes(string output,string[] scenes)
        {
            KtlRoot.ValidateQ10Village(KtlRoot.Vegetation);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=scenes, locationPathName=output+"Probe.exe", target=BuildTarget.StandaloneWindows64,
                extraScriptingDefines=new[] { "KAMION_EXPERIMENTAL_KTL" },
                options=BuildOptions.CompressWithLz4 });
            if (report.summary.result!=BuildResult.Succeeded) throw new IOException("Build failed");
            string dest=output+"Probe_Data/StreamingAssets/KTLVegetation/";
            Directory.CreateDirectory(dest);
            const string canopy="forest_canopy_mixed.png";
            File.Copy(Path.Combine(KtlRoot.Vegetation,canopy),dest+canopy,true);
            foreach (var hlodTex in new[]{"forest_edge_mixed.png","forest_edge_mixed_n.png"})
            {
                string src=Path.Combine(KtlRoot.Vegetation,hlodTex);
                if (File.Exists(src)) File.Copy(src,dest+hlodTex,true);
            }
            // Preserve Unity mip filtering and colour conversion at build time.
            using(var outputColors=new BinaryWriter(File.Create(dest+canopy+".rgba")))
            foreach(var c in KtlRoot.Canopy())
            {
                outputColors.Write(c.r);
                outputColors.Write(c.g);
                outputColors.Write(c.b);
                outputColors.Write(c.a);
            }
            foreach (var species in new[]{"pine","birch","spruce"})
            for (int i=0;i<3;i++)
            {
                string name=$"impostor_tree_{species}_{i}.png";
                File.Copy(Path.Combine(KtlRoot.Vegetation,name),dest+name,true);
            }
            KtlRoot.CopyQ10Village(KtlRoot.Vegetation,dest);
        }
    }
}
#endif
