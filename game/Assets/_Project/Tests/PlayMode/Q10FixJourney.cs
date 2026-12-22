using System.Collections;
using System.IO;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class Q10FixJourney
    {
        [UnityTest]
        public IEnumerator ActivateLeaveAndReturn()
        {
            const string id="podlaskie-092-087";
            var dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("KTL_INPUT required");
            var hash=KtlCatalog.Hash(KtlCatalog.Library);
            var data=new KtlCatalog(dir).Read(id,hash,default);
            var h=KtlReader.Validate(data,2,1,hash);
            double x=h.EastCm/100d, y=h.NorthCm/100d;
            var host=new GameObject("KTL turn");
            var flag=WorldStreamer.KtlOverride;
            string path=WorldStreamer.KtlRootOverride;
            try
            {
                WorldStreamer.KtlOverride=true;
                WorldStreamer.KtlRootOverride=dir;
                var start=host.AddComponent<WorldRegionRoot>();
                start.regionId="fixture-start";
                start.anchorX=x-1024;
                start.anchorY=y+1024;
                var stream=host.AddComponent<WorldStreamer>();
                stream.vehicle=host.transform;
                stream.Init(new TileGraph(new TileGraphData { schema=TileGraph.Schema,tiles=new[] {
                    new TileData {id=start.regionId,xmin=x-2048,xmax=x,ymin=y,ymax=y+2048,anchorX=x-1024,anchorY=y+1024,
                        neighbors=new[]{new NeighborData{id=id,side="E",seamM=2048}}},
                    new TileData {id=id,xmin=x,xmax=x+2048,ymin=y,ymax=y+2048,anchorX=x+1024,anchorY=y+1024,
                        neighbors=new[]{new NeighborData{id=start.regionId,side="W",seamM=2048}}}
                }}),0,start);
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                var type=typeof(WorldStreamer);
                type.GetField("m_NextDecide",flags).SetValue(stream,float.PositiveInfinity);
                var tile=((System.Array)type.GetField("m_Tiles",flags).GetValue(stream)).GetValue(1);
                int ready=0;
                stream.KtlReadyTime+=(key,ms)=>ready++;
                var cache=(IDictionary)System.Type.GetType("TileLab.KtlRoot, TileLab",true)
                    .GetField("textures",System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Static).GetValue(null);
                int initial=cache.Count;
                for(int visit=0;visit<3;visit++)
                {
                    stream.Policy.SetState(1,TileState.Loading);
                    type.GetMethod("BeginLoad",flags).Invoke(stream,new[]{tile});
                    float deadline=Time.realtimeSinceStartup+60; // WORKING_VALUE
                    while(stream.StateOf(id)!=TileState.Ready)
                    {
                        Assert.Less(Time.realtimeSinceStartup,deadline);
                        Assert.IsNull(stream.FrameOf(1));
                        yield return null;
                    }
                    Assert.AreEqual(visit+1,ready);
                    var root=(WorldRegionRoot)tile.GetType().GetField("root").GetValue(tile);
                    Assert.IsTrue(root.gameObject.activeInHierarchy);
                    var ground=root.transform.Find("NMT").GetComponent<MeshCollider>();
                    var mesh=ground.sharedMesh;
                    var bounds=ground.bounds;
                    Assert.IsTrue(ground.Raycast(new Ray(bounds.center+Vector3.up*(bounds.extents.y+1),
                        Vector3.down),out _,bounds.size.y+2));
                    var meshes=System.Array.ConvertAll(root.GetComponentsInChildren<MeshFilter>(true),
                        filter=>filter.sharedMesh);
                    stream.Policy.SetState(1,TileState.Unloading);
                    type.GetMethod("BeginUnload",flags).Invoke(stream,new[]{tile});
                    yield return null;
                    yield return null;
                    Assert.IsNull(stream.FrameOf(1));
                    Assert.IsTrue(root==null && mesh==null);
                    Assert.AreEqual(initial,cache.Count);
                    int live=System.Array.FindAll(meshes,item=>item!=null).Length;
                    TestContext.WriteLine($"Q10Fix visit={visit} liveMeshes={live} atlasDelta={cache.Count-initial}");
                    Assert.AreEqual(0,live);
                }
            }
            finally
            {
                WorldStreamer.KtlOverride=flag;
                WorldStreamer.KtlRootOverride=path;
                Object.Destroy(host);
            }
        }
    }
}
