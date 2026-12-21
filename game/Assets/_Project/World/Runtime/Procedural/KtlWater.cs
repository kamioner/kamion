using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        KtlWater water=new();
        Material waterMaterial;
        public double WaterArea => waterArea;
        public double WaterPerimeter => waterPerimeter;
        double waterArea, waterPerimeter;

        void PublishWater(Mesh terrain)
        {
            if (water.Empty) return;
            waterArea=water.Area;
            waterPerimeter=water.Perimeter;
            var points=new List<Vector3>();
            var indices=new List<int>();
            water.Build(terrain.vertices,terrain.triangles,points,indices);
            if (indices.Count==0) return;
            if (!waterMaterial)
            {
                waterMaterial=Surface("KTL water",Albedo(5,0,0));
                waterMaterial.SetFloat("_Smoothness",.72f); // WORKING_VALUE
            }
            var mesh=Own(new Mesh { name="Water_"+terrain.name,
                indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 });
            mesh.SetVertices(points);
            mesh.SetTriangles(indices,0);
            var normals=new Vector3[points.Count];
            Array.Fill(normals,Vector3.up);
            mesh.normals=normals;
            var go=new GameObject(mesh.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=waterMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
