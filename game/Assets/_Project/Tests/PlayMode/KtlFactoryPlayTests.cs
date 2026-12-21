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
        public IEnumerator MunicipalBendSupportsBothWheelsAboveTerrain()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Generate review_profiles and set KTL_PROFILE_INPUT");
            var catalog=new KtlCatalog(dir);
            const string id="podlaskie-092-091";
            var go=WorldStreamer.KtlRootFactory(id,catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default));
            try
            {
                yield return new WaitForFixedUpdate();
                var contact=go.GetComponent<MeshCollider>();
                var all=go.GetComponentsInChildren<MeshCollider>();
                var vertices=contact.sharedMesh.vertices;
                int tested=0;
                for(int j=2;j<vertices.Length;j+=5)
                {
                    var c=vertices[j];
                    // Tight bend of OSM 741079132, local E/N in metres.
                    if(Mathf.Abs(c.x-870.04f)>.005f || Mathf.Abs(c.z-863.96f)>.005f) continue;
                    var tangent=Vector3.Cross(vertices[j+1]-vertices[j-1],Vector3.up).normalized;
                    foreach(int side in new[]{-1,1})
                    foreach(float distance in new[]{-.5f,-.05f,.05f,.5f})
                    {
                        var p=c+(vertices[j+side]-c)*.51f+tangent*distance;
                        var ray=new Ray(go.transform.TransformPoint(p)+Vector3.up*2,Vector3.down);
                        Assert.IsTrue(contact.Raycast(ray,out var wheel,4));
                        bool found=false;
                        foreach(var ground in all)
                            if(ground!=contact && ground.name.StartsWith("NMT",System.StringComparison.Ordinal) && ground.Raycast(ray,out var soil,4))
                            {
                                found=true;
                                Assert.Greater(wheel.point.y,soil.point.y);
                            }
                        Assert.IsTrue(found);
                        tested++;
                    }
                }
                Assert.AreEqual(16,tested);
            }
            finally { Object.Destroy(go); }
        }

        [UnityTest]
        public IEnumerator MissingFactoryLeavesStreamedSeamClosed()
        {
            const string id="podlaskie-055-095";
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var previous=WorldStreamer.KtlRootFactory;
            var flag=WorldStreamer.KtlOverride;
            string path=WorldStreamer.KtlRootOverride;
            var host=new GameObject("KTL stream fixture");
            try
            {
                WorldStreamer.KtlOverride=true;
                WorldStreamer.KtlRootOverride=dir;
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
                WorldStreamer.KtlRootFactory=previous;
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
