using System.IO;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public class KtlFieldTests
    {
        static Color32[] Draw(bool split)
        {
            using var stream=new MemoryStream();
            using var w=new BinaryWriter(stream);
            void Ring(int left,int bottom,int right,int top)
            {
                w.Write(4);
                void Point(int x,int y) { w.Write((ushort)x); w.Write((ushort)y); }
                Point(left,bottom); Point(left,top); Point(right,top); Point(right,bottom);
            }
            void Face(byte kind,int rings)
            {
                w.Write(0x1234567800000042UL); w.Write(kind); w.Write(kind);
                w.Write((ushort)9); w.Write(rings);
            }
            Face(1,2);
            Ring(0,0,split ? 25600 : 51200,51200);
            Ring(125,575,975,175);
            Face(5,1);
            Ring(125,175,975,575);
            if(split) { Face(1,1); Ring(25600,0,51200,51200); }
            stream.Position=0;
            var map=KtlProbeMethods.Call<Color32[]>("CoverPixels",new BinaryReader(stream),split ? 3 : 2,60000000L,50000000L,false,null);
            return map;
        }

        [Test]
        public void HalfOpenHoleAndSplitKeepSourcePhase()
        {
            var a=Draw(false);
            var b=Draw(true);
            var type=System.Type.GetType("TileLab.KtlRoot+FieldFallback, TileLab",true);
            var field=System.Activator.CreateInstance(type,0x1234567800000042UL,(ushort)9);
            var sample=(System.Func<int,int,Color32>)type.GetMethod("Sample").CreateDelegate(typeof(System.Func<int,int,Color32>),field);
            for(int i=0;i<a.Length;i++)
            {
                int x=i%1024,y=i/1024;
                var expected=x>=2 && x<19 && y>=3 && y<11
                    ? new Color32(49,80,88,255) : sample(300000+x,250000+y);
                if(!a[i].Equals(expected) || !b[i].Equals(expected))
                    Assert.Fail($"Mask mismatch at {x},{y}");
            }
        }
    }
}
