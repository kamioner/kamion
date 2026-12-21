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
        readonly List<(double ms,long bytes,int current,int next,TileState state)> frames = new(12000);
        readonly List<string> builds = new();
        readonly List<string> shots = new();
        readonly HashSet<int> ready = new();
        double timeout;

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
                centre+=go.transform.position;
                var seam=centre-go.transform.position;
                seam.y-=(float)neighbour.anchorZ;
                seam+=scene==1 ? Vector3.back*1024 : Vector3.left*1024;
                yield return Photos(suffix+"-seam",seam,scene==1 ? new Vector3(450,360,-80) : new Vector3(-80,360,450));
            }
            yield return Photos(suffix,centre,new Vector3(0,490,-630));
            Destroy(go);
            yield return null;
            if(scene!=0) yield return SceneManager.UnloadSceneAsync(scene);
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
            builds.Add("id,factory_ms");
            var factory=WorldStreamer.KtlRootFactory;
            WorldStreamer.KtlRootFactory=(id,data)=>{
                var watch=Clock.StartNew();
                var tile=factory(id,data);
                watch.Stop();
                builds.Add(FormattableString.Invariant($"{id},{watch.Elapsed.TotalMilliseconds:F3}"));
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
            else yield return Traverse(Array.IndexOf(args,"-seams")>=0);
            File.WriteAllLines(Path.Combine(folder,"builds.csv"),builds);
            for(int i=0;i<15;i++) yield return null;
            Application.Quit(0);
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
            stream.Init(new TileGraph(new TileGraphData{tiles=tiles}),0,neighbour);
            cam.transform.rotation=Quaternion.Euler(25,180,0);
            cam.transform.position=new Vector3(0,130,0);
            for(int i=0;i<90;i++) yield return null;
            int step=0;
            double start=Time.realtimeSinceStartupAsDouble;
            // WORKING_VALUE accelerated camera path. Wait 80 m before an unready boundary.
            for(int distance=0;distance<=12288;)
            {
                int next=Math.Min(6,(distance+1024)/2048+1);
                var state=stream.Policy.StateOf(next);
                if(state==TileState.Ready && ready.Add(next) && inspect)
                    yield return ProbeEdge(stream,next);
                cam.transform.position=new Vector3((float)(761611-stream.AnchorX),
                    (float)(245-stream.AnchorZ),(float)(581887-distance-stream.AnchorY));
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                long bytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                frames.Add(((now-start)*1000,bytes,stream.Policy.Current,next,state));
                step++;
                start=now;
                if(distance<next*2048-1104 || state==TileState.Ready) distance+=8;
                if(step>=12000 || stream.Policy.IsUnavailable(next)) break;
            }
            for(int i=0;i<600 && stream.Policy.Current!=6;i++) yield return null;
            if(inspect) File.WriteAllLines(Path.Combine(folder,"cameras.txt"),shots);
            else using(var csv=File.CreateText(Path.Combine(folder,"frames.csv")))
            {
                csv.WriteLine("step,ms,allocated_bytes,current,next,state");
                int index=0;
                foreach(var f in frames)
                    csv.WriteLine(FormattableString.Invariant($"{index++},{f.ms:F4},{f.bytes},{f.current},{f.next},{f.state}"));
            }
            File.WriteAllText(Path.Combine(folder,"stream.txt"),$"ready={ready.Count} loads={stream.LoadCount} unloads={stream.UnloadCount} rebases={stream.RebaseCount} current={stream.Policy.Current}");
        }
    }
}

