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
            using var reader=new BinaryReader(stream);
            stream.Position=0;
            var raw=KtlProbeMethods.Call<Color32[]>("CoverPixels",reader,3,0L,0L,true,null);
            stream.Position=0;
            var pixels=KtlProbeMethods.Call<Color32[]>("CoverPixels",reader,3,0L,0L,true,roads);
            int Index(int x,int y)=>1024*y+x;
            Assert.AreNotEqual(raw[Index(511,80)],pixels[Index(511,80)]);
            foreach(var index in new[]{Index(511,256),Index(511,512),Index(0,80)})
                Assert.AreEqual(raw[index],pixels[index]);
            yield return null;
        }
    }
}
