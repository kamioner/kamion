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
        bool Due => slice.Elapsed.TotalMilliseconds >= TileScheduler.BudgetMs * .35; // WORKING_VALUE
        double worst;
        int frames;

        string stage;
        string worstStage;
        readonly Dictionary<string,double> peaks = new();
        object Pause()
        {
            double elapsed = slice.Elapsed.TotalMilliseconds;
            if (elapsed>worst) { worst = elapsed; worstStage = stage; }
            if (!peaks.TryGetValue(stage,out double peak) || elapsed>peak) peaks[stage]=elapsed;
            frames++;
            slice.Reset();
            return null;
        }

        Material shoulder, white, parcelGround, curb, ditchGrass;
        Texture2D parcels;

        void OnDestroy()
        {
            if (shoulder != null) Destroy(shoulder);
            if (curb != null) Destroy(curb);
            if (white != null) Destroy(white);
            if (parcelGround != null) Destroy(parcelGround);
            if (ditchGrass != null) Destroy(ditchGrass);
            if (parcels != null) Destroy(parcels);
        }

        Material Detail(Color tint)
        {
            var mat = new Material(road);
            if (mat.HasProperty("_Tint"))
            {
                mat.SetColor("_Tint",tint);
                mat.SetTexture("_BaseMap",Texture2D.whiteTexture);
            }
            else { mat.color = tint; mat.mainTexture = null; }
            return mat;
        }

        static Geometry Submit(TileScheduler queue, Geometry part, Material material, bool solid)
        {
            queue.Enqueue(
                part.points, part.indices, material, solid,
                part.uvs.Count == part.points.Count ? part.uvs : null,
                part.colors.Count == part.points.Count ? part.colors : null,
                part.normals.Count == part.points.Count ? part.normals : null);
            return new Geometry();
        }

        IEnumerator Generate(BinaryReader input, bool profiles, bool detailed=false, bool inlets=false)
        {
            slice.Start();
            stage = "road";
            var queue = new TileScheduler(transform);
            int edges = input.ReadInt32();
            var g = new Geometry();
            var gravel = new Geometry();
            var paint = new Geometry();
            var dirt = new Geometry();
            var ruralChains = detailed ? new List<Geometry.RuralChain>() : null;
            var otherSegments = detailed ? new List<Vector2[]>() : null;
            // Neutral crushed-stone grey-tan (WORKING_VALUE, aligned with stage 1-2 scene shoulder).
            shoulder = profiles ? Detail(new Color(.60f,.57f,.52f)) : null;
            white = profiles ? Detail(new Color(.83f,.82f,.75f)) : null;
            for (int i=0; i<edges; i++)
            {
                int flags = profiles ? input.ReadByte() : 0;
                int kind = flags & 3;
                var surface = kind==3 ? dirt : g;
                surface.Road(input,kind==1 || kind==2 || (inlets && kind==3) ? gravel : null,
                    kind==1 || (flags & 16)!=0 ? paint : null,detailed ? flags : 0,
                    ruralChains, otherSegments);
                if (Due) { yield return Pause(); slice.Start(); }
                if (g.points.Count >= 2048) g = Submit(queue,g,road,true);
                if (Due) { yield return Pause(); slice.Start(); }
                if (gravel.points.Count >= 4096) gravel = Submit(queue,gravel,shoulder,false);
                if (Due) { yield return Pause(); slice.Start(); }
                if (paint.points.Count >= 4096) paint = Submit(queue,paint,white,false);
                if (Due) { yield return Pause(); slice.Start(); }
            }
            if (detailed)
            {
                stage = "junctions";
                int junctions = input.ReadUInt16();
                for (int i=0; i<junctions; i++)
                {
                    g.Junction(input);
                    if (Due) { yield return Pause(); slice.Start(); }
                }
                int islands = input.ReadUInt16();
                int inletCurbs = 0;
                if (islands>0 || inlets)
                {
                    curb = Detail(inlets ? new Color(.68f,.66f,.62f) : new Color(.56f,.54f,.50f)); // WORKING_VALUE
                    var rim = new Geometry();
                    for (int i=0; i<islands; i++)
                    {
                        rim.Junction(input,true);
                        if (Due) { yield return Pause(); slice.Start(); }
                    }
                    if (inlets)
                    {
                        inletCurbs = input.ReadUInt16();
                        for (int i=0; i<inletCurbs; i++)
                        {
                            rim.Junction(input,true);
                            if (Due) { yield return Pause(); slice.Start(); }
                        }
                    }
                    if (rim.points.Count>0) Submit(queue,rim,curb,false);
                }
                int dashes = input.ReadUInt16();
                for (int i=0; i<dashes; i++) paint.Junction(input);
                Debug.Log($"KTL junctions={junctions} islands={islands} inletCurbs={inletCurbs} dashParts={dashes}");
                Submit(queue,dirt,shoulder,true);
                yield return Pause();
                slice.Start();
                stage = "parcel-mask";
                int length = input.ReadInt32();
                int size = length==897*897 ? 897 : 513;
                if (length!=size*size) throw new InvalidDataException("Parcel size");
                var pixels = input.ReadBytes(length);
                if (pixels.Length!=length) throw new EndOfStreamException();
                yield return Pause(); slice.Start();
                stage = "parcel-create";
                if (ground.HasProperty("_Parcels"))
                {
                    parcels = new Texture2D(size,size,TextureFormat.R8,false,true);
                    yield return Pause(); slice.Start();
                    stage = "parcel-upload";
                    parcels.LoadRawTextureData(pixels);
                    parcels.Apply(false,true);
                    parcels.wrapMode=TextureWrapMode.Clamp;
                    yield return Pause(); slice.Start();
                    stage = "parcel-material";
                    ground=parcelGround=new Material(ground);
                    ground.SetTexture("_Parcels",parcels);
                    ground.SetFloat("_UseParcels",1);
                    ditchGrass=new Material(ground);
                    ditchGrass.SetFloat("_UseParcels",0);
                    if (ditchGrass.HasProperty("_UseGrass")) ditchGrass.SetFloat("_UseGrass",1);
                }
                else if (ground.HasProperty("_UseGrass"))
                {
                    ditchGrass=new Material(ground);
                    ditchGrass.SetFloat("_UseParcels",0);
                    ditchGrass.SetFloat("_UseGrass",1);
                }
                else ditchGrass=ground;
            }
            yield return Pause(); slice.Start();
            stage = "road-submit";
            g = Submit(queue,g,road,true);
            yield return Pause();
            slice.Start();
            gravel = Submit(queue,gravel,shoulder,false);
            yield return Pause();
            slice.Start();
            paint = Submit(queue,paint,white,false);
            yield return Pause();
            slice.Start();
            stage = "road-mesh";
            while (queue.Busy)
            {
                queue.Tick(TileScheduler.BudgetMs*.4);
                yield return Pause();
                slice.Start();
            }
            stage = "decode";
            var steps = new int[1024];
            var offsets = new int[1024];
            var bytes = new byte[1024*33*33*2];
            int sampleCount = 0;
            for (int k=0; k<1024; k++)
            {
                offsets[k] = sampleCount;
                steps[k] = input.ReadByte();
                if (steps[k]!=2 && steps[k]!=8) throw new InvalidDataException("NMT spacing");
                int w = 64/steps[k]+1;
                if (input.Read(bytes,sampleCount*2,w*w*2)!=w*w*2) throw new EndOfStreamException();
                sampleCount += w*w;
                if (Due) { yield return Pause(); slice.Start(); }
            }
            yield return Pause();
            slice.Start();
            using var cover = profiles ? new NativeArray<byte>(input.ReadBytes(sampleCount),Allocator.Persistent) : default;
            if (Due) { yield return Pause(); slice.Start(); }
            using var src = new NativeArray<ushort>(sampleCount,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            NativeArray<byte>.Copy(bytes,0,src.Reinterpret<byte>(2),0,sampleCount*2);
            using var nativeSteps = new NativeArray<int>(steps,Allocator.Persistent);
            using var nativeOffsets = new NativeArray<int>(offsets,Allocator.Persistent);
            var grid = new TerrainJobs.Grid {
                filteredCover=detailed, steps=nativeSteps, offsets=nativeOffsets, samples=src, columns=32, rows=32,
                northWest=new Vector3(-1024,0,1024), unitsPerMetre=1
            };
            yield return Pause();
            slice.Start();
            List<RoadJobs.Footprint>[] patchFootprints = null;
            var ditch = new Geometry();
            var flange = new Geometry();
            var cutTerrain = new Geometry();
            int totalFootprints = 0;
            if (detailed && ruralChains != null && ruralChains.Count > 0)
            {
                stage = "ditch";
                var allFootprints = new List<RoadJobs.Footprint>();
                for (int i = 0; i < ruralChains.Count; i++)
                {
                    Geometry.BuildRuralDitch(ruralChains[i], grid, otherSegments, ditch, allFootprints);
                    if (ditch.points.Count >= 2048) ditch = Submit(queue, ditch, ditchGrass, false);
                    if (Due) { yield return Pause(); slice.Start(); }
                }
                ditch = Submit(queue, ditch, ditchGrass, false);
                totalFootprints = allFootprints.Count;
                patchFootprints = new List<RoadJobs.Footprint>[1024];
                for (int i = 0; i < allFootprints.Count; i++)
                {
                    var fp = allFootprints[i];
                    float minX = Mathf.Min(Mathf.Min(fp.left0.x, fp.left1.x), Mathf.Min(fp.right0.x, fp.right1.x)) - 0.5f;
                    float maxX = Mathf.Max(Mathf.Max(fp.left0.x, fp.left1.x), Mathf.Max(fp.right0.x, fp.right1.x)) + 0.5f;
                    float minZ = Mathf.Min(Mathf.Min(fp.left0.z, fp.left1.z), Mathf.Min(fp.right0.z, fp.right1.z)) - 0.5f;
                    float maxZ = Mathf.Max(Mathf.Max(fp.left0.z, fp.left1.z), Mathf.Max(fp.right0.z, fp.right1.z)) + 0.5f;
                    int px0 = Mathf.Clamp(Mathf.FloorToInt((minX + 1024f) / 64f), 0, 31);
                    int px1 = Mathf.Clamp(Mathf.FloorToInt((maxX + 1024f) / 64f), 0, 31);
                    int py0 = Mathf.Clamp(Mathf.FloorToInt((1024f - maxZ) / 64f), 0, 31);
                    int py1 = Mathf.Clamp(Mathf.FloorToInt((1024f - minZ) / 64f), 0, 31);
                    for (int py = py0; py <= py1; py++)
                    for (int px = px0; px <= px1; px++)
                    {
                        int p = py * 32 + px;
                        (patchFootprints[p] ??= new List<RoadJobs.Footprint>()).Add(fp);
                    }
                    if ((i & 63) == 63 && Due) { yield return Pause(); slice.Start(); }
                }
                yield return Pause();
                slice.Start();
            }
            stage = "terrain";
            double longest = 0;
            int cutPatches = 0;
            for (int k=0; k<1024;)
            {
                int first = k;
                bool cut = patchFootprints != null && patchFootprints[first] != null;
                if (cut)
                {
                    k++;
                }
                else
                {
                    do { k++; } while (k<1024 && (patchFootprints == null || patchFootprints[k] == null) && offsets[k]-offsets[first]<TileScheduler.TerrainFlushVertices);
                }
                var data = Mesh.AllocateWritableMeshData(1);
                bool published = false;
                try
                {
                    var job = TerrainJobs.Schedule(grid,first,k-first,data[0],cover);
                    try
                    {
                        JobHandle.ScheduleBatchedJobs();
                        if (!job.IsCompleted || Due) { yield return Pause(); slice.Start(); }
                        while (!job.IsCompleted) { yield return Pause(); slice.Start(); }
                    }
                    finally { job.Complete(); }
                    if (cut)
                    {
                        Geometry.EmitCutTerrain(data[0], grid, patchFootprints[first], cutTerrain, flange);
                        cutPatches++;
                        if (cutTerrain.points.Count >= 2048) cutTerrain = Submit(queue, cutTerrain, ground, false);
                        if (flange.points.Count >= 2048) flange = Submit(queue, flange, ditchGrass, false);
                    }
                    else
                    {
                        var mesh = new Mesh();
                        TerrainJobs.Publish(data,mesh,ref longest);
                        published = true;
                        var patch = new GameObject("NMT");
                        patch.transform.SetParent(transform,false);
                        patch.AddComponent<MeshFilter>().sharedMesh = mesh;
                        patch.AddComponent<MeshRenderer>().sharedMaterial = ground;
                    }
                }
                finally { if (!published) data.Dispose(); }
                if (Due) { yield return Pause(); slice.Start(); }
            }
            if (detailed)
            {
                cutTerrain = Submit(queue, cutTerrain, ground, false);
                flange = Submit(queue, flange, ditchGrass, false);
                ditch = Submit(queue, ditch, ditchGrass, false);
                Debug.Log($"KTL ditch chains={ruralChains?.Count ?? 0} footprints={totalFootprints} cutPatches={cutPatches}");
            }
            Debug.Log($"KTL terrain publish max_ms={longest:F4}");
            yield return Pause();
            slice.Start();
            stage = "buildings";
            var roofs = new Geometry();
            int houses = input.ReadInt32();
            for (int i=0; i<houses; i++)
            {
                g.House(input,roofs);
                if (g.points.Count>=2048) g = Submit(queue,g,wall,true);
                if (Due) { yield return Pause(); slice.Start(); }
            }
            g = Submit(queue,g,wall,true);
            yield return Pause(); slice.Start();
            Submit(queue,roofs,roof,false);
            yield return Pause();
            slice.Start();
            queue.Seal();
            stage = "building-mesh";
            while (queue.Busy)
            {
                queue.Tick(TileScheduler.BudgetMs*.4);
                yield return Pause();
                slice.Start();
            }
            stage = "instances";
            var ids = new Dictionary<string,int>();
            for (int i=0; i<library.prototypes.Length; i++) ids[library.prototypes[i].name]=i;
            int groups = input.ReadInt32(), skipped = 0;
            var runs = new List<PointRenderer.PointRun>(groups);
            var matrices = new List<Matrix4x4>((int)((input.BaseStream.Length-input.BaseStream.Position)/10));
            for (int i=0; i<groups; i++)
            {
                if (Due) { yield return Pause(); slice.Start(); }
                int x=input.ReadByte(), y=input.ReadByte(), len=input.ReadByte(), n=input.ReadUInt16();
                string model = System.Text.Encoding.UTF8.GetString(input.ReadBytes(len));
                if (!ids.TryGetValue(model,out int id))
                {
                    skipped += n;
                    input.BaseStream.Seek(10*n,SeekOrigin.Current);
                    continue;
                }
                runs.Add(new PointRenderer.PointRun(x*32+y,id,n));
                float unit = model.StartsWith("tree_",StringComparison.Ordinal)
                    ? Mathf.Max(.1f,library.prototypes[id].lods[0].bounds.size.y) : 0;
                for (int j=0; j<n; j++)
                {
                    if ((j & 127)==127 && Due) { yield return Pause(); slice.Start(); }
                    var pos = Geometry.Point(input);
                    var rot = Quaternion.Euler(0,-input.ReadUInt16()*0.005729578f,0);
                    var h = input.ReadUInt16()*0.01f;
                    var scale = h > 0 && unit > 0 ? h/unit : 1f;
                    if (unit > 0) pos.y = GroundY(grid, pos.x, pos.z) - .12f; // WORKING_VALUE, sink trunk into visual KTL ground
                    matrices.Add(Matrix4x4.TRS(pos,rot,Vector3.one*scale));
                }
                if (Due) { yield return Pause(); slice.Start(); }
            }
            yield return Pause(); slice.Start();
            stage = "instance-bounds";
            WorldInstanceSet set = null;
            foreach (var _ in PointRenderer.BuildSlices(library,runs,matrices.ToArray(),value => set=value))
                if (Due) { yield return Pause(); slice.Start(); }
            yield return Pause(); slice.Start();
            stage = "instance-publish";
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

        // Visual NMT of this tile, including the laboratory ditch. Wheels keep ContactStrip.
        static float GroundY(TerrainJobs.Grid grid, float east, float north)
        {
            float fx = Mathf.Clamp(east + 1024f, 0f, 2047f);
            float fz = Mathf.Clamp(1024f - north, 0f, 2047f);
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
            float u = fx - x0, v = fz - z0;
            float h00 = grid.Height(x0, z0), h10 = grid.Height(x0 + 1, z0);
            float h01 = grid.Height(x0, z0 + 1), h11 = grid.Height(x0 + 1, z0 + 1);
            return (h00 * (1f - u) + h10 * u) * (1f - v) + (h01 * (1f - u) + h11 * u) * v;
        }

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
            uint magic=input.ReadUInt32();
            if (magic!=0x314c544b && magic!=0x514c544b && magic!=0x524c544b && magic!=0x534c544b) throw new InvalidDataException();
            if (before)
            {
                yield return SceneManager.LoadSceneAsync(1,LoadSceneMode.Additive);
                var root = FindAnyObjectByType<WorldRegionRoot>();
                foreach (Transform child in root.transform)
                    if (child.name.StartsWith("Chunk_",StringComparison.Ordinal)) child.gameObject.SetActive(true);
                root.GetComponent<WorldInstances>().enabled = true;
                input.BaseStream.Seek(-72,SeekOrigin.End);
            }
            else yield return Generate(input,magic!=0x314c544b,magic==0x524c544b || magic==0x534c544b,magic==0x534c544b);
            total.Stop();

            var stats = new List<string> { FormattableString.Invariant($"load_ms={total.Elapsed.TotalMilliseconds:F3} max_slice_ms={worst:F3} stage={worstStage} yields={frames} load_peak_bytes={Peak()}") };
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
