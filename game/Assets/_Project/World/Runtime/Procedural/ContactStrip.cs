using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;

namespace TileLab
{
    // One static strip per streamed tile. Build off-thread, attach and detach on the main thread.
    public sealed class ContactStrip : IDisposable
    {
#if UNITY_EDITOR
        public static int ProbeBend(int folded)
        {
            // WORKING_VALUE synthetic bend. Both halves own only their intervals.
            var rows=new ContactStrip.Point[15];
            for(int j=0;j<3;j++)
            for(int k=0;k<5;k++)
            {
                int x=new[]{-375,-300,0,300,375}[k];
                rows[j*5+k]=new ContactStrip.Point(x+(j==2?100:0),
                    k==0?96:k==4?93:100,500*j-x*j/10);
            }
            ContactStrip Build() => new ContactStrip(new[]{
                new ContactStrip.Part(1,0,new ArraySegment<ContactStrip.Point>(rows,0,10).ToArray()),
                new ContactStrip.Part(1,1,new ArraySegment<ContactStrip.Point>(rows,5,10).ToArray())});
            if (folded>=0) rows[5+folded]=rows[7];
            using var strip=Build();
            return strip.TriangleCount;
        }
#endif

        // Shared simulation origin in cm (E,U,N), including grade, crown and shoulder fall.
        // The profile sampler supplies identical border rows on both tiles, rounded to even.
        public readonly struct Point
        {
            public readonly int E, U, N;
            public Point(int east, int up, int north) => (E, U, N) = (east, up, north);
            internal Vector3 Metres => new Vector3(E / 100f, U / 100f, N / 100f);
        }

        public readonly struct Part
        {
            public readonly ulong Id;
            public readonly int Index;
            // Owned intervals only. Rows run from left shoulder through left edge,
            // crown and right edge to right shoulder, looking along increasing station.
            public readonly Point[] Rows;
            public Part(ulong id, int index, Point[] rows) => (Id, Index, Rows) = (id, index, rows);
        }

        const int Width = 5;
        // WORKING_VALUE chunk sizes keep each staged upload step inside KtlFrame.LimitMs (4 ms).
        const int VertexChunk = 8192;
        const int IndexChunk = 16384;
        readonly Vector3[] vertices;
        readonly int[] triangles;
        Mesh mesh;
        MeshCollider surface;
        BoxCollider[] objects;
        bool attached, disposed;

        public int VertexCount => vertices.Length;
        public int TriangleCount => triangles.Length / 3;

        // Worker snapshot before Geometry.Publish clears each batch. Use the same
        // diagonals, clipped triangles and apron elevations in PhysX and rendering.
        internal ContactStrip(System.Collections.Generic.List<(Geometry mesh,bool gravel)> batches)
        {
            int v=0,t=0;
            foreach(var batch in batches)
            {
                v=checked(v+batch.mesh.points.Count);
                t=checked(t+batch.mesh.indices.Count);
            }
            vertices=new Vector3[v];
            triangles=new int[t];
            v=t=0;
            foreach(var batch in batches)
            {
                var g=batch.mesh;
                g.points.CopyTo(vertices,v);
                foreach(int i in g.indices) triangles[t++]=v+i;
                v+=g.points.Count;
            }
        }

        public ContactStrip(Part[] completed)
        {
            var parts = (Part[])completed.Clone();
            Array.Sort(parts, (a, b) => a.Id == b.Id ? a.Index.CompareTo(b.Index) : a.Id.CompareTo(b.Id));
            int count = 0, indices = 0;
            for (int i = 0; i < parts.Length; ++i)
            {
                var part = parts[i];
                if (i > 0 && parts[i-1].Id == part.Id && parts[i-1].Index == part.Index)
                    throw new ArgumentException("Duplicate contact part");
                if (part.Rows == null || part.Rows.Length < 2 * Width || part.Rows.Length % Width != 0)
                    throw new ArgumentException("Incomplete contact profile");
                checked
                {
                    count += part.Rows.Length;
                    indices += (part.Rows.Length / Width - 1) * (Width - 1) * 6;
                }
            }

            vertices = new Vector3[count];
            triangles = new int[indices];
            int v = 0, t = 0;
            foreach (var part in parts)
            {
                int start = v;
                foreach (var p in part.Rows) vertices[v++] = p.Metres;
                for (int row = start; row < v - Width; row += Width)
                for (int column = 0; column < Width - 1; ++column)
                {
                    int a = row + column, b = a + Width;
                    // A missing or tapering shoulder may collapse at either station.
                    bool shoulder = column == 0 || column == Width - 2;
                    if (!shoulder || !vertices[b].Equals(vertices[b + 1]))
                        AddTriangle(a, b, b + 1, ref t);
                    if (!shoulder || !vertices[a].Equals(vertices[a + 1]))
                        AddTriangle(a, b + 1, a + 1, ref t);
                }
            }
            if (t != indices) Array.Resize(ref triangles, t);
        }

        void AddTriangle(int a, int b, int c, ref int t)
        {
            var ab = vertices[b] - vertices[a];
            var ac = vertices[c] - vertices[a];
            if (ab.z * (double)ac.x <= ab.x * (double)ac.z)
                throw new ArgumentException("Folded or degenerate contact profile");
            triangles[t++] = a;
            triangles[t++] = b;
            triangles[t++] = c;
        }

