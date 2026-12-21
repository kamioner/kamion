using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Rendering;
using Game.World;
using Game.World.Streaming;
using UnityEngine;
using UnityEngine.Rendering;
using Tonemapping = UnityEngine.Rendering.Universal.Tonemapping;
using UnityEngine.SceneManagement;
using Clock = System.Diagnostics.Stopwatch;

namespace TileLab
{
    // Only the generated review scene references this component.
    public sealed class KtlReview : MonoBehaviour
    {
        public Material solid, foliage;
        Camera cam;
        EnvironmentLighting sky;
        string folder;
        WorldRegionRoot neighbour;
        readonly List<(double ms,long bytes,long gc,int current,int next,TileState state)> frames = new(12000);
        readonly List<string> builds = new();
        readonly List<string> shots = new();
        readonly HashSet<int> ready = new();
        double timeout;
        bool failedContact;

        void Update()
        {
            if (Time.realtimeSinceStartupAsDouble > timeout && timeout > 0) Application.Quit(3);
        }

        IEnumerator Load(int index)
        {
            yield return SceneManager.LoadSceneAsync(index,LoadSceneMode.Additive);
            foreach (var go in SceneManager.GetSceneByBuildIndex(index).GetRootGameObjects())
            {
                if (!go.TryGetComponent(out WorldRegionRoot region)) continue;
                neighbour=region;
                go.SetActive(true);
                foreach (Transform child in go.transform)
                    if (child.name.StartsWith("Chunk_",StringComparison.Ordinal)) child.gameObject.SetActive(true);
                if (go.TryGetComponent(out WorldCollisionCooker cooker)) cooker.Cook();
                if (go.TryGetComponent(out WorldInstances instances)) instances.enabled=true;
                yield break;
            }
            throw new InvalidDataException("Missing scene root");
        }

