using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Rendering;
using Game.World;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Clock = System.Diagnostics.Stopwatch;

namespace TileLab
{
    public sealed class TileProbe : MonoBehaviour
    {
        public WorldInstanceSet library;
        public Material ground, road, wall, roof;
        readonly Clock slice = new();
        readonly Clock total = new();
        string output;
        bool Due => slice.Elapsed.TotalMilliseconds >= 3; // WORKING_VALUE
        double worst;
        int frames;

        object Pause()
        {
            worst = Math.Max(worst,slice.Elapsed.TotalMilliseconds);
            frames++;
            slice.Reset();
            return null;
        }

        IEnumerator Generate(BinaryReader input)
        {
            slice.Start();
            int edges = input.ReadInt32();
            var g = new Geometry();
            for (int i=0; i<edges; i++)
            {
                g.Road(input);
                if (Due) { yield return Pause(); slice.Start(); }
            }
            g.Publish(transform,road,true);
            yield return Pause();
            slice.Start();
            var steps = new int[1024];
            var offsets = new int[1024];
            var samples = new List<ushort>();
            for (int k=0; k<1024; k++)
            {
                offsets[k] = samples.Count;
                steps[k] = input.ReadByte();
                int w = 64/steps[k]+1;
                for (int i=0; i<w*w; i++) samples.Add(input.ReadUInt16());
                if (Due) { yield return Pause(); slice.Start(); }
            }
            using var src = new NativeArray<ushort>(samples.ToArray(),Allocator.Persistent);
            using var dst = new NativeArray<Vector3>(samples.Count,Allocator.Persistent);
            using var nativeSteps = new NativeArray<int>(steps,Allocator.Persistent);
            using var nativeOffsets = new NativeArray<int>(offsets,Allocator.Persistent);
            var job = new Heights { steps=nativeSteps, offsets=nativeOffsets, samples=src, vertices=dst }.Schedule(1024,8);
            try
            {
                yield return Pause();
                while (!job.IsCompleted) yield return null;
            }
            finally { job.Complete(); }
            slice.Start();
            for (int k=0; k<1024; k++)
            {
                int w = 64/steps[k]+1;
                int start = g.points.Count;
                for (int i=0; i<w*w; i++) g.points.Add(dst[offsets[k]+i]);
                for (int j=0; j<w-1; j++)
                for (int i=0; i<w-1; i++)
                {
                    int a = start+j*w+i;
                    g.indices.Add(a); g.indices.Add(a+1); g.indices.Add(a+w);
                    g.indices.Add(a+1); g.indices.Add(a+w+1); g.indices.Add(a+w);
                }
                if (g.points.Count >= 8000 || k == 1023) g.Publish(transform,ground,false);
                if (Due) { yield return Pause(); slice.Start(); }
            }
            var roofs = new Geometry();
            int houses = input.ReadInt32();
            for (int i=0; i<houses; i++)
            {
                g.House(input,roofs);
                if (Due) { yield return Pause(); slice.Start(); }
            }
            g.Publish(transform,wall,true);
            roofs.Publish(transform,roof,false);
            yield return Pause();
            slice.Start();
            var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
            set.materials = library.materials;
            set.prototypes = library.prototypes;
            set.noShadowMaterials = library.noShadowMaterials;
            var ids = new Dictionary<string,int>();
            for (int i=0; i<set.prototypes.Length; i++) ids[set.prototypes[i].name]=i;
            var cells = new List<WorldInstanceSet.Cell>();
            var runs = new List<WorldInstanceSet.Run>();
            var matrices = new List<Matrix4x4>();
            int groups = input.ReadInt32(), skipped = 0;
            for (int i=0; i<groups; i++)
            {
                int x=input.ReadByte(), y=input.ReadByte(), len=input.ReadByte(), n=input.ReadUInt16();
                string model = System.Text.Encoding.UTF8.GetString(input.ReadBytes(len));
                if (!ids.TryGetValue(model,out int id))
                {
                    skipped += n;
                    input.BaseStream.Seek(10*n,SeekOrigin.Current);
                    continue;
                }
                cells.Add(new WorldInstanceSet.Cell {
                    bounds=new Bounds(new Vector3(x*64-992,130,y*64-992),Vector3.one*110),
                    runStart=runs.Count,runCount=1 });
                runs.Add(new WorldInstanceSet.Run { prototype=id,start=matrices.Count,count=n });
                for (int j=0; j<n; j++)
                {
                    var pos = Geometry.Point(input);
                    var rot = Quaternion.Euler(0,-input.ReadUInt16()*0.005729578f,0);
                    var h = input.ReadUInt16()*0.01f;
                    var scale = h > 0 && model.StartsWith("tree_",StringComparison.Ordinal)
                        ? h/Mathf.Max(0.1f,set.prototypes[id].lods[0].bounds.size.y) : 1f;
                    matrices.Add(Matrix4x4.TRS(pos,rot,Vector3.one*scale));
                }
                if (Due) { yield return Pause(); slice.Start(); }
            }
            set.cells=cells.ToArray();
            set.runs=runs.ToArray();
            set.matrices=matrices.ToArray();
            var host = new GameObject("Points");
            host.SetActive(false);
            host.transform.SetParent(transform,false);
            host.AddComponent<WorldInstances>().set=set;
            host.SetActive(true);
            Debug.Log($"KTL instances={matrices.Count} skipped={skipped}");
            yield return Pause();
        }

