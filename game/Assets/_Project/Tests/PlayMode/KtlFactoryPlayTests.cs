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
        public IEnumerator ForestSceneLodsKeepOnePlacementPerTrunk()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var catalog=new KtlCatalog(dir);
            var library=Resources.Load<WorldInstanceSet>("KtlTrees");
            Assert.NotNull(library,"Run TileLab.LabBuild.BakeTrees after importing both High scenes");
            foreach (var (suffix,count) in new[]{("095-140",207179),("096-142",207120),("101-139",206238)})
            {
                string id="podlaskie-"+suffix;
                var go=WorldStreamer.KtlRootFactory(id,catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default));
                try
                {
                    var set=go.GetComponent<WorldInstances>().set;
                    Assert.AreEqual(count,set.matrices.Length);
                    var positions=new System.Collections.Generic.HashSet<(float,float)>();
                    foreach (var m in set.matrices)
                        if (!positions.Add((m.m03,m.m23))) Assert.Fail("Duplicate trunk");
                    Physics.SyncTransforms();
                    // WORKING_VALUE sampling stride and 1 cm tolerance for collider floats.
                    for (int i=0;i<count;i+=1021)
                    {
                        var m=set.matrices[i];
                        int strip=(1024-(int)m.m23)/512;
                        var terrain=go.transform.Find(strip==0 ? "NMT" : "NMT_"+(strip*256));
                        var collider=terrain.GetComponent<MeshCollider>();
                        var ray=new Ray(new Vector3(m.m03,collider.bounds.max.y+1,m.m23),Vector3.down);
                        Assert.IsTrue(collider.Raycast(ray,out var hit,collider.bounds.size.y+2));
                        Assert.AreEqual(hit.point.y,m.m13+.15f,.01f);
                    }
                    foreach (var p in set.prototypes)
                    {
                        var scene=System.Array.Find(library.prototypes,t=>t.name==p.name);
                        Assert.NotNull(scene);
                        Assert.AreEqual(3,p.lods.Length);
                        for (int l=0;l<3;l++)
                        {
                            Assert.AreSame(scene.lods[l],p.lods[l]);
                            float start=l==0 ? 0 : p.lodEndM[l-1];
                            Assert.AreEqual(l,WorldInstances.LodAt(p.lodEndM,start,1,1));
                        }
                        Assert.Greater(WorldInstances.FadeEndOf(p.name,p.lodEndM,3,
                            set.materials[p.materialStart[2]].name),0);
                    }
                    int covered=0;
                    foreach (var run in set.runs) { Assert.AreEqual(covered,run.start); covered+=run.count; }
                    Assert.AreEqual(count,covered);
                    yield return null;
                    Assert.AreSame(set,go.GetComponent<WorldInstances>().set);
                    Assert.AreEqual(count,set.matrices.Length);
                }
                finally { Object.Destroy(go); }
                yield return null;
            }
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
                Assert.AreEqual(21682,set.matrices.Length); // PTS1 1713, section 3 resampled minus 144 road hits
            }
            finally { Object.Destroy(root); }
            yield return null;
            yield return null;
            Assert.IsTrue(contact==null && set==null);
        }
    }
}
