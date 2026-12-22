using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Q10FixBounds
    {
        [TestCase(1016f,1024.04f)]
        [TestCase(-1032f,-1016f)]
        [TestCase(1024f,1032f)]
        [TestCase(-1040f,-1032f)]
        [TestCase(-1032f,-1024f)]
        [TestCase(1016f,1024f)]
        public void Water(float bottom,float top)
        {
            var water=new KtlWater();
            water.BeginFace();
            water.Edge(0,0,0,51200);
            water.Edge(0,51200,200,51200);
            water.Edge(200,51200,200,0);
            water.Edge(200,0,0,0);
            water.EndFace();
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            water.Build(new Vector3[]{new(-1024,0,bottom),new(-1024,0,top),new(-1016,0,bottom)},
                new[]{0,1,2},vertices,indices);
            double area=0;
            for(int i=0;i<indices.Count;i+=3)
            {
                var a=vertices[indices[i]];
                var b=vertices[indices[i+1]]-a;
                var c=vertices[indices[i+2]]-a;
                area+=(b.z*c.x-b.x*c.z)*.5;
            }
            // Similar triangles above each horizontal cut.
            double Above(double z)=>4*Math.Pow(Math.Max(0,top-Math.Max(bottom,z)),2)/(top-bottom);
            Assert.AreEqual(Above(-1024)-Above(1024),area,.001);
        }

        [TestCase(-1,0)]
        [TestCase(0,-1)]
        [TestCase(-1,-1)]
        [TestCase(-1024,0)]
        [TestCase(0,-1024)]
        [TestCase(1024,2048)]
        public void Forest(int east,int north)
        {
            var forest=new KtlForest();
            for(int j=0;j<1024;j++) forest.Span(j,0,1024,2);
            forest.Add(0,0,default);
            var expected=new HashSet<(int,int)>();
            int First(int k)=>(int)Math.Ceiling(2.25*k-.5);
            for(int b=north*4/9-3;b<=(north+1023)*4/9+3;b++)
            for(int a=east*4/9-3;a<=(east+1023)*4/9+3;a++)
            {
                uint h;
                unchecked
                {
                    h=(uint)a*0x9e3779b9^(uint)b;
                    h=(h^(h>>16))*0x7feb352d;
                    h=(h^(h>>15))*0x846ca68b;
                    h^=h>>16;
                }
                int x=First(a)+(int)(h%(First(a+1)-First(a)))-east;
                int z=First(b)+(int)((h>>8)%(First(b+1)-First(b)))-north;
                if((uint)x<1024 && (uint)z<1024) expected.Add((2*x-1023,2*z-1023));
            }
            forest.Visit(east,north,(x,z,seed,yaw)=>{
                if(!expected.Remove((x,z))) Assert.Fail($"Duplicate or extra {x},{z}");
            });
            Assert.AreEqual(0,expected.Count);
        }

        static Color32[] Raster(int x,int y)
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            writer.Write(1UL); writer.Write((byte)2); writer.Write((byte)0);
            writer.Write((ushort)0); writer.Write(1); writer.Write(4);
            foreach(ushort value in new ushort[]{0,0,0,51200,51200,51200,51200,0}) writer.Write(value);
            stream.Position=0;
            using var reader=new BinaryReader(stream);
            var pixels=new Color32[1024*1024];
            var sample=new Color32[24*24];
            for(int i=0;i<sample.Length;i++) sample[i]=new Color32((byte)(i%24),(byte)(i/24),0,255);
            var method=System.Type.GetType("TileLab.KtlRoot, TileLab",true).GetMethod("Rasterize",BindingFlags.Static|BindingFlags.NonPublic);
            var steps=(IEnumerable<Material>)method.Invoke(null,new object[]{reader,1,x*200L,y*200L,
                pixels,null,false,new KtlWater(),true,null,new KtlForest(),sample});
            foreach(var step in steps) {}
            return pixels;
        }

        [TestCase(-6)]
        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(6)]
        public void Cover(int cut)
        {
            var center=Raster(cut,cut);
            var west=Raster(cut-1024,cut);
            var south=Raster(cut,cut-1024);
            for(int j=1;j<1023;j++)
            {
                Assert.AreEqual(center[j*1024],west[j*1024+1023]);
                Assert.AreEqual(center[j],south[1023*1024+j]);
            }
        }
    }
}
