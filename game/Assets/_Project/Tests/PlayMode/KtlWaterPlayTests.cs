using System;
using System.IO;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class KtlWaterPlayTests
    {
        [Test]
        public void SectionThreePublishesOpaqueWaterOver121090()
        {
            const string id="podlaskie-121-090";
            string path=Path.Combine(Environment.GetEnvironmentVariable("KTL_INPUT") ??
                @"F:\kamion-archiwum\ktl-podlasie",id+".ktl");
            if (!File.Exists(path)) Assert.Ignore("Set KTL_INPUT to stage 3");
            var go=Game.World.Streaming.WorldStreamer.KtlRootFactory(id,File.ReadAllBytes(path));
            try
            {
                var root=go.GetComponent(Type.GetType("TileLab.KtlRoot, TileLab", true));
                Assert.AreEqual(13,root.GetType().GetProperty("ShoreTreesRemoved").GetValue(root));
                double area=0;
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh=filter.sharedMesh;
                    if (!mesh.name.StartsWith("Water_NMT",StringComparison.Ordinal)) continue;
                    var renderer=filter.GetComponent<MeshRenderer>();
                    Assert.IsTrue(renderer.enabled);
                    Assert.Less(renderer.sharedMaterial.renderQueue,2501);
                    Assert.IsNull(filter.GetComponent<Collider>());
                    var v=mesh.vertices;
                    var t=mesh.triangles;
                    for (int i=0;i<t.Length;i+=3)
                    {
                        var a=v[t[i]];
                        var b=v[t[i+1]]-a;
                        var c=v[t[i+2]]-a;
                        Assert.Greater(Vector3.Cross(b,c).y,0);
                        area+=((double)b.z*c.x-(double)b.x*c.z)*.5;
                    }
                }
                double tolerance=(double)root.GetType().GetProperty("WaterPerimeter").GetValue(root)*.02*Math.Sqrt(2);
                Assert.AreEqual(2363393.0352,(double)root.GetType().GetProperty("WaterArea").GetValue(root),tolerance);
                Assert.AreEqual((double)root.GetType().GetProperty("WaterArea").GetValue(root),area,tolerance);
            }
            finally { UnityEngine.Object.Destroy(go); }
        }
    }
}
