using System;
using System.Diagnostics;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace TileLab
{
    // One publication per contiguous range. Inputs cover the whole sampling grid
    // including any halo and must remain alive and immutable until completion.
    public static class TerrainJobs
    {
        public struct Grid
        {
            [ReadOnly] public NativeArray<int> steps, offsets;
            [ReadOnly] public NativeArray<ushort> samples;
            public int columns, rows;
            public bool filteredCover;
            public int unitsPerMetre; // 1 for KTL1, 2 for half-metre samples
            public Vector3 northWest; // y = common height datum
            public int Size => 64 * unitsPerMetre;

            public int NeighbourStep(int p, int side)
            {
                switch (side)
                {
                    case 0: return p >= columns ? steps[p-columns] : steps[p];
                    case 1: return p%columns+1 < columns ? steps[p+1] : steps[p];
                    case 2: return p+columns < rows*columns ? steps[p+columns] : steps[p];
                    default: return p%columns > 0 ? steps[p-1] : steps[p];
                }
            }

            // At a shared edge sample the denser owner. Bilinear queries are
            // only used for the normal stencil between stored samples.
            public float Height(int x, int z) => Height(x,z,out _);

            public float Height(int x, int z, out int sample)
            {
                int s = Size;
                int col = Math.Min(x/s, columns-1), row = Math.Min(z/s, rows-1);
                int p = row*columns+col;
                x -= col*s;
                z -= row*s;
                if (x == 0 && col > 0 && steps[p-1] < steps[p]) { p--; x = s; }
                if (z == 0 && row > 0 && steps[p-columns] < steps[p]) { p -= columns; z = s; }
                int d = steps[p], w = s/d+1;
                int k = sample = offsets[p]+z/d*w+x/d;
                if (x%d == 0 && z%d == 0) return samples[k]*0.01f;
                int right = x == s ? 0 : 1, down = z == s ? 0 : w;
                float u = (x%d)/(float)d, v = (z%d)/(float)d;
                float a = samples[k]*(1-u)+samples[k+right]*u;
                float b = samples[k+down]*(1-u)+samples[k+down+right]*u;
                return (a*(1-v)+b*v)*0.01f;
            }
        }

        public struct Vertex
        {
            public Vector3 position, normal;
            public Color32 masks;
            public Vector2 uv;
        }

        static readonly VertexAttributeDescriptor[] Layout = {
            new(VertexAttribute.Position), new(VertexAttribute.Normal),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        // Caller owns data (one writable mesh). Complete before Publish or Dispose.
        public static JobHandle Schedule(Grid grid, int first, int count, Mesh.MeshData data, NativeArray<byte> cover = default)
        {
            if (grid.columns <= 0 || grid.rows <= 0 || (grid.unitsPerMetre != 1 && grid.unitsPerMetre != 2)
                || (long)grid.columns*grid.rows != grid.steps.Length || grid.offsets.Length != grid.steps.Length
                || first < 0 || count <= 0 || first > grid.steps.Length-count)
                throw new ArgumentOutOfRangeException(nameof(count));

            if (cover.IsCreated && (grid.columns != 32 || grid.rows != 32 || grid.unitsPerMetre != 1
                || cover.Length != grid.samples.Length))
                throw new ArgumentException("KTLQ cover requires a 2048 m tile");

            int vertices = 0, indices = 0;
            // Decoded grid is validated upstream, including halo offsets and shared corners.
            for (int p = first; p < first+count; p++)
            {
                int d = grid.steps[p];
                if (d != 2*grid.unitsPerMetre && d != 8*grid.unitsPerMetre && !(grid.unitsPerMetre == 2 && d == 1))
                    throw new ArgumentException("Invalid NMT spacing");
                int n = grid.Size/d;
                int extra = 0;
                for (int side = 0; side < 4; side++)
                    extra += n*Math.Max(0, d/grid.NeighbourStep(p,side)-1);
                vertices = checked(vertices+(n+1)*(n+1)+extra);
                indices = checked(indices+6*n*n+3*extra);
            }
            data.SetVertexBufferParams(vertices, Layout);
            data.SetIndexBufferParams(indices, IndexFormat.UInt32);
            return new Generate {
                // Older grids have no cover. Supply a valid read-only view for Jobs safety.
                cover = cover.IsCreated ? cover : grid.samples.Reinterpret<byte>(2),
                hasCover = cover.IsCreated, grid = grid, first = first, end = first+count, data = data }.Schedule();
        }

        [BurstCompile]
        struct Generate : IJob
        {
            [ReadOnly] public Grid grid;
            [ReadOnly] public NativeArray<byte> cover;
            public bool hasCover;
            public int first, end;
            public Mesh.MeshData data;

            public void Execute()
            {
                var writer = new Writer { grid = grid, cover = cover, hasCover = hasCover, vertices = data.GetVertexData<Vertex>(), indices = data.GetIndexData<int>() };
                for (int p = first; p < end; p++) writer.Patch(p);
                data.subMeshCount = 1;
                data.SetSubMesh(0, new SubMeshDescriptor(0, writer.indexCount) {
                    bounds = new Bounds((writer.low+writer.high)*0.5f, writer.high-writer.low),
                    vertexCount = writer.vertexCount
                }, MeshUpdateFlags.DontRecalculateBounds);
            }
        }

        struct Writer
        {
            public Grid grid;
            public NativeArray<byte> cover;
            public bool hasCover;
            public NativeArray<Vertex> vertices;
            public NativeArray<int> indices;
            public int vertexCount, indexCount;
            public Vector3 low, high;

            int Add(int x, int z)
            {
                int s = grid.Size;
                int l = Math.Max(0,x-1), r = Math.Min(grid.columns*s,x+1);
                int t = Math.Max(0,z-1), b = Math.Min(grid.rows*s,z+1);
                float scale = grid.unitsPerMetre;
                float dx = (grid.Height(l,z)-grid.Height(r,z))*scale/(r-l);
                float dz = (grid.Height(x,b)-grid.Height(x,t))*scale/(b-t);
                var pos = grid.northWest + new Vector3(x/scale,grid.Height(x,z,out int sample),-z/scale);
                low = vertexCount == 0 ? pos : Vector3.Min(low,pos);
                high = vertexCount == 0 ? pos : Vector3.Max(high,pos);
                vertices[vertexCount] = new Vertex {
                    position = pos, normal = new Vector3(dx,1,dz).normalized,
                    masks = hasCover ? DecodeMask(cover[sample],grid.filteredCover) : new Color32(255,0,100,0),
                    uv = new Vector2(pos.x,pos.z)*(hasCover ? 1f : .2f)
                };
                return vertexCount++;
            }

            // WorldPBR _GROUNDMASKS: clearance, forest, ADR 0334 field flag, bare ground.
            static Color32 DecodeMask(byte value, bool filtered)
            {
                if (filtered)
                {
                    int level = value >> 4;
                    return new Color32((byte)((value & 15)*17), (byte)(level==15 ? 255 : 0),
                        (byte)(level==15 ? 100 : (level*255+7)/14), 0);
                }
                int kind = value >> 6;
                return new Color32((byte)(((value & 63)*255+31)/63), (byte)(kind==3 ? 255 : 0),
                    (byte)(kind==1 ? 0 : kind==2 ? 255 : 100), 0);
            }

            void Triangle(int a, int b, int c)
            {
                indices[indexCount++] = a;
                indices[indexCount++] = b;
                indices[indexCount++] = c;
            }

            void Fan(int a, int b, int apex, int x, int z, int dx, int dz, int parts)
            {
                for (int k = 1; k < parts; k++)
                {
                    int next = Add(x+k*dx,z+k*dz);
                    Triangle(a,next,apex);
                    a = next;
                }
                Triangle(a,b,apex);
            }

            public void Patch(int p)
            {
                int d = grid.steps[p], n = grid.Size/d, w = n+1;
                int x0 = p%grid.columns*grid.Size, z0 = p/grid.columns*grid.Size;
                int start = vertexCount;
                for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++) Add(x0+i*d,z0+j*d);

                int north = grid.NeighbourStep(p,0), east = grid.NeighbourStep(p,1);
                int south = grid.NeighbourStep(p,2), west = grid.NeighbourStep(p,3);
                for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = start+j*w+i, b = a+1, c = a+w, e = c+1;
                    int x = x0+i*d, z = z0+j*d;
                    bool top = j == 0 && north < d, right = i == n-1 && east < d;
                    bool bottom = j == n-1 && south < d, left = i == 0 && west < d;
                    // Diagonal through a doubly split corner gives each triangle
                    // at most one split side, even for the 8 m / 0.5 m transition.
                    if ((top && left) || (bottom && right))
                    {
                        if (top) Fan(a,b,e,x,z,north,0,d/north);
                        else Fan(b,e,a,x+d,z,0,east,d/east);
                        if (left) Fan(c,a,e,x,z+d,0,-west,d/west);
                        else Fan(e,c,a,x+d,z+d,-south,0,d/south);
                    }
                    else
                    {
                        if (top) Fan(a,b,c,x,z,north,0,d/north);
                        else if (left) Fan(c,a,b,x,z+d,0,-west,d/west);
                        else Triangle(a,b,c);
                        if (bottom) Fan(e,c,b,x+d,z+d,-south,0,d/south);
                        else if (right) Fan(b,e,c,x+d,z,0,east,d/east);
                        else Triangle(b,e,c);
                    }
                }
            }
        }

        public static double Publish(Mesh.MeshDataArray data, Mesh target, ref double longestMs)
        {
            long start = Stopwatch.GetTimestamp();
            var bounds = data[0].GetSubMesh(0).bounds;
            Mesh.ApplyAndDisposeWritableMeshData(data,target,MeshUpdateFlags.DontRecalculateBounds);
            target.bounds = bounds;
            double ms = (Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
            longestMs = Math.Max(longestMs,ms);
            return ms;
        }
    }
}