        IEnumerator Photos(string key, Vector3 target, Vector3 offset)
        {
            cam.transform.position=target+offset;
            cam.transform.LookAt(target);
            foreach (string weather in new[]{"clear","overcast"})
            {
                if (!sky.SetPreset(weather)) throw new InvalidDataException(weather);
                sky.Apply();
                for(int i=0;i<12;i++) yield return null;
                string name=key+"-High-"+weather+".png";
                shots.Add(name+" "+cam.transform.position.ToString("F2")+" -> "+target.ToString("F2"));
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,name));
                yield return new WaitForEndOfFrame();
                yield return null;
            }
        }

        IEnumerator Inspect(string suffix,int scene)
        {
            string id="podlaskie-"+suffix;
            if (scene!=0) yield return Load(scene);
            var bytes=WorldStreamer.Catalog.Read(id,WorldStreamer.KtlExpectedLibrarySha256,default);
            var go=WorldStreamer.KtlRootFactory(id,bytes);
            var root=go.GetComponent<WorldRegionRoot>();
            var centre=go.GetComponent<KtlRoot>().TerrainBounds.center;
            if(scene!=0)
            {
                go.transform.position=new Vector3((float)(root.anchorX-neighbour.anchorX),
                    -(float)neighbour.anchorZ,(float)(root.anchorY-neighbour.anchorY));
                using (var csv=File.CreateText(Path.Combine(folder,suffix+"-wheel.csv")))
                {
                    try { KtlWheelSeam.Check(neighbour,root,csv); }
                    catch (InvalidDataException error)
                    {
                        failedContact=true;
                        Debug.LogError(error.Message);
                    }
                }
                centre+=go.transform.position;
                var seam=centre-go.transform.position;
                seam.y-=(float)neighbour.anchorZ;
                seam+=scene==1 ? Vector3.back*1024 : Vector3.left*1024;
                yield return Photos(suffix+"-seam",seam,scene==1 ? new Vector3(450,360,-80) : new Vector3(-80,360,450));
            }
            yield return Photos(suffix,centre,new Vector3(0,490,-630));
            // Supplemental High views, kept separate from the historical camera set.
            if (scene==0)
            {
                var owner=go.GetComponent<KtlRoot>();
                var instances=go.GetComponent<WorldInstances>();
                int placements=instances ? instances.set.matrices.Length : 0;
                Debug.Log(FormattableString.Invariant($"REVIEW {suffix} water_m2={owner.WaterArea:F2} placements={placements} fov={cam.fieldOfView}"));
                var road=go.transform.Find("Asphalt");
                var walls=go.transform.Find("Walls");
                bool lake=suffix=="121-090";
                if (road && (lake || walls))
                {
                    Vector3 target=centre;
                    float best=float.PositiveInfinity;
                    foreach (var mesh in go.GetComponentsInChildren<MeshFilter>())
                    {
                        if (lake ? !mesh.name.StartsWith("Water_",StringComparison.Ordinal) : mesh.transform!=walls) continue;
                        foreach (var v in mesh.sharedMesh.vertices)
                        {
                            float d=(v-centre).sqrMagnitude;
                            if (d>=best) continue;
                            best=d;
                            target=v;
                        }
                    }
                    if (best<float.PositiveInfinity)
                    {
                        var eye=centre;
                        best=float.PositiveInfinity;
                        foreach(var v in road.GetComponent<MeshFilter>().sharedMesh.vertices)
                        {
                            float d=(v-target).sqrMagnitude;
                            if (d>=best || d<100) continue;
                            best=d;
                            eye=v+Vector3.up*2.5f; // WORKING_VALUE
                        }
                        if (best<float.PositiveInfinity)
                        {
                            // Q5-20 road.txt, world coordinates at the recorded precision.
                            switch(suffix)
                            {
                                case "109-078": eye=new Vector3(745.07f, 190.99f, 723.75f); target=new Vector3(766.68f, 185.74f, 196.84f); break;
                                case "082-085": eye=new Vector3(685.60f, 153.28f, -242.97f); target=new Vector3(668.24f, 150.03f, -232.88f); break;
                                case "087-063": eye=new Vector3(872.41f, 165.27f, 1009.82f); target=new Vector3(778.08f, 160.34f, 995.92f); break;
                                case "080-080": eye=new Vector3(148.06f, 154.48f, 565.17f); target=new Vector3(150.04f, 151.20f, 575.16f); break;
                                case "121-090": eye=new Vector3(96.57f, 149.72f, 98.36f); target=new Vector3(0.00f, 142.91f, 0.00f); break;
                            }
                            int first=shots.Count;
                            yield return Photos(suffix+"-road",target,eye-target);
                            File.AppendAllLines(Path.Combine(folder,"road.txt"),shots.GetRange(first,shots.Count-first));
                            shots.RemoveRange(first,shots.Count-first);
                        }
                    }
                }
            }
            if (suffix=="109-078")
            {
                // Nearest GRF1 axis and shared FIELD boundary from audit_margins.py.
                // WORKING_VALUE camera height above the road.
                Physics.SyncTransforms();
                Vector3 Ground(float x,float z)
                {
                    var origin=go.transform.position+new Vector3(x,centre.y+500,z);
                    if (!Physics.Raycast(origin,Vector3.down,out var hit,1000,~0,QueryTriggerInteraction.Ignore))
                        throw new InvalidDataException("Missing margin probe surface "+origin);
                    return hit.point;
                }
                var eye=Ground(-498.378f,675.717f)+Vector3.up*2.5f;
                var target=Ground(-497.96f,666.52f);
                yield return Photos(suffix+"-margin",target,eye-target);
            }
            Destroy(go);
            yield return null;
            if(scene!=0) yield return SceneManager.UnloadSceneAsync(scene);
        }

        readonly List<(int frame,string id,string phase,double ms)> steps=new(32768);
        IEnumerator<GameObject> Measure(string id,IEnumerator<GameObject> stages)
        {
            using (stages)
            {
                var elapsed=Clock.StartNew();
                double total=0, peak=0;
                string phase="Decode";
                var step=new Clock();
                while (true)
                {
                    KtlRoot.Phase=phase;
                    step.Restart();
                    bool more=stages.MoveNext();
                    step.Stop();
                    if (!more) throw new InvalidDataException(id);
                    double ms=step.Elapsed.TotalMilliseconds;
                    phase=KtlRoot.Phase;
                    steps.Add((Time.frameCount,id,phase,ms));
                    peak=Math.Max(peak,ms);
                    total+=ms;
                    var root=stages.Current;
                    if (root) builds.Add(FormattableString.Invariant($"{id},{total:F3},{peak:F3},{elapsed.Elapsed.TotalMilliseconds:F3}"));
                    yield return root;
                    if (root) yield break;
                }
            }
        }

        IEnumerator Start()
        {
            timeout=Time.realtimeSinceStartupAsDouble+210;
            var args=Environment.GetCommandLineArgs();
            folder=args[Array.IndexOf(args,"-review")+1];
            cam=Camera.main;
            sky=FindAnyObjectByType<EnvironmentLighting>();
            QualityTiers.Apply("High");
            if (!QualityProfile.Load().TryGet("High",out var tier)) throw new InvalidDataException();
            Tonemapping tonemap=null;
            QualityProfileApplier.Apply(tier,cam,GameObject.Find("WorldVolume").GetComponent<Volume>(),null,ref tonemap);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Application.runInBackground=true;
            cam.farClipPlane=3500;
            builds.Add("id,factory_ms,peak_step_ms,elapsed_ms");
            var stages=WorldStreamer.KtlStages;
            if (Array.IndexOf(args,"-syncKtl")>=0) WorldStreamer.KtlStages=null;
            else WorldStreamer.KtlStages=(id,data)=>Measure(id,stages(id,data));
            var factory=WorldStreamer.KtlRootFactory;
            WorldStreamer.KtlRootFactory=(id,data)=>{
                var watch=Clock.StartNew();
                var tile=factory(id,data);
                watch.Stop();
                builds.Add(FormattableString.Invariant($"{id},{watch.Elapsed.TotalMilliseconds:F3},{watch.Elapsed.TotalMilliseconds:F3},{watch.Elapsed.TotalMilliseconds:F3}"));
                return tile;
            };
            if(Array.IndexOf(args,"-drive")<0)
            {
                foreach(string id in new[]{"109-078","082-085","087-063","080-080","095-140","096-142","101-139","121-090","090-108","092-092"})
                {
                    Debug.Log("REVIEW "+id);
                    yield return Inspect(id,id=="092-092"?1:id=="090-108"?2:0);
                }
                File.WriteAllLines(Path.Combine(folder,"cameras.txt"),shots);
            }
            else
            {
                var warm=Clock.StartNew();
                ResourceRequest trees=null;
                if (Array.IndexOf(args,"-warmKtl")>=0)
                {
#if ENABLE_MONO
                    // Compile the hand-off before the first tile, without invoking it.
                    foreach (var method in typeof(WorldStreamer).GetMethods(
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly))
                        if ((method.Name.Contains("Ktl") || method.Name=="RefreshEdgesAround" ||
                            method.Name=="FinishTrace" || method.Name=="CompleteDemand") && !method.ContainsGenericParameters)
                            method.MethodHandle.GetFunctionPointer();
#endif
                    // Independent fixture, never one of the six requested tiles.
                    const string fixture="podlaskie-080-080";
                    var bytes=WorldStreamer.Catalog.Read(fixture,WorldStreamer.KtlExpectedLibrarySha256,default);
                    var sample=KtlRoot.Build(fixture,bytes);
                    Destroy(sample);
                    yield return null;

                    trees=Resources.LoadAsync<WorldInstanceSet>("KtlTrees");
                    yield return trees;
                }
                File.WriteAllText(Path.Combine(folder,"warmup.txt"),FormattableString.Invariant($"assets_ms={warm.Elapsed.TotalMilliseconds:F3}"));
                var slice=UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds;
                try
                {
                    // WORKING_VALUE: leave headroom for mesh uploads in the 4 ms lab budget.
                    UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds=1000000;
                    File.AppendAllText(Path.Combine(folder,"warmup.txt"),
                        $" gc_slice_ns={slice}->{UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds}");
                    yield return Traverse(Array.IndexOf(args,"-seams")>=0);
                }
                finally { UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds=slice; }
                GC.KeepAlive(trees);
            }
            File.WriteAllLines(Path.Combine(folder,"builds.csv"),builds);
            for(int i=0;i<15;i++) yield return null;
            Application.Quit(failedContact ? 2 : 0);
        }

        IEnumerator ProbeEdge(WorldStreamer stream,int next)
        {
            double north=581887-2048*next+1024;
            var centre=new Vector3((float)(761611-stream.AnchorX),0,(float)(north-stream.AnchorY));
            Physics.SyncTransforms();
            using (var csv=File.CreateText(Path.Combine(folder,"edge-"+next+".csv")))
            {
                csv.WriteLine("east,north,north_hit,south_hit,north_z,south_z");
                for(int x=-1023;x<=1023;x+=2)
                {
                    var p=centre+new Vector3(x,500,0);
                    bool a=Physics.Raycast(p+Vector3.forward*.05f,Vector3.down,out var h,1000,~0,QueryTriggerInteraction.Ignore);
                    bool b=Physics.Raycast(p-Vector3.forward*.05f,Vector3.down,out var k,1000,~0,QueryTriggerInteraction.Ignore);
                    csv.WriteLine(FormattableString.Invariant($"{761611+x},{north},{(a?h.collider.name:"MISS")},{(b?k.collider.name:"MISS")},{h.point.y+stream.AnchorZ:F3},{k.point.y+stream.AnchorZ:F3}"));
                }
            }
            yield return Photos("edge-"+next,centre,new Vector3(300,230,-70));
            // Previously measured scene step and first shared graph endpoint on each GRF1 seam.
            double[] east={0,760888,761616.12,760602.2,761316.28,761475.48,761062.68};
            var point=centre+Vector3.right*(float)(east[next]-761611);
            if (Physics.Raycast(point+Vector3.up*500,Vector3.down,out var hit,1000,~0,QueryTriggerInteraction.Ignore))
                yield return Photos("detail-"+next,hit.point,next==1 ? new Vector3(3,1,-1) : new Vector3(6,12,-9));
            sky.SetPreset("clear");
            sky.Apply();
        }

        IEnumerator Traverse(bool inspect)
        {
            yield return Load(1);
            sky.SetPreset("clear");
            sky.Apply();
            var tiles=new TileData[7];
            for(int i=0;i<7;i++)
            {
                double y=neighbour.anchorY-i*2048;
                tiles[i]=new TileData {id=i==0?neighbour.regionId:"podlaskie-092-0"+(93-i),
                    anchorX=neighbour.anchorX,anchorY=y,anchorZ=neighbour.anchorZ,
                    xmin=neighbour.anchorX-1024,xmax=neighbour.anchorX+1024,ymin=y-1024,ymax=y+1024};
            }
            for(int i=0;i<7;i++)
            {
                var links=new List<NeighborData>();
                if(i>0) links.Add(new NeighborData{id=tiles[i-1].id,side="N",seamM=2048});
                if(i<6) links.Add(new NeighborData{id=tiles[i+1].id,side="S",seamM=2048});
                tiles[i].neighbors=links.ToArray();
            }
            var stream=gameObject.AddComponent<WorldStreamer>();
            stream.contentTier="High";
            stream.vehicle=cam.transform;
            var publication=new List<(int frame,double ms,bool stopped,double wait)>(13000);
            var latency=new List<(string id,double ms)>();
            stream.KtlReadyTime+=(id,ms)=>latency.Add((id,ms));
            void Sample(bool stopped=false,double wait=0) =>
                publication.Add((Time.frameCount,stream.Publication.Ms,stopped,wait));
            stream.Init(new TileGraph(new TileGraphData{tiles=tiles}),0,neighbour);
            cam.transform.rotation=Quaternion.Euler(25,180,0);
            cam.transform.position=new Vector3(0,130,0);
            for(int i=0;i<90;i++) { yield return null; Sample(); }
            using var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame");
            int collections=GC.CollectionCount(0);
            long mainBytes=GC.GetAllocatedBytesForCurrentThread();
            int slowFrames=0;
            bool finished=false;
            var checkedTiles=new HashSet<int>();
            var contacts=new List<string>{"retired,current,old_hit,live_hit"};
            double start=Time.realtimeSinceStartupAsDouble;
            double deadline=start+120; // WORKING_VALUE seconds
            // WORKING_VALUE accelerated camera path. Wait 80 m before an unready boundary.
            for(int distance=0;distance<=12288;)
            {
                int next=Math.Min(6,(distance+1024)/2048+1);
                var state=stream.Policy.StateOf(next);
                if(state==TileState.Ready && ready.Add(next) && inspect)
                    yield return ProbeEdge(stream,next);
                if (inspect && stream.Policy.Current>0)
                {
                    int live=stream.Policy.Current;
                    for (int old=1;old<live;old++)
                    {
                        if (stream.Policy.StateOf(old)!=TileState.Unloaded || !checkedTiles.Add(old)) continue;
                        Physics.SyncTransforms();
                        string Hit(int i)
                        {
                            var origin=new Vector3((float)(tiles[i].anchorX-stream.AnchorX),500,(float)(tiles[i].anchorY-stream.AnchorY));
                            if (!Physics.Raycast(origin,Vector3.down,out var h,1000,~0,QueryTriggerInteraction.Ignore)) return "MISS";
                            var region=h.collider.GetComponentInParent<WorldRegionRoot>();
                            return region ? region.regionId : h.collider.name;
                        }
                        contacts.Add($"{tiles[old].id},{tiles[live].id},{Hit(old)},{Hit(live)}");
                    }
                }
                cam.transform.position=new Vector3((float)(761611-stream.AnchorX),
                    (float)(245-stream.AnchorZ),(float)(581887-distance-stream.AnchorY));
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                long bytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                frames.Add(((now-start)*1000,bytes,gc.Valid && gc.Count>0 ? gc.LastValue : -1,stream.Policy.Current,next,state));
                if (now-start>.1) slowFrames++;
                start=now;
                bool stopped=distance>=next*2048-1104 && state!=TileState.Ready;
                Sample(stopped,stopped ? frames[frames.Count-1].ms : 0);
                if(!stopped) distance+=8;
                finished=distance>12288;
                if(now>=deadline || stream.Policy.IsUnavailable(next)) break;
            }
            for(int i=0;i<600 && (stream.Policy.Current!=6 || stream.UnloadCount<5);i++)
            {
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                if (now-start>.1) slowFrames++;
                frames.Add(((now-start)*1000,UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),
                    gc.Valid && gc.Count>0 ? gc.LastValue : -1,stream.Policy.Current,6,stream.Policy.StateOf(6)));
                start=now;
                Sample();
            }
            if (!inspect)
            {
                mainBytes=GC.GetAllocatedBytesForCurrentThread()-mainBytes;
                collections=GC.CollectionCount(0)-collections;
                using var trace=File.CreateText(Path.Combine(folder,"steps.csv"));
                trace.WriteLine("frame,tile,phase,ms");
                foreach(var t in steps) trace.WriteLine(FormattableString.Invariant($"{t.frame},{t.id},{t.phase},{t.ms:F6}"));
                double peak=0,wait=0;
                int hitches=0,holds=0,overBudget=0;
                using var output=File.CreateText(Path.Combine(folder,"publication.csv"));
                output.WriteLine("frame,publication_ms,stopped,wait_ms");
                foreach(var f in publication)
                {
                    output.WriteLine(FormattableString.Invariant($"{f.frame},{f.ms:F6},{f.stopped},{f.wait:F4}"));
                    peak=Math.Max(peak,f.ms);
                    if(f.ms>KtlFrame.LimitMs) overBudget++;
                    if(f.ms>100) hitches++;
                    if(f.stopped) holds++;
                    wait+=f.wait;
                }
                using var times=File.CreateText(Path.Combine(folder,"ready.csv"));
                times.WriteLine("tile,load_to_ready_ms");
                foreach(var t in latency) times.WriteLine(FormattableString.Invariant($"{t.id},{t.ms:F4}"));
                bool pass=finished && slowFrames==0 && peak>0 && peak<=KtlFrame.LimitMs && hitches==0 && ready.Count==6 &&
                    latency.Count==6 && stream.UnloadCount==5 && stream.Policy.Current==6;
                File.WriteAllText(Path.Combine(folder,"gate.txt"),FormattableString.Invariant(
                    $"pass={pass} max_ms={peak:F6} over100={hitches} stopped_frames={holds} wait_ms={wait:F4} over_budget={overBudget} drive_over100={slowFrames} finished={finished} gc0={collections} main_alloc_bytes={mainBytes}"));
            }
            if(inspect) File.WriteAllLines(Path.Combine(folder,"unload.csv"),contacts);
            if(inspect) File.WriteAllLines(Path.Combine(folder,"cameras.txt"),shots);
            else using(var csv=File.CreateText(Path.Combine(folder,"frames.csv")))
            {
                csv.WriteLine("step,ms,allocated_bytes,gc_bytes,current,next,state");
                int index=0;
                foreach(var f in frames)
                    csv.WriteLine(FormattableString.Invariant($"{index++},{f.ms:F4},{f.bytes},{f.gc},{f.current},{f.next},{f.state}"));
            }
            File.WriteAllText(Path.Combine(folder,"stream.txt"),$"ready={ready.Count} loads={stream.LoadCount} unloads={stream.UnloadCount} rebases={stream.RebaseCount} current={stream.Policy.Current}");
        }
    }
}
