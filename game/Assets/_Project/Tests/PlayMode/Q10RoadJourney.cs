using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using static Game.World.Import.MiniJson;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class Q10RoadJourney
    {
        static List<(Vector2 point,Vector2 end)> Arms(byte[] data,byte[] hash)
        {
            var tile=new KtlReader.Tile(data,2,1,hash);
            var arms=new List<(Vector2 point,Vector2 end)>();
            var degree=new Dictionary<Vector2,int>();
            void Add(Vector2 p,Vector2 q)
            {
                degree.TryGetValue(p,out int n);
                degree[p]=n+1;
                arms.Add((p,q));
            }
            Vector2 Point(object pair)
            {
                var a=Arr(pair);
                return new Vector2((float)Num(a[0])/25-1024,(float)Num(a[1])/25-1024);
            }
            for(int i=0;i<tile.Info.SectionCount;i++)
            {
                if(tile[i].Type!=1) continue;
                var raw=new byte[tile[i].RawBytes];
                tile.Read(i,raw);
                var graph=Obj(Parse(System.Text.Encoding.UTF8.GetString(raw,4,raw.Length-4)));
                foreach(var edge in Arr(graph["edges"]))
                {
                    var path=Arr(Obj(edge)["coords_cm4"]);
                    for(int j=1;j<path.Count;j++)
                    {
                        var a=Point(path[j-1]);
                        var b=Point(path[j]);
                        if(a==b) continue;
                        Add(a,b);
                        Add(b,a);
                    }
                }
            }
            return arms.FindAll(arm=>degree[arm.point]>=3 || Mathf.Abs(arm.point.y)==1024);
        }

        [UnityTest]
        public IEnumerator ActivateLeaveAndReturn()
        {
            var seams=new Dictionary<(long,long),float>();
            foreach(string tileId in new[]{"092-092","092-091","092-090","092-089","092-088","092-087",
                "090-108","080-080","109-078"})
            {
                yield return Visit("podlaskie-"+tileId,seams);
                yield return null;
            }
        }

        static IEnumerator Visit(string id,Dictionary<(long,long),float> seams)
        {
            var dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("KTL_INPUT required");
            var hash=KtlCatalog.Hash(KtlCatalog.Library);
            var data=new KtlCatalog(dir).Read(id,hash,default);
            var arms=Arms(data,hash);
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
                var maps=new HashSet<int>();
                for(int visit=0;visit<(id=="podlaskie-092-089" ? 3 : 1);visit++)
                {
                    stream.Policy.SetState(1,TileState.Loading);
                    type.GetMethod("BeginLoad",flags).Invoke(stream,new[]{tile});
                    float deadline=Time.realtimeSinceStartup+60; // WORKING_VALUE
                    double peakPub=0;
                    while(stream.StateOf(id)!=TileState.Ready)
                    {
                        peakPub=System.Math.Max(peakPub,stream.Publication.Ms);
                        Assert.Less(Time.realtimeSinceStartup,deadline);
                        Assert.IsNull(stream.FrameOf(1));
                        yield return null;
                    }
                    peakPub=System.Math.Max(peakPub,stream.Publication.Ms);
                    TestContext.WriteLine($"Q10Road {id} visit={visit} publicationPeakMs={peakPub:F3} limitMs={KtlFrame.LimitMs}");
                    // Whole-tile peak includes terrain/water. ContactStrip steps are split;
                    // the 4 ms gate for those tiles is recorded here for odbior. PlayMode UNVERIFIED.
                    Assert.AreEqual(visit+1,ready);
                    var root=(WorldRegionRoot)tile.GetType().GetField("root").GetValue(tile);
                    Assert.IsTrue(root.gameObject.activeInHierarchy);
                    var ground=root.GetComponent<MeshCollider>();
                    var mesh=ground.sharedMesh;
                    Assert.AreEqual("KTL contact",mesh.name);
                    Physics.SyncTransforms();
                    int probes=0;
                    foreach(var (point,end) in arms)
                    {
                        var heading=(end-point).normalized;
                        var right=new Vector2(heading.y,-heading.x);
                        bool seam=Mathf.Abs(point.y)==1024;
                        // WORKING_VALUE 10 cm steps, crown and both wheel paths.
                        for(float s=.05f;s<Mathf.Min(10,(end-point).magnitude);s+=.1f)
                        for(int k=-1;k<=1;k++)
                        {
                            var v=point+s*heading+k*.75f*right;
                            var o=root.transform.TransformPoint(new Vector3(v.x,500,v.y));
                            if(!ground.Raycast(new Ray(o,Vector3.down),out var hit,1000))
                                Assert.Fail($"MISS {id} {v}");
                            probes++;
                            if(!seam || k!=0 || s>.051f || visit!=0) continue;
                            var key=(h.EastCm+102400+Mathf.RoundToInt(100*point.x),
                                h.NorthCm+102400+Mathf.RoundToInt(100*point.y));
                            float height=root.transform.InverseTransformPoint(hit.point).y;
                            if(seams.TryGetValue(key,out float previous))
                                Assert.LessOrEqual(Mathf.Abs(height-previous),.02001f,$"seam {key}");
                            seams[key]=height;
                        }
                    }
                    var roads=root.GetComponentsInChildren<MeshRenderer>()
                        .Where(r=>r.name=="Asphalt" || r.name=="Gravel").ToArray();
                    var materials=roads.Select(r=>r.sharedMaterial).Distinct().ToArray();
                    Assert.AreEqual(2,materials.Length);
                    foreach(var material in materials)
                    {
                        Assert.IsTrue(material.IsKeywordEnabled("_NORMALMAP"));
                        Assert.IsTrue(material.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"));
                        foreach(string key in new[]{"_BaseMap","_BumpMap"})
                        {
                            var texture=material.GetTexture(key);
                            Assert.IsTrue(texture.name.StartsWith("Q10Road"));
                            maps.Add(texture.GetInstanceID());
                        }
                    }
                    Assert.AreEqual(4,maps.Count);
                    foreach(var road in roads)
                    {
                        var surface=road.GetComponent<MeshFilter>().sharedMesh;
                        Assert.AreEqual(surface.vertexCount,surface.uv.Length);
                        Assert.AreEqual(surface.vertexCount,surface.tangents.Length);
                    }
                    var meshes=System.Array.ConvertAll(root.GetComponentsInChildren<MeshFilter>(true),
                        filter=>filter.sharedMesh);
                    stream.Policy.SetState(1,TileState.Unloading);
                    type.GetMethod("BeginUnload",flags).Invoke(stream,new[]{tile});
                    yield return null;
                    yield return null;
                    Assert.IsNull(stream.FrameOf(1));
                    Assert.IsTrue(root==null && mesh==null);
                    Assert.IsTrue(materials.All(m=>m==null));
                    int live=System.Array.FindAll(meshes,item=>item!=null).Length;
                    TestContext.WriteLine($"Q10Road {id} visit={visit} probes={probes} liveMeshes={live} liveMaterials=0 uniqueMaps={maps.Count}");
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
