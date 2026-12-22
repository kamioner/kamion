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
    // TileLab is not referenced by the test assemblies.
    public static class KtlProbeMethods
    {
        public static T Call<T>(string name, params object[] args) =>
            (T)System.Type.GetType("TileLab.KtlRoot, TileLab", true).GetMethod(name).Invoke(null,args);
    }

    public sealed class KtlFactoryPlayTests
    {
        [UnityTest]
        public IEnumerator GroundProfilesSurviveLodAndReload()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT");
            if(string.IsNullOrEmpty(dir)) Assert.Ignore("KTL_INPUT requires both Q5-07 tiles");
            foreach(bool pbr in new[]{true,false})
            foreach(bool north in new[]{true,false})
            {
                string id=north ? "podlaskie-092-092" : "podlaskie-090-108";
                var host=new GameObject("scene fixture");
                var region=host.AddComponent<WorldRegionRoot>();
                region.regionId=north ? "dw678-11" : "knyszyn-w";
                var source=new Material(Shader.Find(pbr ? "Kamion/World PBR" : "Kamion/World Surface"));
                if(pbr)
                {
                    source.EnableKeyword("_GROUNDMASKS");
                    source.SetVector("_Tile",new Vector4(5,7,0,0));
                }
                else
                {
                    source.SetFloat("_GroundMasks",1);
                    source.SetFloat("_TileSize",7);
                }
                var group=host.AddComponent<LODGroup>();
                var alternate=new Material(source) { renderQueue=2111 };
                var levels=new LOD[4];
                for(int l=0;l<levels.Length;l++)
                {
                    var child=new GameObject("terrain_lod"+l);
                    child.transform.SetParent(host.transform,false);
                    var renderer=child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=l==0 ? source : alternate;
                    levels[l]=new LOD(.5f/(1<<l),new Renderer[]{renderer});
                }
                group.SetLODs(levels);
                try
                {
                    for(int pass=0;pass<2;pass++)
                    {
                        var bytes=new KtlCatalog(dir).Read(id,KtlCatalog.Hash(KtlCatalog.Library),default);
                        GameObject tile=null;
                        if(pass==0) tile=WorldStreamer.KtlRootFactory(id,bytes);
                        else
                        {
                            using var stages=WorldStreamer.KtlStages(id,bytes);
                            while(stages.MoveNext())
                            {
                                if(stages.Current) { tile=stages.Current; break; }
                                yield return null;
                            }
                            Assert.IsNotNull(tile);
                            tile.SetActive(true);
                        }
                        try
                        {
                            var mat=tile.transform.Find("NMT").GetComponent<MeshRenderer>().sharedMaterial;
                            foreach(var chunk in tile.GetComponentsInChildren<MeshRenderer>(true))
                                if(chunk.name.StartsWith("NMT")) Assert.AreSame(mat,chunk.sharedMaterial);
                            var cover=(Texture2D)mat.GetTexture("_KtlCover");
                            var read=UnityEngine.Rendering.AsyncGPUReadback.Request(cover,0);
                            while(!read.done) yield return null;
                            Assert.IsFalse(read.hasError);
                            var pixels=read.GetData<Color32>().ToArray();
                            for(int j=0;j<1024;j++)
                                Assert.AreEqual(255,pixels[north ? 1023*1024+j : j*1024+1023].a);
                            var edge=mat.GetVector("_KtlEdge");
                            Assert.AreEqual(north ? new Vector4(1,0,0,-2048) : new Vector4(0,1,-2048,0),edge);
                            for(int l=0;l<levels.Length;l++)
                            {
                                group.ForceLOD(l);
                                yield return null;
                                var scene=levels[l].renderers[0].sharedMaterial;
                                Assert.AreSame(source.shader,mat.shader);
                                Assert.AreEqual(l==0 ? source.renderQueue : alternate.renderQueue,scene.renderQueue);
                                Assert.AreEqual(north ? new Vector4(-723,116.08f,10,24) : Vector4.zero,
                                    scene.GetVector("_KtlGrade"));
                                Assert.AreEqual(Vector4.zero,mat.GetVector("_KtlGrade"));
                                if(pbr) Assert.AreEqual(scene.GetVector("_Tile"),mat.GetVector("_Tile"));
                                else Assert.AreEqual(7f,mat.GetFloat("_TileSize"));
                                var row=(Texture2D)mat.GetTexture("_KtlMasks");
                                Assert.AreSame(row,scene.GetTexture("_KtlMasks"));
                                CollectionAssert.AreEqual(KtlProbeMethods.Call<byte[]>("SceneMasks",id),row.GetRawTextureData());
                                for(int j=-1024;j<=1024;j+=4)
                                {
                                    var local=north ? new Vector2(j,1024) : new Vector2(1024,j);
                                    var expected=north ? new Vector2(j,-1024) : new Vector2(-1024,j);
                                    Assert.AreEqual(expected,local+new Vector2(edge.z,edge.w));
                                }
                            }
                        }
                        finally { Object.Destroy(tile); }
                        yield return null;
                        Assert.AreSame(source,levels[0].renderers[0].sharedMaterial);
                        Assert.AreSame(alternate,levels[1].renderers[0].sharedMaterial);
                    }
                }
                finally { Object.Destroy(host); Object.Destroy(source); Object.Destroy(alternate); }
            }
        }

        [UnityTest]
        public IEnumerator DrivePublishesMatchingCoverRows()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT");
            if(string.IsNullOrEmpty(dir)) Assert.Ignore("Set KTL_INPUT to the six drive tiles");
            var catalog=new KtlCatalog(dir);
            Color32[] previous=null;
            for(int y=92;y>=87;y--)
            {
                string id=$"podlaskie-092-{y:000}";
                var bytes=catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default);
                using var stages=WorldStreamer.KtlStages(id,bytes);
                GameObject tile=null;
                while(stages.MoveNext())
                {
                    if(stages.Current) { tile=stages.Current; break; }
                    yield return null;
                }
                Assert.IsNotNull(tile,id);
                try
                {
                    tile.SetActive(true);
                    var mat=tile.transform.Find("NMT").GetComponent<MeshRenderer>().sharedMaterial;
                    var map=(Texture2D)(mat.HasProperty("_KtlCover") ? mat.GetTexture("_KtlCover") : mat.mainTexture);
                    Assert.AreEqual("KTL cover",map.name);
                    var read=UnityEngine.Rendering.AsyncGPUReadback.Request(map,0);
                    while(!read.done) yield return null;
                    Assert.IsFalse(read.hasError,id);
                    var pixels=read.GetData<Color32>().ToArray();
                    Assert.AreEqual(1024*1024,pixels.Length);
                    if(previous!=null)
                        for(int j=0;j<1024;j++)
                        {
                            var top=pixels[1023*1024+j];
                            var bottom=previous[j];
                            if(top.r!=bottom.r || top.g!=bottom.g || top.b!=bottom.b)
                                Assert.Fail($"{id} published different RGB at {2*j+1} m");
                        }
                    previous=pixels;
                }
                finally { Object.Destroy(tile); }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ForestSceneLodsKeepOnePlacementPerTrunk()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir,"manifest.json"))) Assert.Ignore("Set KTL_INPUT to stage 3");
            var catalog=new KtlCatalog(dir);
            var library=Resources.Load<WorldInstanceSet>("KtlTrees");
            Assert.NotNull(library,"Run TileLab.LabBuild.BakeTrees after importing both High scenes");
            var embedM=System.Type.GetType("TileLab.Q10ForestMath, TileLab",true).GetMethod("EmbedM").CreateDelegate(typeof(System.Func<float,float>)) as System.Func<float,float>;
            foreach (var (suffix,count) in new[]{("095-140",207179),("096-142",207120),("101-139",206238)})
            {
                string id="podlaskie-"+suffix;
                var go=WorldStreamer.KtlRootFactory(id,catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default));
                try
                {
                    var set=go.GetComponent<WorldInstances>().set;
                    var root=go.GetComponent("KtlRoot");
                    int Count(string field) => (int)root.GetType().GetField("Q10Forest"+field).GetValue(root);
                    Assert.AreEqual(count,Count("Candidates"),id);
                    var trunks=new System.Collections.Generic.List<Matrix4x4>(count);
                    var positions=new System.Collections.Generic.HashSet<(float,float)>();
                    var layers=new System.Collections.Generic.Dictionary<string,int>();
                    foreach (var run in set.runs)
                    {
                        string name=set.prototypes[run.prototype].name;
                        if (name is "tree_shrub_q10" or "tree_floor_q10" or "tree_q10_bark")
                        {
                            layers.TryGetValue(name,out int previous);
                            layers[name]=previous+run.count;
                            continue;
                        }
                        for (int k=0;k<run.count;k++)
                        {
                            var m=set.matrices[run.start+k];
                            if (!positions.Add((m.m03,m.m23))) Assert.Fail("Duplicate trunk");
                            trunks.Add(m);
                        }
                    }
                    Assert.AreEqual(Count("Canopy"),trunks.Count);
                    Assert.Greater(trunks.Count,0);
                    foreach (var (name,field) in new[]{("tree_shrub_q10","Shrubs"),("tree_floor_q10","Tufts"),("tree_q10_bark","Bark")})
                    {
                        layers.TryGetValue(name,out int actual);
                        Assert.AreEqual(Count(field),actual,name);
                    }
                    int total=trunks.Count+Count("Shrubs")+Count("Tufts")+Count("Bark");
                    Assert.AreEqual(total,set.matrices.Length);
                    Physics.SyncTransforms();
                    // WORKING_VALUE sampling stride and 1 cm tolerance for collider floats.
                    for (int i=0;i<trunks.Count;i+=1021)
                    {
                        var m=trunks[i];
                        // Measure the Q10 slope independently on the terrain, including strip boundaries.
                        float Ground(float x, float z)
                        {
                            int strip=(1024-(int)z)/512;
                            var terrain=go.transform.Find(strip==0 ? "NMT" : "NMT_"+(strip*256));
                            var collider=terrain.GetComponent<MeshCollider>();
                            var ray=new Ray(new Vector3(x,collider.bounds.max.y+1,z),Vector3.down);
                            Assert.IsTrue(collider.Raycast(ray,out var hit,collider.bounds.size.y+2));
                            return hit.point.y;
                        }
                        float x0=Mathf.Max(-1023,m.m03-2), x1=Mathf.Min(1023,m.m03+2);
                        float z0=Mathf.Max(-1023,m.m23-2), z1=Mathf.Min(1023,m.m23+2);
                        float dx=(Ground(x1,m.m23)-Ground(x0,m.m23))/(x1-x0);
                        float dz=(Ground(m.m03,z1)-Ground(m.m03,z0))/(z1-z0);
                        float embed=embedM(Mathf.Sqrt(dx*dx+dz*dz));
                        Assert.AreEqual(Ground(m.m03,m.m23),m.m13+embed,.01f,$"{id} trunk {i}");
                    }
                    foreach (var p in set.prototypes)
                    {
                        // Q10 adds single-mesh ground layers to the baked tree library.
                        if (p.name is "tree_shrub_q10" or "tree_floor_q10" or "tree_q10_bark")
                        {
                            Assert.AreEqual(1,p.lods.Length,p.name);
                            Assert.IsTrue(p.lods[0],p.name);
                            Assert.Greater(p.lodEndM[0],0,p.name);
                            Assert.IsTrue(set.materials[p.materialStart[0]],p.name);
                            continue;
                        }
                        var scene=System.Array.Find(library.prototypes,t=>t.name==p.name);
                        Assert.NotNull(scene,p.name);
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
                    Assert.AreEqual(total,covered);
                    yield return null;
                    Assert.AreSame(set,go.GetComponent<WorldInstances>().set);
                    Assert.AreEqual(total,set.matrices.Length);
                }
                finally { Object.Destroy(go); }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RuralReloadRecreatesIdenticalMeshes()
        {
            const string id="podlaskie-080-080";
            var file=Path.Combine(System.Environment.GetEnvironmentVariable("KTL_INPUT") ??
                @"F:\kamion-archiwum\ktl-podlasie",id+".ktl");
            if (!File.Exists(file)) Assert.Ignore("Set KTL_INPUT to stage 3");
            var bytes=File.ReadAllBytes(file);
            var prior=new System.Collections.Generic.Dictionary<string,Vector3[]>();
            for (int pass=0;pass<2;pass++)
            {
                var root=WorldStreamer.KtlRootFactory(id,bytes);
                Mesh mesh=null;
                try
                {
                    foreach (string name in new[]{"Walls","Roofs","Glazing","Doors"})
                    {
                        var child=root.transform.Find(name);
                        Assert.IsNotNull(child,name);
                        mesh=child.GetComponent<MeshFilter>().sharedMesh;
                        Assert.Greater(mesh.vertexCount,0);
                        if (pass==0) prior.Add(name,mesh.vertices);
                        else CollectionAssert.AreEqual(prior[name],mesh.vertices,name);
                    }
                }
                finally { Object.Destroy(root); }
                yield return null;
                yield return null;
                Assert.IsTrue(mesh==null);
            }
        }

        // Q5-17 joins.csv. Compare collision vertices at centimetre precision in a common frame.
        [UnityTest]
        public IEnumerator TwentyProfileJoinsMatchAcrossTiles()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set KTL_PROFILE_INPUT to Q5-17 combined tiles");
            double[][] east={
                new[]{761616.12,761721.4,762141.88,762600.88,762619.16},
                new[]{760602.2,760645.8,760705.88,760749.72,760984.96,761040.4,761066.48,761074.6,761078.68,761226.44,761268.8},
                new[]{761316.28,761756.72},new[]{761475.48},new[]{761062.68}
            };
            Vector3[] previous=null;
            for(int i=0;i<=east.Length;i++)
            {
                string id="podlaskie-092-0"+(92-i);
                var go=WorldStreamer.KtlRootFactory(id,File.ReadAllBytes(Path.Combine(dir,id+".ktl")));
                Vector3[] current;
                try { current=go.GetComponent<MeshCollider>().sharedMesh.vertices; }
                finally { Object.Destroy(go); }
                if(i>0)
                foreach(double e in east[i-1])
                {
                    var a=Section(previous,-1024,e);
                    var b=Section(current,1024,e);
                    CollectionAssert.AreEquivalent(a,b,"E="+e);
                }
                previous=current;
                yield return null;
            }

            Vector3Int[] Section(Vector3[] vertices,int edge,double e)
            {
                for(int j=2;j<vertices.Length;j+=5)
                {
                    var p=vertices[j];
                    if(System.Math.Abs(p.x+761611d-e)>.005 || Mathf.Abs(p.z-edge)>.005f) continue;
                    var row=new Vector3Int[5];
                    for(int k=0;k<5;k++)
                        row[k]=Vector3Int.RoundToInt((vertices[j-2+k]-Vector3.forward*edge)*100);
                    return row;
                }
                Assert.Fail($"Missing E={e} edge={edge}");
                return null;
            }
        }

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
        public IEnumerator ProfiledSeamSupportsBothShoulders()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if(string.IsNullOrEmpty(dir)) Assert.Ignore("Set KTL_PROFILE_INPUT to Q5-18 generated tiles");
            var roots=new GameObject[2];
            try
            {
                for(int i=0;i<2;i++)
                {
                    string id=i==0?"podlaskie-092-091":"podlaskie-092-090";
                    roots[i]=WorldStreamer.KtlRootFactory(id,File.ReadAllBytes(Path.Combine(dir,id+".ktl")));
                    roots[i].transform.position=new Vector3(1008.8f,0,i==0?1024:-1024);
                }
                yield return null;
                Physics.SyncTransforms();
                // EPSG:2180 760602.20 / 576767. WORKING_VALUE spacing and tolerance.
                foreach(int sign in new[]{-1,1})
                foreach(float along in new[]{-.05f,.05f})
                for(int k=0;k<=16;k++)
                {
                    float t=k/16f;
                    var point=sign*Vector3.Lerp(new Vector3(2.59f,0,1.30f),
                        new Vector3(3.32f,0,1.66f),t)+along*new Vector3(.45f,0,-.89f);
                    var ray=new Ray(point+Vector3.up*130,Vector3.down);
                    int hits=0;
                    foreach(var root in roots)
                        if(root.GetComponent<MeshCollider>().Raycast(ray,out var hit,20))
                        {
                            hits++;
                            Assert.Greater(hit.normal.y,0);
                            float expected=122.47f-(sign<0 ? .17f : 0)*Mathf.Clamp01((t-.12f)/.92f);
                            Assert.AreEqual(expected,hit.point.y,.03f);
                        }
                    Assert.AreEqual(1,hits,"Gap or overlapping contact at "+point);
                }
            }
            finally { foreach(var root in roots) if(root) Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator LoadedWheelCrossesBothShoulders()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if(string.IsNullOrEmpty(dir)) Assert.Ignore("Set KTL_PROFILE_INPUT to review tiles");
            var roots=new GameObject[2];
            var prior=Physics.simulationMode;
            try
            {
                Physics.simulationMode=SimulationMode.Script;
                for(int i=0;i<2;i++)
                {
                    string id=i==0?"podlaskie-092-091":"podlaskie-092-090";
                    var root=roots[i]=WorldStreamer.KtlRootFactory(id,File.ReadAllBytes(Path.Combine(dir,id+".ktl")));
                    root.transform.position=new Vector3(1008.8f,0,i==0?1024:-1024);
                    // A terrain hit must not hide a missing road triangle.
                    foreach(var collider in root.GetComponentsInChildren<Collider>())
                        if(collider.gameObject!=root) collider.enabled=false;
                }
                yield return null;
                Physics.SyncTransforms();
                foreach(int side in new[]{-1,1})
                foreach(int direction in new[]{-1,1})
                {
                    // WORKING_VALUE single loaded wheel rig, constrained heading, free suspension.
                    var rig=new GameObject("Shoulder wheel");
                    try
                    {
                        var mid=side*new Vector3(3.015f,0,1.51f);
                        var forward=direction*new Vector3(.45f,0,-.89f).normalized;
                        rig.transform.SetPositionAndRotation(mid-forward+123.1f*Vector3.up,
                            Quaternion.LookRotation(forward));
                        var body=rig.AddComponent<Rigidbody>();
                        body.mass=250;
                        body.constraints=RigidbodyConstraints.FreezeRotation;
                        var wheel=rig.AddComponent<WheelCollider>();
                        wheel.radius=.5f;
                        wheel.suspensionDistance=.4f;
                        Physics.SyncTransforms();
                        const float dt=.005f;
                        for(int i=0;i<200;i++) Physics.Simulate(dt);
                        int seen=0, steps=0;
                        while(Vector3.Dot(body.position-mid,forward)<1 && steps<300)
                        {
                            body.linearVelocity=2*forward+Vector3.up*body.linearVelocity.y;
                            Physics.Simulate(dt);
                            ++steps;
                            Assert.IsTrue(wheel.GetGroundHit(out var hit),$"Airborne {side}/{direction} step {steps}");
                            Assert.Greater(hit.force,0);
                            int owner=hit.collider.gameObject==roots[0]?1:hit.collider.gameObject==roots[1]?2:0;
                            Assert.AreNotEqual(0,owner);
                            seen|=owner;
                        }
                        Debug.Log($"Shoulder side={side} direction={direction} steps={steps} owners={seen}");
                        Assert.AreEqual(3,seen);
                        Assert.GreaterOrEqual(Vector3.Dot(body.position-mid,forward),1);
                    }
                    finally { Object.DestroyImmediate(rig); }
                }
            }
            finally
            {
                Physics.simulationMode=prior;
                foreach(var root in roots) if(root) Object.Destroy(root);
            }
        }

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
        public IEnumerator CancelTurnBackThenUnloadThroughStreamer() =>
            StreamAndUnload("podlaskie-092-087",0);

        [UnityTest]
        public IEnumerator FarmWindowsReachReadyDrivingTiles()
        {
            // Minimum glazing triangles measured from Q9 section 2 through BuildingJobs.
            yield return StreamAndUnload("podlaskie-087-063",412);
            yield return StreamAndUnload("podlaskie-109-078",502);
        }

        static IEnumerator StreamAndUnload(string id,int minimumGlass)
        {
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
                            if(minimumGlass>0)
                            {
                                int glass=0;
                                foreach(Transform child in root.transform)
                                {
                                    if(child.name!="Glazing") continue;
                                    Assert.IsTrue(child.gameObject.activeInHierarchy);
                                    Assert.IsTrue(child.GetComponent<MeshRenderer>().enabled);
                                    var pane=child.GetComponent<MeshFilter>().sharedMesh;
                                    Assert.AreSame(pane,child.GetComponent<MeshCollider>().sharedMesh);
                                    glass+=(int)pane.GetIndexCount(0)/3;
                                }
                                Assert.GreaterOrEqual(glass,minimumGlass,id);
                                var roof=root.transform.Find("Roofs");
                                Assert.IsTrue(roof.gameObject.activeInHierarchy);
                                Assert.IsTrue(roof.GetComponent<MeshRenderer>().enabled);
                            }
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
                Assert.AreEqual(21682,set.matrices.Length); // PTS1 1713, section 3 resampled minus 144 road hits
            }
            finally { Object.Destroy(root); }
            yield return null;
            yield return null;
            Assert.IsTrue(contact==null && set==null);
        }
    }
}
