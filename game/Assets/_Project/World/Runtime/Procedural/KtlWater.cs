using System;
using System.Collections.Generic;
using System.IO;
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
                    if (q10Shore==null) q10Shore=Q10Water.BuildShoreIndex(water);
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
    }
}
