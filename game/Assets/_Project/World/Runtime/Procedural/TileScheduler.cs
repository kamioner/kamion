using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TileLab
{
    // One instance per generation, main thread only. Submit completed jobs in
    // stable driving lane / view / detail order. Keep the staging root private
    // until Ready. Call Tick once per Update, including while retiring a tile.
    public sealed class TileScheduler
    {
        public const double BudgetMs = 3.0; // WORKING_VALUE
        // Flush after a whole KTL1 patch so no shared triangles are cut.
        public const int TerrainFlushVertices = 2048; // WORKING_VALUE
        const double TargetFraction = 0.85; // WORKING_VALUE, leave room for variance

        public enum Phase
        {
            Create, Vertices, Triangles, Normals, UV, Tangents, Upload,
            Cook, Attach, Collider, Cancel, Release, Tick
        }

        public readonly struct Sample
        {
            public readonly int Frame, Part;
            public readonly Phase Stage;
            public readonly double Milliseconds;
            public Sample(int frame, int part, Phase stage, double ms)
            {
                Frame = frame;
                Part = part;
                Stage = stage;
                Milliseconds = ms;
            }
        }

        sealed class Part
        {
            public int Id;
            public List<Vector3> Points;
            public List<Vector3> Normals;
            public List<Vector2> Uvs;
            public List<Color32> Colors;
            public List<int> Indices;
            public Material Material;
            public bool Solid;
            public Mesh Mesh;
            public GameObject Node;
            public MeshCollider Collider;
            public Phase Next;
        }

        readonly Transform root;
        readonly Queue<Part> pending = new();
        readonly Stack<Part> attached = new();
        readonly List<Sample> trace = new();
        readonly double[] previous = new double[(int)Phase.Tick];
        int serial, frame;
        bool cancelled, sealedInput;

        public TileScheduler(Transform stagingRoot)
        {
            root = stagingRoot ? stagingRoot : throw new ArgumentNullException(nameof(stagingRoot));
        }

        public IReadOnlyList<Sample> Trace => trace;
        public int Overruns { get; private set; }
        public bool Busy => pending.Count != 0 || (cancelled && attached.Count != 0);
        public bool Ready => sealedInput && !cancelled && !Busy;
        public bool Cancelled => cancelled;

        // Transfer ownership of one independent mesh chunk. Never clear/reuse
        // its lists after submission. Native mesh calls cannot be preempted.
        public void Enqueue(List<Vector3> points, List<int> indices, Material material, bool solid,
            List<Vector2> uvs = null, List<Color32> colors = null, List<Vector3> normals = null)
        {
            if (sealedInput || cancelled) throw new InvalidOperationException();
            if (points.Count == 0) return;
            pending.Enqueue(new Part { Id = ++serial, Points = points, Indices = indices,
                Uvs = uvs, Colors = colors, Normals = normals, Material = material, Solid = solid });
        }

        public void Seal() => sealedInput = true;

        static double Elapsed(long start) =>
            (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        // Invalidate immediately. The caller retains the root and shared library
        // until Busy is false. Jobs upstream remain owned by the producer.
        public void Cancel()
        {
            if (cancelled) return;
            long start = Stopwatch.GetTimestamp();
            cancelled = true;
            trace.Add(new Sample(frame, 0, Phase.Cancel, Elapsed(start)));
        }

        public void Tick(double budgetMs = BudgetMs)
        {
            if (!(budgetMs > 0) || double.IsInfinity(budgetMs))
                throw new ArgumentOutOfRangeException(nameof(budgetMs));
            if (!Busy) return;
            long start = Stopwatch.GetTimestamp();
            frame++;
            bool first = true;
            try
            {
                while (Busy)
                {
                    bool retiring = cancelled && attached.Count != 0;
                    Part part = retiring ? attached.Peek() : pending.Peek();
                    Phase stage = cancelled ? Phase.Release : part.Next;
                    // Always allow one atomic operation for forward progress.
                    if (!first && Elapsed(start) + previous[(int)stage] >= budgetMs * TargetFraction) break;
                    first = false;
                    long begin = Stopwatch.GetTimestamp();
                    try
                    {
                        if (cancelled)
                        {
                            Release(part);
                            if (retiring) attached.Pop();
                            else pending.Dequeue();
                        }
                        else if (Advance(part))
                        {
                            attached.Push(pending.Dequeue());
                        }
                    }
                    finally
                    {
                        double ms = previous[(int)stage] = Elapsed(begin);
                        trace.Add(new Sample(frame, part.Id, stage, ms));
                    }
                }
            }
            catch
            {
                Cancel();
                throw;
            }
            finally
            {
                double ms = Elapsed(start);
                if (ms > budgetMs) Overruns++;
                trace.Add(new Sample(frame, 0, Phase.Tick, ms));
            }
        }

        bool Advance(Part p)
        {
            switch (p.Next)
            {
                case Phase.Create:
                    p.Mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    break;
                case Phase.Vertices:
                    p.Mesh.SetVertices(p.Points);
                    if (p.Colors != null && p.Colors.Count == p.Points.Count)
                    {
                        p.Mesh.SetColors(p.Colors);
                        p.Colors = null;
                    }
                    break;
                case Phase.Triangles:
                    p.Mesh.SetTriangles(p.Indices, 0);
                    p.Indices = null;
                    break;
                case Phase.Normals:
                    if (p.Normals != null && p.Normals.Count == p.Points.Count)
                    {
                        p.Mesh.SetNormals(p.Normals);
                        p.Normals = null;
                    }
                    else p.Mesh.RecalculateNormals();
                    break;
                case Phase.UV:
                    if (p.Uvs != null && p.Uvs.Count == p.Points.Count)
                    {
                        p.Mesh.SetUVs(0, p.Uvs);
                        p.Uvs = null;
                    }
                    else
                    {
                        var uv = new Vector2[p.Points.Count];
                        for (int i = 0; i < uv.Length; i++)
                        {
                            Vector3 v = p.Points[i];
                            uv[i] = new Vector2(v.x + v.y, v.z + v.y) * 0.2f;
                        }
                        p.Mesh.uv = uv;
                    }
                    p.Points = null;
                    break;
                case Phase.Tangents:
                    p.Mesh.RecalculateTangents();
                    break;
                case Phase.Upload:
                    p.Mesh.UploadMeshData(false);
                    p.Next = p.Solid ? Phase.Cook : Phase.Attach;
                    return false;
                case Phase.Cook:
                    Physics.BakeMesh(p.Mesh.GetEntityId(), false);
                    break;
                case Phase.Attach:
                    p.Node = new GameObject(p.Material.name);
                    p.Node.transform.SetParent(root, false);
                    p.Node.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                    p.Node.AddComponent<MeshRenderer>().sharedMaterial = p.Material;
                    if (!p.Solid) return true;
                    break;
                case Phase.Collider:
                    p.Collider = p.Node.AddComponent<MeshCollider>();
                    p.Collider.sharedMesh = p.Mesh;
                    return true;
                default:
                    throw new InvalidOperationException();
            }
            p.Next++;
            return false;
        }

        static void Release(Part p)
        {
            if (p.Collider) p.Collider.sharedMesh = null;
            if (p.Node)
            {
                p.Node.SetActive(false);
                DestroyOwned(p.Node);
            }
            if (p.Mesh) DestroyOwned(p.Mesh);
        }

        static void DestroyOwned(Object owned)
        {
            if (Application.isPlaying) Object.Destroy(owned);
            else Object.DestroyImmediate(owned);
        }
    }
}
