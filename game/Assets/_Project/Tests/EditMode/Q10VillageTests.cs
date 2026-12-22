using System;
using System.Collections.Generic;
using System.Linq;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Q10VillageTests
    {
        [TestCase("080-080",29)]
        [TestCase("082-085",45)]
        [TestCase("087-063",26)]
        [TestCase("109-078",30)]
        public void RecordToRendererAfterReturn(string tile,int owners)
        {
            string dir=Environment.GetEnvironmentVariable("KTL_PROFILE_INPUT");
            if(string.IsNullOrEmpty(dir)) Assert.Ignore("Set KTL_PROFILE_INPUT to Q8 snapshot");
            var catalog=new KtlCatalog(dir);
            string id="podlaskie-"+tile;
            var first=new List<string>();
            for(int pass=0;pass<2;pass++)
            {
                var resources=new HashSet<UnityEngine.Object>();
                var go=WorldStreamer.KtlRootFactory(id,catalog.Read(id,KtlCatalog.Hash(KtlCatalog.Library),default));
                try
                {
                    var owner=go.GetComponent("KtlRoot");
                    var rows=(List<string>)owner.GetType().GetField("Q10VillageRecords").GetValue(owner);
                    Assert.AreEqual(owners,rows.Count);
                    var keys=new HashSet<string>();
                    int paths=0;
                    foreach(string row in rows)
                    {
                        var f=row.Split(',');
                        Assert.IsTrue(keys.Add(f[0]+"/"+f[1]));
                        if(f[3]=="True") paths++;
                        var child=go.transform.GetChild(int.Parse(f[4]));
                        var mesh=child.GetComponent<MeshFilter>().sharedMesh;
                        var mat=child.GetComponent<MeshRenderer>().sharedMaterial;
                        resources.Add(mesh);
                        resources.Add(mat);
                        resources.Add(mat.mainTexture);
                        Assert.AreEqual(f[2]=="4" ? "raw_plank_wall" : f[2]=="5" ? "red_brick" :
                            "painted_plaster_wall",mat.mainTexture.name,row);
                        Assert.Greater(mesh.vertexCount,int.Parse(f[5])+2);
                        Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
                    }
                    if(tile=="080-080" || tile=="082-085") Assert.Positive(paths);
                    if(paths>0)
                    {
                        var paving=go.transform.Find("Q10VillagePaving");
                        Assert.IsNull(paving.GetComponent<Collider>());
                        var mesh=paving.GetComponent<MeshFilter>().sharedMesh;
                        Assert.AreEqual(paths*64,mesh.vertexCount);
                        resources.Add(mesh);
                        resources.Add(paving.GetComponent<MeshRenderer>().sharedMaterial);
                    }
                    Assert.IsNotNull(go.transform.Find("Walls"));
                    Assert.IsNotNull(go.transform.Find("Roofs"));
                    if(pass==0) first.AddRange(rows);
                    else CollectionAssert.AreEqual(first,rows);
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
                Assert.AreEqual(0,resources.Count(item=>item!=null),"live after unload");
            }
        }
    }
}
