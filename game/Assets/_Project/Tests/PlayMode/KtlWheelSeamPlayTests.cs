using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class KtlWheelSeamPlayTests
    {
        Scene loaded;
        GameObject tile;

        [UnityTest] public IEnumerator Dw678() => Probe("dw678-11",KtlWheelSeam.South);
        [UnityTest] public IEnumerator Knyszyn() => Probe("knyszyn-w",KtlWheelSeam.West);

        IEnumerator Probe(string region,string id)
        {
            string folder=Environment.GetEnvironmentVariable("KTL_Q509_DIR");
            if (string.IsNullOrEmpty(folder)) Assert.Inconclusive("Set KTL_Q509_DIR to Q5-07 candidate");
            Assert.NotNull(WorldStreamer.KtlRootFactory,"Install the Q5 KtlRoot factory");
            string name=RegionScenes.TileSceneNameFor(region,RegionScenes.HighTier);
            Assert.False(SceneManager.GetSceneByName(name).isLoaded,name);
#if UNITY_EDITOR
            var path=UnityEditor.AssetDatabase.FindAssets(name+" t:Scene")
                .Select(UnityEditor.AssetDatabase.GUIDToAssetPath)
                .Single(p=>Path.GetFileNameWithoutExtension(p)==name);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path,new LoadSceneParameters(LoadSceneMode.Additive));
#else
            yield return SceneManager.LoadSceneAsync(name,LoadSceneMode.Additive);
#endif
            loaded=SceneManager.GetSceneByName(name);
            var scene=loaded.GetRootGameObjects().Select(o=>o.GetComponent<WorldRegionRoot>()).Single(r=>r!=null);
            scene.gameObject.SetActive(true);
            foreach (Transform child in scene.transform)
                if (child.name.StartsWith("Chunk_",StringComparison.Ordinal)) child.gameObject.SetActive(true);
            if (scene.TryGetComponent(out WorldCollisionCooker cooker)) cooker.Cook();
            tile=WorldStreamer.KtlRootFactory(id,File.ReadAllBytes(Path.Combine(folder,id+".ktl")));
            var root=tile.GetComponent<WorldRegionRoot>();
            tile.transform.position=scene.transform.position+new Vector3(
                (float)(root.anchorX-scene.anchorX),0,(float)(root.anchorY-scene.anchorY));
            tile.SetActive(true);
            yield return new WaitForFixedUpdate();
            using var log=File.CreateText(Path.Combine(Application.temporaryCachePath,id+"-wheel.csv"));
            var failures=new System.Collections.Generic.List<string>();
            try { KtlWheelSeam.Check(scene,root,log); }
            catch (InvalidDataException error) { failures.Add(error.Message); }
            var prior=Physics.simulationMode;
            try
            {
                Physics.simulationMode=SimulationMode.Script;

                foreach (int dir in new[]{1,-1})
                {
                    if (id==KtlWheelSeam.South) Drive(301,0,dir);
                    else
                    {
                        Drive(49.44f,-1615f/1392,dir);
                        Drive(1624.48f,159f/597,dir);
                    }
                }
                Assert.IsEmpty(failures,string.Join(Environment.NewLine,failures));

                void Drive(float along,float slope,int dir)
                {
                    // Same GRF1 end tangents and WORKING_VALUE rolling start as Drive.cs.
                    Vector3 origin=scene.transform.TransformPoint(KtlWheelSeam.Point(id,along,0));
                    Vector3 normal=id==KtlWheelSeam.South ? Vector3.forward : Vector3.right;
                    Vector3 tangent=id==KtlWheelSeam.South ? Vector3.right : Vector3.back;
                    Vector3 forward=(normal+tangent*slope).normalized*dir;
                    Vector3 Ground(Vector3 p)
                    {
                        Assert.True(Physics.Raycast(p,Vector3.down,out var h,1000,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
                        return h.point;
                    }
                    var rear=Ground(origin-forward*5.5f);
                    var front=Ground(origin-forward*1.8f);
                    var truck=GrayboxTractorBuilder.Build(VehicleDataAsset.LoadDefault(),null,null);
                    try
                    {
                        truck.ResetPose(rear,Quaternion.LookRotation(front-rear));
                        truck.SetMoving(4,0);
                        Physics.SyncTransforms();
                        int lost=0, unloaded=0, steps=0;
                        float Depth() => Vector3.Dot(truck.Body.position-origin,normal)*dir;
                        while (Depth()<1.5f && steps<1000)
                        {
                            truck.Tick(.005f);
                            foreach (var wheel in truck.Model.Wheels)
                            {
                                if (!wheel.Contact) lost++;
                                if (!(wheel.Fz>0)) unloaded++;
                            }
                            Physics.Simulate(.005f);
                            steps++;
                        }
                        string result=$"{id} along={along} dir={dir} steps={steps} lost={lost} unloaded={unloaded} depth={Depth()}";
                        Debug.Log(result);
                        if (!(Depth()>=1.5f) || lost+unloaded>0) failures.Add(result);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(truck.gameObject); }
                }
            }
            finally { Physics.simulationMode=prior; }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (tile) UnityEngine.Object.Destroy(tile);
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
        }
    }
}
