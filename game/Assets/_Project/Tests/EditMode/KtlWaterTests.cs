using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class KtlWaterTests
    {
        static void Ring(KtlWater water,int x,int z,int size,bool hole)
        {
            int u=x+size,v=z+size;
            if (hole) (x,u)=(u,x);
            water.Edge(x,z,x,v);
            water.Edge(x,v,u,v);
            water.Edge(u,v,u,z);
            water.Edge(u,z,x,z);
        }

        [Test]
        public void IslandAndSharedTileEdgeFollowSlopingTerrain()
        {
            var seams=new List<float>[2];
            for (int tile=0;tile<2;tile++)
            {
                int x=tile==0 ? 51000 : 0;
                var water=new KtlWater();
                water.BeginFace();
                Ring(water,x,0,200,false);
                if (tile==0) Ring(water,x+50,50,100,true);
                water.EndFace();
                float west=x*.04f-1024;
                var terrain=new Vector3[] {
                    new(west,100,-1024),new(west,102,-1016),
                    new(west+8,100,-1024),new(west+8,102,-1016)
                };
                var vertices=new List<Vector3>();
                var indices=new List<int>();
                water.Build(terrain,new[]{0,1,2,2,1,3},vertices,indices);
                double area=0;
                seams[tile]=new List<float>();
                foreach (var p in vertices)
                {
                    Assert.AreEqual(100+(p.z+1024)*.25f+KtlWater.Clearance,p.y,.00002f);
                    if (p.x==(tile==0 ? 1024 : -1024)) seams[tile].Add(p.y);
                }
                for (int i=0;i<indices.Count;i+=3)
                {
                    var a=vertices[indices[i]];
                    var b=vertices[indices[i+1]];
                    var c=vertices[indices[i+2]];
                    var cross=Vector3.Cross(b-a,c-a);
                    Assert.Greater(cross.y,0);
                    area+=cross.y*.5;
                    if (tile==0)
                        Assert.IsTrue(Math.Max(a.x,Math.Max(b.x,c.x))<=west+2 ||
                            Math.Min(a.x,Math.Min(b.x,c.x))>=west+6 ||
                            Math.Max(a.z,Math.Max(b.z,c.z))<=-1022 ||
                            Math.Min(a.z,Math.Min(b.z,c.z))>=-1018);
                }
                Assert.AreEqual(tile==0 ? 48 : 64,area);
                Assert.AreEqual(water.Area,area,water.Perimeter*.02*Math.Sqrt(2));
                seams[tile].Sort();
            }
            Assert.AreEqual(2,seams[1].Count);
            Assert.AreEqual(seams[1][0],seams[0][0]);
            Assert.AreEqual(seams[1][1],seams[0][seams[0].Count-1]);
        }
    }
}