        [System.Runtime.InteropServices.DllImport("psapi.dll")]
        static extern bool GetProcessMemoryInfo(IntPtr process, [System.Runtime.InteropServices.Out] ulong[] counters, int size);

        static ulong Peak()
        {
            // PROCESS_MEMORY_COUNTERS on Win64 starts with two DWORDs followed by PeakWorkingSetSize.
            var counters = new ulong[9];
            if (!GetProcessMemoryInfo(new IntPtr(-1),counters,72)) throw new IOException("GetProcessMemoryInfo");
            return counters[1];
        }

        void Update()
        {
            if (output != null && Time.realtimeSinceStartup > 180f) Application.Quit(2);
        }

        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args,"-tileLab");
            if (arg < 0) yield break;
            output = args[arg+1];
            bool before = args[arg+2]=="before";
            string prefix = Path.Combine(output,before ? "before" : "after");
            var cam = Camera.main;
            var env = FindAnyObjectByType<EnvironmentLighting>();
            var volume = FindAnyObjectByType<Volume>();
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names,"High"));
            if (!QualityProfile.Load().TryGet("High",out var tier)) throw new InvalidDataException();
            Tonemapping tm = null;
            QualityProfileApplier.Apply(tier,cam,volume,null,ref tm);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            yield return null;
            total.Start();
            using var input = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(output,"knyszyn-w.ktl"))));
            if (input.ReadUInt32()!=0x314c544b) throw new InvalidDataException();
            if (before)
            {
                yield return SceneManager.LoadSceneAsync(1,LoadSceneMode.Additive);
                var root = FindAnyObjectByType<WorldRegionRoot>();
                foreach (Transform child in root.transform)
                    if (child.name.StartsWith("Chunk_",StringComparison.Ordinal)) child.gameObject.SetActive(true);
                root.GetComponent<WorldInstances>().enabled = true;
                input.BaseStream.Seek(-72,SeekOrigin.End);
            }
            else yield return Generate(input);
            total.Stop();

            var stats = new List<string> { FormattableString.Invariant($"load_ms={total.Elapsed.TotalMilliseconds:F3} max_slice_ms={worst:F3} yields={frames} load_peak_bytes={Peak()}") };
            var times = new List<string> {"weather,camera,ms"};
            foreach (string weather in new[]{"clear","overcast"})
            {
                if (!env.SetPreset(weather)) throw new InvalidDataException(weather);
                env.Apply();
                input.BaseStream.Seek(-72,SeekOrigin.End);
                foreach (string id in new[]{"polna","fields","above"})
                {
                    cam.transform.position = transform.position + new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    float yaw = input.ReadSingle();
                    cam.transform.rotation = Quaternion.Euler(-input.ReadSingle(),yaw,0);
                    cam.fieldOfView = input.ReadSingle();
                    for (int i=0;i<45;i++) yield return null;
                    ScreenCapture.CaptureScreenshot(prefix+"-"+weather+"-"+id+".png");
                    for (int i=0;i<30;i++) yield return null;
                    for (int i=0;i<180;i++)
                    {
                        yield return null;
                        times.Add(FormattableString.Invariant($"{weather},{id},{Time.unscaledDeltaTime*1000:F4}"));
                    }
                }
            }

            stats.Add($"peak_bytes={Peak()} screen={Screen.width}x{Screen.height} gpu={SystemInfo.graphicsDeviceName}");
            File.WriteAllLines(prefix+".csv",times);
            File.WriteAllLines(prefix+".txt",stats);
            Application.Quit();
        }
    }
}