        // Diagnostic only. SHA-256 of the actual mesh inputs, before PhysX cooking.
        public byte[] BufferHash()
        {
            using var sha = SHA256.Create();
            using var stream = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write);
            using var writer = new BinaryWriter(stream);
            writer.Write(vertices.Length);
            foreach (var v in vertices)
            {
                writer.Write(v.x);
                writer.Write(v.y);
                writer.Write(v.z);
            }
            writer.Write(triangles.Length);
            foreach (int i in triangles) writer.Write(i);
            stream.FlushFinalBlock();
            return sha.Hash;
        }

        // Dedicated static root in the shared frame. Boxes are borrowed, initially disabled,
        // from physics-flagged instances only. No terrain collider or renderer is created.
        // Each yield is one publication step. Vertex/index ranges upload through
        // SetVertexBufferData / SetIndexBufferData so no single step applies the whole mesh.
        internal IEnumerable<int> PrepareMeshStages()
        {
            if (disposed) throw new InvalidOperationException();
            if (mesh || vertices.Length == 0) yield break;
            var target = new Mesh { name = "KTL contact", indexFormat = IndexFormat.UInt32 };
            bool applied = false;
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds
                | MeshUpdateFlags.DontValidateIndices
                | MeshUpdateFlags.DontNotifyMeshUsers;
            try
            {
                target.SetVertexBufferParams(vertices.Length,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3));
                yield return 0;

                var low = vertices[0];
                var high = vertices[0];
                for (int offset = 0; offset < vertices.Length; offset += VertexChunk)
                {
                    if (disposed) throw new InvalidOperationException();
                    int count = Math.Min(VertexChunk, vertices.Length - offset);
                    target.SetVertexBufferData(vertices, offset, offset, count, 0, flags);
                    int end = offset + count;
                    for (int i = offset; i < end; i++)
                    {
                        low = Vector3.Min(low, vertices[i]);
                        high = Vector3.Max(high, vertices[i]);
                    }
                    yield return 0;
                }

                target.SetIndexBufferParams(triangles.Length, IndexFormat.UInt32);
                yield return 0;

                for (int offset = 0; offset < triangles.Length; offset += IndexChunk)
                {
                    if (disposed) throw new InvalidOperationException();
                    int count = Math.Min(IndexChunk, triangles.Length - offset);
                    target.SetIndexBufferData(triangles, offset, offset, count, flags);
                    yield return 0;
                }

                if (disposed) throw new InvalidOperationException();
                var bounds = new Bounds((low + high) * 0.5f, high - low);
                target.subMeshCount = 1;
                target.SetSubMesh(0, new SubMeshDescriptor(0, triangles.Length, MeshTopology.Triangles)
                {
                    bounds = bounds,
                    vertexCount = vertices.Length
                }, flags);
                target.bounds = bounds;
                mesh = target;
                applied = true;
            }
            finally
            {
                if (!applied && target)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(target);
                    else UnityEngine.Object.DestroyImmediate(target);
                }
            }
        }

        internal Mesh PrepareMesh()
        {
            if (disposed) throw new InvalidOperationException();
            if (!mesh && vertices.Length != 0)
                foreach (var _ in PrepareMeshStages()) { }
            return mesh;
        }

        public void Attach(GameObject root, BoxCollider[] proxies, Vector3 focus, float radius)
        {
            foreach (var _ in AttachStages(root, proxies, focus, radius)) { }
        }

        // Streaming path: AddComponent and sharedMesh are separate publication steps.
        // Cook must already have baked the mesh so sharedMesh does not recook on this step.
        internal IEnumerable<int> AttachStages(GameObject root, BoxCollider[] proxies, Vector3 focus, float radius)
        {
            if (disposed || attached) throw new InvalidOperationException();
            if (!root || root.GetComponent<Collider>() || root.GetComponentInParent<Rigidbody>())
                throw new ArgumentException("Expected an empty static collision root");
            foreach (var box in proxies)
                if (!box || box.enabled) throw new ArgumentException("Expected disabled object proxies");
            objects = (BoxCollider[])proxies.Clone();
            attached = true;
            bool ok = false;
            try
            {
                if (vertices.Length != 0)
                {
                    if (!mesh)
                        foreach (var step in PrepareMeshStages()) yield return step;
                    surface = root.AddComponent<MeshCollider>();
                    yield return 0;
                    surface.sharedMesh = mesh;
                    yield return 0;
                }
                Refresh(focus, radius);
                ok = true;
            }
            finally
            {
                if (!ok) Dispose();
            }
        }

        // Call before the physics step. Include the whole rig and stopping margin in radius.
        public void Refresh(Vector3 focus, float radius)
        {
            if (!attached || disposed) throw new InvalidOperationException();
            if (!(radius >= 0) || float.IsInfinity(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
            foreach (var box in objects)
            {
                if (!box) continue;
                // Collider.bounds is empty while disabled. Measure against the oriented box.
                var tr = box.transform;
                var local = tr.InverseTransformPoint(focus) - box.center;
                var half = box.size * 0.5f;
                var delta = new Vector3(Mathf.Max(0, Mathf.Abs(local.x) - half.x),
                                        Mathf.Max(0, Mathf.Abs(local.y) - half.y),
                                        Mathf.Max(0, Mathf.Abs(local.z) - half.z));
                bool near = Vector3.Scale(delta, tr.lossyScale).sqrMagnitude <= radius * radius;
                if (box.enabled != near) box.enabled = near;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (objects != null)
                foreach (var box in objects)
                    if (box) box.enabled = false;
            objects = null;
            if (surface)
            {
                surface.enabled = false;
                surface.sharedMesh = null;
                if (Application.isPlaying) UnityEngine.Object.Destroy(surface); else UnityEngine.Object.DestroyImmediate(surface);
            }
            if (mesh && Application.isPlaying) UnityEngine.Object.Destroy(mesh); else if (mesh) UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
