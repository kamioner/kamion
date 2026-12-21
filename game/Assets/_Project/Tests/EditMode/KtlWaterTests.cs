using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class KtlWaterTests
    {
        [Test]
        public void ConcaveShoreHasOneContinuousSection()
        {
            var water=new KtlWater();
            water.BeginFace();
            int[] x={0,0,200,200,100,100,200,200,0};
            int[] z={0,200,200,150,150,50,50,0,0};
            for (int i=0;i<8;i++) water.Edge(x[i],z[i],x[i+1],z[i+1]);
            water.EndFace();
            var v=new List<Vector3>();
            var t=new List<int>();
            water.Build(new Vector3[]{new(-1024,0,-1024),new(-1024,0,-1016),
                new(-1016,0,-1024),new(-1016,0,-1016)},new[]{0,1,2,2,1,3},v,t);
            CheckSection(v,t,3.25f,0,4);
            CheckSection(v,t,6.25f,0,8);
            Assert.IsTrue(water.ExcludesTree(-1021,-1021));
            Assert.IsFalse(water.ExcludesTree(-1017,-1020));
        }

        static void CheckSection(List<Vector3> v,List<int> t,float z,params float[] expected)
        {
            float west=float.PositiveInfinity;
            foreach (var point in v) west=Math.Min(west,point.x);
            var hits=new List<(float x,float h)>();
            for (int i=0;i<t.Count;i+=3)
            {
                var o=v[t[i]];
                Assert.Greater(Vector3.Cross(v[t[i+1]]-o,v[t[i+2]]-o).y,0);
                for (int j=0;j<3;j++)
                {
                    var a=v[t[i+j]];
                    var b=v[t[i+(j+1)%3]];
                    if ((a.z+1024>z)==(b.z+1024>z)) continue;
                    var p=a+(b-a)*((z-(a.z+1024))/(b.z-a.z));
                    hits.Add((p.x-west,p.y));
                }
            }
            hits.Sort();
            int k=0;
            for (int i=0;i<expected.Length;i+=2)
            {
                Assert.AreEqual(expected[i],hits[k].x,.0001);
                if (expected[i]>0) Assert.AreEqual(z*.25+100,hits[k].h,.0001);
                while (hits[k+1].x<expected[i+1]-.0001)
                {
                    Assert.AreEqual(hits[k+1].x,hits[k+2].x,.0001);
                    Assert.AreEqual(hits[k+1].h,hits[k+2].h,.0001);
                    k+=2;
                }
                Assert.AreEqual(expected[i+1],hits[k+1].x,.0001);
                if (expected[i+1]<8) Assert.AreEqual(i==0 && expected.Length==2 ? 0 : z*.25+100,hits[k+1].h,.0001);
                k+=2;
            }
            Assert.AreEqual(hits.Count,k);
        }
        [Test]
        public void DenseCutHasOneHeightEvenWithExtraIslandRows()
        {
            for (int tile=0;tile<2;tile++)
            {
                var water=new KtlWater();
                water.BeginFace();
                Ring(water,tile==0 ? 51000 : 0,25,200,false);
                if (tile==0) Ring(water,51050,75,100,true);
                water.EndFace();
                float edge=tile==0 ? 1024 : -1024;
                float west=tile==0 ? edge-2 : edge;
                var v=new List<Vector3>();
                var t=new List<int>();
                for (int j=0;j<10;j+=2)
                {
                    float z=j-1024;
                    water.Build(new Vector3[]{new(west,0,z),new(west,0,z+2),
                        new(west+2,0,z),new(west+2,0,z+2)},new[]{0,1,2,2,1,3},v,t);
                }
                for (int i=0;i<32;i++)
                {
                    float z=1+(i+.5f)*.25f;
                    int hits=0;
                    for (int k=0;k<t.Count;k+=3)
                    for (int j=0;j<3;j++)
                    {
                        var a=v[t[k+j]];
                        var b=v[t[k+(j+1)%3]];
                        if (a.x!=edge || b.x!=edge || (a.z+1024>z)==(b.z+1024>z)) continue;
                        hits++;
                        float h=a.y+(b.y-a.y)*((z-(a.z+1024))/(b.z-a.z));
                        // Ring ends at 1 and 9 m. Shared NMT knots at 2,4,6,8 m.
                        float d=Math.Min(z,10-z);
                        float weight=d<2 ? (d-1)*.5f : Math.Min(1,d*.25f);
                        Assert.AreEqual(KtlWater.Clearance*weight,h,.00001);
                    }
                    Assert.AreEqual(1,hits);
                }
            }
        }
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
                    float depth=p.y-100-(p.z+1024)*.25f;
                    Assert.That(depth,Is.InRange(-.00003f,KtlWater.Clearance+.00003f));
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
                if (tile==0) CheckSection(vertices,indices,3.25f,0,2,6,8);
                else CheckSection(vertices,indices,3.25f,0,8);
                seams[tile].Sort();
            }
            Assert.AreEqual(2,seams[1].Count);
            Assert.AreEqual(seams[1][0],seams[0][0]);
            Assert.AreEqual(seams[1][1],seams[0][seams[0].Count-1]);
        }
    }
}
