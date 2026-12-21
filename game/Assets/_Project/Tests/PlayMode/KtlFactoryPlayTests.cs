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
    public sealed class KtlFactoryPlayTests
    {
        [UnityTest]
        public IEnumerator MissingFactoryLeavesStreamedSeamClosed()
        {
            const string id="podlaskie-055-095";
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var iterator=WorldStreamer.KtlStages;
            var previous=WorldStreamer.KtlRootFactory;
            var flag=WorldStreamer.KtlOverride;
            string path=WorldStreamer.KtlRootOverride;
            var host=new GameObject("KTL stream fixture");
            try
            {
                WorldStreamer.KtlOverride=true;
                WorldStreamer.KtlRootOverride=dir;
                WorldStreamer.KtlStages=null;
                WorldStreamer.KtlRootFactory=null;
                var start=host.AddComponent<WorldRegionRoot>();
                start.regionId="fixture-start";
                var stream=host.AddComponent<WorldStreamer>();
                stream.vehicle=host.transform;
                stream.Init(new TileGraph(new TileGraphData {
                    schema=TileGraph.Schema,
                    tiles=new[] {
                        new TileData { id=start.regionId,xmin=-1024,xmax=1024,ymin=-1024,ymax=1024 },
                        new TileData { id=id,xmin=1024,xmax=3072,ymin=-1024,ymax=1024,anchorX=2048 }
                    }
                }),0,start);
                Assert.IsFalse(stream.Policy.IsUnavailable(1));
                // Start exactly one neighbour and let the normal Update pump complete its read.
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                var type=typeof(WorldStreamer);
                type.GetField("m_NextDecide",flags).SetValue(stream,float.PositiveInfinity);
                var tiles=(System.Array)type.GetField("m_Tiles",flags).GetValue(stream);
                stream.Policy.SetState(1,TileState.Loading);
                type.GetMethod("BeginLoad",flags).Invoke(stream,new[]{tiles.GetValue(1)});
                float deadline=Time.realtimeSinceStartup+30; // WORKING_VALUE test timeout
                while (!stream.Policy.IsUnavailable(1) && Time.realtimeSinceStartup<deadline) yield return null;
                Assert.IsTrue(stream.Policy.IsUnavailable(1));
                Assert.AreEqual(TileState.Unloaded,stream.StateOf(id));
                Assert.IsNull(stream.FrameOf(1));
            }
            finally
            {
                WorldStreamer.KtlOverride=flag;
                WorldStreamer.KtlRootOverride=path;
                WorldStreamer.KtlStages=iterator;
                WorldStreamer.KtlRootFactory=previous;
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator CancelTurnBackThenUnloadThroughStreamer()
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
                double clock=0;
                stream.Publication=new KtlFrame(()=>clock+=1);
                for(int visit=0;visit<3;visit++)
                {
                    stream.Policy.SetState(1,TileState.Loading);
                    type.GetMethod("BeginLoad",flags).Invoke(stream,new[]{tile});
                    float deadline=Time.realtimeSinceStartup+60; // WORKING_VALUE
                    while(stream.StateOf(id)!=TileState.Ready)
                    {
                        Assert.Less(Time.realtimeSinceStartup,deadline);
                        Assert.IsNull(stream.FrameOf(1));
                        Assert.IsFalse(EdgeClosureRules.SeamReady(TileState.Ready,stream.StateOf(id),true,false));
                        if(visit==0 && tile.GetType().GetField("ktlStages").GetValue(tile)!=null) break;
                        if(visit==1 && stream.StateOf(id)==TileState.Activating) break;
                        yield return null;
                    }
                    var root=(WorldRegionRoot)tile.GetType().GetField("root").GetValue(tile);
                    Mesh mesh=null;
                    if(visit>0)
                    {
                        var ground=root.transform.Find("NMT").GetComponent<MeshCollider>();
                        mesh=ground.sharedMesh;
                        if(visit==2)
                        {
                            var bounds=ground.bounds;
                            Assert.IsTrue(ground.Raycast(new Ray(bounds.center+Vector3.up*(bounds.extents.y+1),
                                Vector3.down),out _,bounds.size.y+2));
                        }
                    }
                    Assert.AreEqual(visit==2 ? 1 : 0,ready);
                    stream.Policy.SetState(1,TileState.Unloading);
                    type.GetMethod("BeginUnload",flags).Invoke(stream,new[]{tile});
                    Assert.IsNull(stream.FrameOf(1));
                    yield return null;
                    Assert.IsTrue(root==null && mesh==null);
                    Assert.IsNull(tile.GetType().GetField("ktlStages").GetValue(tile));
                }
            }
            finally
            {
                WorldStreamer.KtlOverride=flag;
                WorldStreamer.KtlRootOverride=path;
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator StageThreeTilePublishesMeshesContactAndInstancesThenReleasesThem()
        {
            const string id="podlaskie-055-095";
            Assert.NotNull(WorldStreamer.KtlRootFactory);
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var bytes=new KtlCatalog(dir).Read(id,KtlCatalog.Hash(KtlCatalog.Library),default);
            Assert.Throws<InvalidDataException>(() => WorldStreamer.KtlRootFactory("wrong",bytes));
            var root=WorldStreamer.KtlRootFactory(id,bytes);
            Mesh contact=null;
            WorldInstanceSet set=null;
            try
            {
                Assert.AreEqual(id,root.GetComponent<WorldRegionRoot>().regionId);
                Physics.SyncTransforms();
                for(int i=0;i<4;i++)
                {
                    var part=root.transform.Find(i==0 ? "NMT" : "NMT_"+(i*256));
                    var collider=part.GetComponent<MeshCollider>();
                    var bounds=collider.bounds;
                    Assert.AreEqual(2048f,bounds.size.x,.01f);
                    Assert.AreEqual(512f,bounds.size.z,.01f);
                    Assert.AreSame(part.GetComponent<MeshFilter>().sharedMesh,collider.sharedMesh);
                    Assert.Less(collider.sharedMesh.GetIndexCount(0),1u<<21);
                    foreach(float side in new[]{-255.95f,255.95f})
                    {
                        var from=new Vector3(3,bounds.max.y+1,768-512*i+side);
                        Assert.IsTrue(collider.Raycast(new Ray(from,Vector3.down),out _,bounds.size.y+2));
                    }
                }
                foreach (string name in new[]{"NMT","Walls","Roofs","Asphalt","Gravel"})
                    Assert.Greater(root.transform.Find(name).GetComponent<MeshFilter>().sharedMesh.vertexCount,0,name);
                contact=root.GetComponent<MeshCollider>().sharedMesh;
                Assert.AreEqual("KTL contact",contact.name);
                Assert.Greater(contact.vertexCount,0);
                set=root.GetComponent<WorldInstances>().set;
                Assert.AreEqual(1713,set.matrices.Length);
            }
            finally { Object.Destroy(root); }
            yield return null;
            yield return null;
            Assert.IsTrue(contact==null && set==null);
        }
    }
}
