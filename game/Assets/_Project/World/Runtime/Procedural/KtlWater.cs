using System;
using System.Collections.Generic;
using System.IO;
using Game.World.Streaming;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        KtlWater water=new();
        Q10Water.ShoreIndex q10Shore;
        Material waterMaterial;
        public double WaterArea => waterArea;
        public double WaterPerimeter => waterPerimeter;
        double waterArea, waterPerimeter;

        IEnumerable<GameObject> PublishWater(Mesh terrain)
        {
            if (water.Empty) yield break;
            waterArea=water.Area;
            waterPerimeter=water.Perimeter;
            var points=new List<Vector3>();
            var indices=new List<int>();
            var uvs=new List<Vector2>();
            var colors=new List<Color32>();
            var vertices=terrain.vertices;
            var triangles=terrain.triangles;
            foreach (var _ in Prepare(()=>{
                water.Build(vertices,triangles,points,indices);
                if (indices.Count>0)
                {
                    if (q10Shore==null) q10Shore=BuildSeamShoreIndex();
                    Q10Water.FillAttributes(points,q10Shore,uvs,colors);
                }
            }))
                yield return null;
            if (indices.Count==0) yield break;
            if (!waterMaterial)
            {
                foreach (var _ in Q10Water.LoadMaterial(streaming,m=>waterMaterial=Own(m)))
                    yield return null;
            }
            var mesh=Own(new Mesh { name="Water_"+terrain.name,
                indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 });
            // Kamion/World Water uses UV0 + COLOR_0 and ignores NORMAL:
            // replacing unused normals (12 B/v) with UV0 (8 B/v) + Color32 (4 B/v) keeps 0 B/v extra.
            mesh.SetVertices(points);
            mesh.SetUVs(0,uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            var go=new GameObject(mesh.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=waterMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Neighbour KTL reads stay inside Prepare (Task.Run while streaming).
        Q10Water.ShoreIndex BuildSeamShoreIndex()
        {
            var neighbors=new List<(KtlWater water,int dCol,int dRow)>(8);
            for (int dRow=-1; dRow<=1; dRow++)
            for (int dCol=-1; dCol<=1; dCol++)
            {
                if (dCol==0 && dRow==0) continue;
                if (!Q10Water.TryNeighborId(tileId,dCol,dRow,out string nid)) continue;
                byte[] bytes=TryReadNeighborTile(nid);
                if (bytes==null) continue;
                try
                {
                    var neighbor=Q10Water.LoadWater(bytes);
                    if (!neighbor.Empty) neighbors.Add((neighbor,dCol,dRow));
                }
                catch (Exception)
                {
                    // A broken neighbour must not block this tile; the seam stays local.
                }
            }
            return Q10Water.BuildShoreIndexWithNeighbors(water,neighbors);
        }

        static byte[] TryReadNeighborTile(string id)
        {
            if (WorldStreamer.TryReadKtl(id,out var bytes) && bytes!=null) return bytes;
            string dir=Environment.GetEnvironmentVariable("KTL_INPUT");
            if (string.IsNullOrEmpty(dir)) return null;
            string path=Path.Combine(dir,id+".ktl");
            if (!File.Exists(path)) return null;
            try
            {
                return KtlReader.ReadTile(path,KtlCatalog.Hash(KtlCatalog.Library),default);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
