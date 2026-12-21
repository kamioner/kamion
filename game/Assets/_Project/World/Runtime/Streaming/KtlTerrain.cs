#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TileLab;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World.Streaming
{
    // ADR 0546, export_batch generator 2. Heights are absolute EVRF metres.
    [ExecuteAlways]
    public sealed class KtlTerrain : MonoBehaviour
    {
        Mesh mesh;
        Material material;

        [UnityEditor.InitializeOnLoadMethod]
        static void Register()
        {
            WorldStreamer.KtlRootFactory ??= Build;
            using var sha = SHA256.Create();
            WorldStreamer.KtlExpectedLibrarySha256 ??= sha.ComputeHash(Encoding.ASCII.GetBytes("ktl-library-1"));
        }

        static GameObject Build(string region, byte[] bytes)
        {
            var graph = WorldStreamer.Active.Graph;
            var d = graph.Tiles[graph.IndexOf(region)];
            var tile = new KtlReader.Tile(bytes, 2, 1, WorldStreamer.KtlExpectedLibrarySha256);
            var h = tile.Info;
            if (region != $"podlaskie-{h.GridId / 1000:000}-{h.GridId % 1000:000}" ||
                h.EastCm != System.Math.Round(d.xmin * 100) || h.NorthCm != System.Math.Round(d.ymin * 100) ||
                d.xmax - d.xmin != 2048 || d.ymax - d.ymin != 2048)
                throw new InvalidDataException("KTL2 grid mismatch");

            for (int i = 0; i < h.SectionCount; i++)
            {
                var section = tile[i];
                if (section.Type != 4 || section.Count != 1) continue;
                var raw = new byte[section.RawBytes];
                tile.Read(i, raw);
                var go = new GameObject("KTL2 " + region);
                var owner = go.AddComponent<KtlTerrain>();
                go.SetActive(false); // No live collider until Place has applied the floating origin.
                try
                {
                    owner.mesh = TerrainMesh(raw, h.BaseCm, d);
                    owner.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    // WORKING_VALUE: matte diagnostic surface for the NMT probe.
                    owner.material.color = new Color(.32f, .34f, .28f);
                    owner.material.SetFloat("_Smoothness", 0);
                    go.AddComponent<MeshFilter>().sharedMesh = owner.mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = owner.material;
                    go.AddComponent<MeshCollider>().sharedMesh = owner.mesh;
                    return go;
                }
                catch { WorldStreamer.ReleaseKtl(go); throw; }
            }
            throw new InvalidDataException("Missing KTL2 NMT");
        }

        void OnDestroy()
        {
            if (Application.isPlaying) { Destroy(mesh); Destroy(material); }
            else { DestroyImmediate(mesh); DestroyImmediate(material); }
        }

        // heights.py node_mask: 2 m grid, 8 m outside refined blocks, dense borders.
        static Mesh TerrainMesh(byte[] raw, int baseCm, TileData d)
        {
            const int last = 1024, stride = last + 1;
            var nodes = new int[stride * stride];
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            using var reader = new BinaryReader(new MemoryStream(raw));
            var flags = reader.ReadBytes(128);
            bool Fine(int x, int y)
            {
                int bit = y / 32 * 32 + x / 32;
                return (flags[bit / 8] & (1 << (bit % 8))) != 0;
            }
            for (int y = 0; y <= last; y++)
            for (int x = 0; x <= last; x++)
            {
                if (x != 0 && y != 0 && x != last && y != last && ((x | y) & 3) != 0 &&
                    !Fine(x,y) && !Fine(x-1,y) && !Fine(x,y-1) && !Fine(x-1,y-1)) continue;
                int delta = reader.ReadUInt16();
                int cm = delta == ushort.MaxValue ? reader.ReadInt32() : checked(baseCm + delta);
                vertices.Add(new Vector3((float)(d.xmin - d.anchorX + 2*x), (float)(cm * .01),
                    (float)(d.ymax - d.anchorY - 2*y)));
                nodes[y*stride+x] = vertices.Count;
            }
            if (reader.BaseStream.Position != raw.Length) throw new InvalidDataException("Unexpected NMT samples");

            void Triangle(int a, int b, int c)
            {
                indices.Add(a-1);
                indices.Add(b-1);
                indices.Add(c-1);
            }
            // Split coarse edges wherever the adjacent block supplies intermediate nodes.
            void Edge(int start, int step, int center)
            {
                int prev = nodes[start];
                for (int k = 1; k <= 4; k++)
                {
                    int next = nodes[start + step*k];
                    if (next == 0) continue;
                    Triangle(center, prev, next);
                    prev = next;
                }
            }
            for (int y = 0; y < last; y++)
            for (int x = 0; x < last; x++)
            {
                int size = Fine(x,y) ? 1 : 4;
                if (size == 4 && ((x | y) & 3) != 0) continue;
                int a = y*stride+x, b = a+size, c = b+stride*size, e = c-size;
                if (size == 4 && (nodes[a+1] + nodes[b+stride] + nodes[c-1] + nodes[e-stride] != 0))
                {
                    vertices.Add((vertices[nodes[a]-1] + vertices[nodes[c]-1]) * .5f);
                    Edge(a, 1, vertices.Count);
                    Edge(b, stride, vertices.Count);
                    Edge(c, -1, vertices.Count);
                    Edge(e, -stride, vertices.Count);
                }
                else
                {
                    Triangle(nodes[a], nodes[b], nodes[c]);
                    Triangle(nodes[a], nodes[c], nodes[e]);
                }
            }
            var result = new Mesh { indexFormat = IndexFormat.UInt32, name = "KTL2 NMT" };
            result.SetVertices(vertices);
            result.SetTriangles(indices, 0);
            result.RecalculateNormals();
            return result;
        }
    }
}
#endif
