using System;
using System.Collections.Generic;

namespace TileLab
{
    // Section 3 and GRF1 share the 2 m texel centres of KtlCover (south first).
    public sealed class KtlForest
    {
        const int Side=1024;
        readonly byte[] mask=new byte[Side*Side];
        readonly List<Seed>[] local=new List<Seed>[32*32];
        readonly List<Seed> all=new();
        public int ForestPixels { get; private set; }
        public int Candidates { get; private set; }
        public int Accepted { get; private set; }

        public readonly struct Seed
        {
            public readonly int Prototype;
            public readonly float Height, Lean, Yaw;
            public readonly bool High;
            public Seed(int prototype,float height,float lean,float yaw,bool high)
            {
                Prototype=prototype; Height=height; Lean=lean; Yaw=yaw; High=high;
            }
        }

        public void Span(int row,int start,int end,byte kind)
        {
            Array.Fill(mask,kind,row*Side+start,end-start);
            if (kind==2) ForestPixels+=end-start;
        }

        public void Road(float ax,float az,float bx,float bz,float radius)
        {
            float dx=bx-ax,dz=bz-az,len=dx*dx+dz*dz;
            int x0=Math.Max(0,(int)((Math.Min(ax,bx)+1024-radius)*.5f));
            int x1=Math.Min(1023,(int)((Math.Max(ax,bx)+1024+radius)*.5f));
            int z0=Math.Max(0,(int)((Math.Min(az,bz)+1024-radius)*.5f));
            int z1=Math.Min(1023,(int)((Math.Max(az,bz)+1024+radius)*.5f));
            for (int j=z0;j<=z1;j++)
            for (int i=x0;i<=x1;i++)
            {
                float x=i*2-1023-ax,z=j*2-1023-az;
                float t=len==0 ? 0 : Math.Clamp((x*dx+z*dz)/len,0,1);
                x-=t*dx; z-=t*dz;
                if (x*x+z*z<=radius*radius) mask[j*Side+i]|=128;
            }
        }

        public bool IsForest(int localX, int localZ)
        {
            int x = (localX + 1023) / 2, z = (localZ + 1023) / 2;
            return (uint)x < Side && (uint)z < Side && mask[z * Side + x] == 2;
        }

        public void Add(float x,float z,Seed seed)
        {
            int cell=Math.Clamp((int)((z+1024)/64),0,31)*32+Math.Clamp((int)((x+1024)/64),0,31);
            (local[cell]??=new List<Seed>()).Add(seed);
            all.Add(seed);
        }

        static uint Mix(uint h)
        {
            unchecked { h=(h^(h>>16))*0x7feb352d; h=(h^(h>>15))*0x846ca68b; return h^(h>>16); }
        }

        // vegetation.py SPACING["las"] = 4.5 m (WORKING_VALUE). Partition absolute
        // texel centres into disjoint bins. A bin crossing a seam has just one owner.
        public void Visit(int east,int north,Action<int,int,Seed,float> emit)
        {
            Candidates=Accepted=0;
            if (all.Count==0 || ForestPixels==0) return;
            static int First(int bin) => (int)Math.Ceiling((bin*9d-2)/4);
            static int Start(int texel) => (int)Math.Floor(texel*4d/9);
            for (int b=Start(north);b<=(north+1023)*4/9+1;b++)
            for (int a=Start(east);a<=(east+1023)*4/9+1;a++)
            {
                uint h=Mix(unchecked((uint)a*0x9e3779b9^(uint)b));
                int x=First(a)+(int)(h% (First(a+1)-First(a)))-east;
                int z=First(b)+(int)((h>>8)% (First(b+1)-First(b)))-north;
                if ((uint)x>=Side || (uint)z>=Side) continue;
                byte kind=mask[z*Side+x];
                if ((kind&127)!=2) continue;
                Candidates++;
                if (kind!=2) continue;
                var pool=local[z/32*32+x/32]??all;
                var seed=pool[(int)(Mix(h)%pool.Count)];
                emit(x*2-1023,z*2-1023,seed,seed.Yaw+(h>>16)*(360f/65536));
                Accepted++;
            }
        }
    }
}
