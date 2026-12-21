using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class KtlMarginPlayTests
    {
        [UnityTest]
        public IEnumerator RoadAndWaterInterruptSharedFieldEdge()
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            void Ring(ulong id,byte kind,int west,int east,int south,int north)
            {
                writer.Write(id);
                writer.Write(kind);
                writer.Write((byte)0);
                writer.Write((ushort)0);
                writer.Write(1);
                writer.Write(4);
                foreach (int q in new[]{west,south,west,north,east,north,east,south})
                    writer.Write((ushort)q);
            }
            Ring(1,1,0,25600,0,25590);
            Ring(7,1,25600,51200,0,25590);
            Ring(8,5,0,51200,25590,51200);
            var roads=new List<object> { new Dictionary<string,object> {
                ["highway"]="primary", ["coords_cm4"]=new List<object> {
                    new List<object>{0d,12800d}, new List<object>{51200d,12800d} }
            }};
            var root=Type.GetType("TileLab.KtlRoot, TileLab",true);
            var raster=root.GetMethod("Rasterize",BindingFlags.NonPublic|BindingFlags.Static);
            var pixels=new Color32[1024*1024];
            using var reader=new BinaryReader(stream);
            stream.Position=0;
            raster.Invoke(null,new object[]{reader,3,0L,0L,pixels,roads});
            Color32 Pixel(int x,int y)=>pixels[1024*y+x];
            Assert.AreNotEqual(Pixel(510,80),Pixel(511,80));
            Assert.AreEqual(Pixel(510,256),Pixel(511,256));
            Assert.AreEqual(Pixel(510,512),Pixel(511,512));
            Assert.AreEqual(Pixel(510,80),Pixel(0,80));
            yield return null;
        }
    }
}
