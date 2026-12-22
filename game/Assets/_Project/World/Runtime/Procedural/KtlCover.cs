using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        // Section 3 v1 (parcels.py) already resolves priority and partitions the tile.
        // WORKING_VALUE: 2 m per texel, muted sRGB albedos for the review player.
        const int Side = 1024, Step = 51200 / Side;
        // PTTR in coverage v1 encodes neither crop nor row bearing. These are
        // illustrative fallbacks, not cadastral boundaries or survey data.
        public readonly struct FieldFallback
        {
            public enum Crop { Cultivation, Stubble, Meadow }
            public readonly Crop Style;
            readonly Color32 tint;
            readonly uint seed;

            // WORKING_VALUE: interpolate irregular tone at two landscape scales.
            // Absolute coordinates keep clipped parts continuous across tiles.
            int Tone(int x,int y)
            {
                unchecked
                {
                    uint n=seed ^ ((uint)x*0x9e3779b9u) ^ ((uint)y*0x85ebca6bu);
                    n=(n^(n>>16))*0x7feb352du;
                    n=(n^(n>>15))*0x846ca68bu;
                    return (int)(n>>24)-128;
                }
            }

            float Patch(int u,int v,int shift)
            {
                int x=u>>shift, y=v>>shift;
                float a=(u-(x<<shift))/(float)(1<<shift);
                float b=(v-(y<<shift))/(float)(1<<shift);
                a=a*a*(3-2*a);
                b=b*b*(3-2*b);
                float lo=Tone(x,y)*(1-a)+Tone(x+1,y)*a;
                float hi=Tone(x,y+1)*(1-a)+Tone(x+1,y+1)*a;
                return lo*(1-b)+hi*b;
            }
            public FieldFallback(ulong source, ushort variant) : this(source,variant,false) {}

            internal FieldFallback(ulong source, ushort variant,bool detail)
            {
                ulong h;
                unchecked
                {
                    h=source+0x9e3779b97f4a7c15UL*(1UL+variant);
                    h=(h^(h>>30))*0xbf58476d1ce4e5b9UL;
                    h=(h^(h>>27))*0x94d049bb133111ebUL;
                    h^=h>>31;
                }
                Style=(Crop)(h%3);
                tint=Style switch {
                    Crop.Cultivation => new Color32(102,106,65,255),
                    Crop.Stubble => new Color32(148,130,91,255),
                    _ => new Color32(87,105,73,255)
                };
                seed=unchecked((uint)(h>>32));
                int tone=(int)(h&15)-7;
                // Alpha 1..24 identifies crop and one of eight bearings. Q9 RGB stays intact.
                byte tag=detail ? (byte)(1+8*(int)Style+seed%8) : (byte)255;
                tint=new Color32((byte)(tint.r+tone),(byte)(tint.g+tone),(byte)(tint.b+tone),tag);
            }

            // WORKING_VALUE: sample every 32 m along the absolute scanline.
            // Fixed-point interpolation preserves phase across holes and tiles.
            const int Stride=16, Scale=128;
            int Knot(int east,int north)
            {
                float wide=Patch(2*east+north,2*north-east,7);
                float fine=Patch(east-north,east+north,5);
                // WORKING_VALUE: irregular elongated patches of lush and dry vegetation.
                // Vary the long axis per parcel and bend it with the broad tone.
                int slope=(int)(seed%7)-3;
                int bend=(int)(wide*.24f);
                float growth=Patch(4*east+slope*north,8*north-2*slope*east+bend,6);
                return (int)((wide+0.5f*fine+3f*growth)*(Scale/24f));
            }

            Color32 Shade(int value)
            {
                int d=(value+Stride*Scale/2)>>11; // 16 * 128
                return new Color32((byte)(tint.r+d),(byte)(tint.g+d),(byte)(tint.b+d),tint.a);
            }

            public Color32 Sample(int east,int north)
            {
                int offset=east&(Stride-1);
                int start=east-offset;
                return Shade(Knot(start,north)*(Stride-offset)+Knot(start+Stride,north)*offset);
            }

            public void Fill(Color32[] pixels,int index,int east,int north,int count)
            {
                if(count<=0) return;
                int offset=east&(Stride-1);
                int start=east-offset;
                int left=Knot(start,north);
                while(count>0)
                {
                    start+=Stride;
                    int right=Knot(start,north);
                    int delta=right-left;
                    int value=left*Stride+offset*delta;
                    int length=Math.Min(count,Stride-offset);
                    for(int i=0;i<length;i++,value+=delta)
                        pixels[index++]=Shade(value);
                    count-=length;
                    offset=0;
                    left=right;
                }
            }
        }

        static Color32 Albedo(byte kind)
        {
            return kind switch {
                0 => new Color32(97,110,69,255),
                1 => default,
                2 => new Color32(49,69,46,255),
                3 => new Color32(118,109,89,255),
                4 => new Color32(137,129,111,255),
                5 => new Color32(49,80,88,255),
                _ => throw new InvalidDataException("Unknown KTL cover material")
            };
        }

        // Half-open scan conversion at texel centres. Shared edges always run south
        // to north, so opposite winding cannot change rounding. Holes use parity.
        static int StartPixel(double coordinate) =>
            (int)Math.Ceiling(coordinate / Step - .5);

        // Project HLOD bake (make_trees.py, 48 m). Keep only one CPU tile of
        // downsampled colour. The optional asset may be absent in an older player.
        const string CanopyFile = "forest_canopy_mixed.png";
        const int Repeat = 24;
        static Color32[] canopy;
        static Color32[] DecodeCanopy(byte[] bytes)
        {
            Require(bytes.Length==Repeat*Repeat*4);
            var colors=new Color32[Repeat*Repeat];
            for(int i=0;i<colors.Length;i++)
                colors[i]=new Color32(bytes[4*i],bytes[4*i+1],bytes[4*i+2],255);
            return colors;
        }

        internal static Color32[] Canopy()
        {
            if (canopy != null) return canopy;
            string path=Path.Combine(Vegetation,CanopyFile);
            if (!Application.isEditor && File.Exists(path+".rgba"))
                return canopy=DecodeCanopy(File.ReadAllBytes(path+".rgba"));
            if (!File.Exists(path)) return null;
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path)) || tex.mipmapCount<=4) return null;
                var sample=new Color32[Repeat*Repeat];
                for (int j=0; j<Repeat; j++)
                for (int i=0; i<Repeat; i++)
                {
                    Color32 c=tex.GetPixelBilinear((i+.5f)/Repeat,(j+.5f)/Repeat,4);
                    // WORKING_VALUE: retain some ground light between crowns.
                    sample[j*Repeat+i]=Color32.Lerp(c,new Color32(57,78,52,255),.35f);
                }
                return canopy=sample;
            }
            finally { Release(tex); }
        }
        // Sample 12 m patches from the project's canopy bake. Absolute texel
        // coordinates give the same patch on either side of a tile boundary.
        static Color32 Crown(Color32[] sample, int x, int y)
        {
            const int patch=6;
            static int Split(int value,out int offset)
            {
                int cell=Math.DivRem(value,patch,out offset);
                if (offset<0) { offset+=patch; cell--; }
                return cell;
            }
            int cx=Split(x,out int dx), cy=Split(y,out int dy);
            uint h=unchecked((uint)cx*73856093u ^ (uint)cy*19349663u);
            h ^= h >> 16;
            int u=(int)(h%Repeat)+dx;
            int v=(int)((h>>8)%Repeat)+dy;
            return sample[(v%Repeat)*Repeat+u%Repeat];
        }
        // Q5-10. Profile order is increasing E (north) or N (east).
        const int Band = 16; // WORKING_VALUE, 32 m at the cover resolution
        public static float SceneWeight(float metres)
        {
            float t=Math.Clamp(metres/(2*Band),0f,1f);
            return (1-t)*(1-t)*(1+2*t);
        }

        public static byte[] SceneMasks(string id) => id switch {
            "podlaskie-092-092" => Convert.FromBase64String("/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AQ4A/3GUAP/3yAD//8wA///MAP//ywD//8MA///JAP//ygD//6IA//9bAP//TAD//04A//9EAP//QAD//0QA//9iAP//fAD//50A//+8AP//uwD//8gA///LAP//sQD//3QA//+tAP//xwD//74A//+oAP//sAD//64A//+GAP//ZAD//0oA//9bAP//dgD//10A//+vAP//zAD//8wA///JAP//xwD//7UA//+NAP//SwD//0AA//9DAP//mAD//8oA//+uAP//UwD//58A///LAP//mwD//1AA//98AP//pAD//3MA//9FAP//eQD//8MA//+gAP//ewD//7AA///MAP//ywD//70A///KAP//zAD//8sA///LAP//wAD//7cA//+9AP//xwD//6oA//+OAP//kQD//5wA//+/AP//ywD//7oA//+OAP//dwD//1oA//+4AP//ywD//5YA//9PAP//jgD//8oA///KAP//xgD//5sA//+SAP//tQD//8wA//+1AP//kwD//7gA///MAP//rwD//2AA//9qAP//iQD//74A//+/AP//nAD//38A//9IAP//QAD//0UA//9KAP//YgD//18A//9mAP//ewD//64A///MAP//xAD//5gA///AAP//ygD//8sA///LAP//uQD//3sA//90AP//mgD//64A//+9AP//ywD//8kA//96AP//QQD//0EA//9FAP//QQD//0UA//5CAP+OQAD/CCUA/wACAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA"),
            "podlaskie-090-108" => Convert.FromBase64String("/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAEA/wA7AP8AcgD/AJ8A/wD+AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/APkA/wCJAP8AaAD/AAIA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8ABgD/AJAA/wCiAP8A+gD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/APYA/wDLAP8AmAD/AGcA9gA1AMgACgCjAAAAUgAWAFsARwBUAHoADwCvALMA5QD3AP4A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A+AD/AM8A/wB1AP8ACgD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8AAAD/AAAA/wAAAP8ABQD/AHQA/wDRAP8A+wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/AD/AKkA/ylDAP/odwD//8YA//+xAP//gAD//7kA///MAP//zAD//8wA///EAP//pAD//1AA//9BAP//gwD//8sA//+sAP//bwD//7QA///MAP//ygD//7cA//+vAP//wgD//8kA///DAP//rgD//5EA//9kAP//QAD/+UAA/1JzAP8B+QD/AP8A/wD/AP8A/gD/BccA/41FAP/+QAD//0UA//+ZAP//ywD//8sA///KAP//zAD//8sA/8SdAP8ROAD/AAsA/wAAAP8AAAD/AAAA/wAUAP8AWgD/AKwA/wD9AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wDwAP8AvQD/AIIA/gBPAK4AHwBKAAAAZgAAAK4ABgDFACIAywBDAJYAZQCYAIYA+ACpAP8AygD/AOwA/wD+AP8A/wD/AP8A/wD/AP8A"),
            _ => null
        };

        // One contiguous run per ray. Never resume the scene after crossing a
        // face boundary, even when two BDOT parcels have identical albedos.
        static void SetWeights(Color32[] pixels,int[] faces,bool north)
        {
            for(int i=0;i<Side*Side;i++) pixels[i].a=0;
            for(int j=0;j<Side;j++)
            {
                int run=1;
                while(run<Band && faces[j*Band+run]==faces[j*Band]) run++;
                // Fit the smooth fade inside the first parcel. The clamped edge
                // texel remains fully scene-owned even for a one-texel sliver.
                for(int k=0;k<run;k++)
                {
                    int index=north ? (Side-1-k)*Side+j : j*Side+Side-1-k;
                    pixels[index].a=(byte)Math.Round(255*SceneWeight(2f*Band*k/run));
                }
            }
        }

        // Section 3 clips each ring to [0,51200]. Sample the actual cut, not
        // the two different land parcels that may contain the nearest centres.
        // At corners the horizontal cut owns the single shared texel.
        sealed class CoverBorder
        {
            readonly Color32[] edge=new Color32[4*Side];
            public void Add(int x,int y,int u,int v,int east,int north,byte kind,
                FieldFallback field,Color32[] crowns,Color32 color)
            {
                bool horizontal=y==v && (y==0 || y==Side*Step);
                if(!horizontal && !(x==u && (x==0 || x==Side*Step))) return;
                int a=horizontal ? x : y, b=horizontal ? u : v;
                int offset=horizontal ? (y==0 ? 0 : Side) : (x==0 ? 2*Side : 3*Side);
                int end=StartPixel(Math.Max(a,b));
                for(int j=StartPixel(Math.Min(a,b));j<end;j++)
                {
                    int e=east+(horizontal ? j : x/Step);
                    int n=north+(horizontal ? y/Step : j);
                    edge[offset+j]=kind==1 ? field.Sample(e,n) :
                        crowns!=null ? Crown(crowns,e,n) : color;
                }
            }

            public void Publish(Color32[] pixels)
            {
                void Put(int index,int slot)
                {
                    if(edge[slot].a!=0) pixels[index]=edge[slot];
                }
                for(int j=0;j<Side;j++)
                {
                    Put(j, j);
                    Put(Side*(Side-1)+j,Side+j);
                    // Horizontal wins only if it actually supplied a sample.
                    bool corner=j==0 || j==Side-1;
                    int row=j==0 ? 0 : Side;
                    if(!corner || edge[row].a==0)
                        Put(j*Side,2*Side+j);
                    if(!corner || edge[row+Side-1].a==0)
                        Put(j*Side+Side-1,3*Side+j);
                }
            }
        }

        Material seamMaterial;
        Texture2D seamCover, seamMasks;
        string neighbourId;
        bool northEdge;

        IEnumerable<Material> PrepareSeam(Material material,Texture2D cover,byte[] masks,bool north)
        {
            seamMaterial=material;
            seamCover=cover;
            northEdge=north;
            neighbourId=north ? "dw678-11" : "knyszyn-w";
            seamMasks=Own(new Texture2D(513,1,TextureFormat.RGBA32,false,true) {
                wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear });
            seamMasks.LoadRawTextureData(masks);
            seamMasks.Apply(false,false);
            yield return null;
            var roots=UnityEngine.Object.FindObjectsByType<Game.World.WorldRegionRoot>(
                FindObjectsInactive.Include,FindObjectsSortMode.None);
            yield return null;
            foreach(var root in roots)
            {
                if(!root || root.regionId!=neighbourId) continue;
                Phase="SeamFind";
                foreach(var step in BindCollision(root)) yield return step;
                Phase="SeamLayers";
                if(root) BindTerrain(root);
                break;
            }
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=OnRegionLoaded;
        }

        void OnRegionLoaded(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            foreach(var go in scene.GetRootGameObjects())
                if(go.TryGetComponent<Game.World.WorldRegionRoot>(out var root) && root.regionId==neighbourId)
                {
                    pendingCollision?.Dispose();
                    pendingCollision=BindCollision(root).GetEnumerator();
                    BindTerrain(root);
                    break;
                }
        }

        IEnumerator<Material> pendingCollision;
        void Update()
        {
            if(pendingCollision==null || pendingCollision.MoveNext()) return;
            pendingCollision.Dispose();
            pendingCollision=null;
        }

        readonly List<(MeshRenderer renderer,Material original,Material projection)> sceneLayers=new();
        readonly Dictionary<Material,Material> projections=new();

        static Vector4 EdgeProjection(bool north,bool scene) => scene
            ? (north ? new Vector4(-1,0,0,0) : new Vector4(0,-1,0,0))
            : (north ? new Vector4(1,0,0,-2048) : new Vector4(0,1,-2048,0));

        static Vector2 CoverScale() => Vector2.one/(2048f*.2f);

        void RestoreLayers()
        {
            foreach(var layer in sceneLayers)
                if(layer.renderer && layer.renderer.sharedMaterial==layer.projection) layer.renderer.sharedMaterial=layer.original;
            sceneLayers.Clear();
            foreach(var copy in projections.Values) if(copy) Release(copy);
            projections.Clear();
        }

        void BindTerrain(Game.World.WorldRegionRoot root)
        {
            RestoreLayers();
            var layers=root.GetComponentsInChildren<MeshRenderer>(true);
            foreach(var renderer in layers)
            {
                if(!renderer.name.StartsWith("terrain_",StringComparison.Ordinal)) continue;
                var source=renderer.sharedMaterial;
                if(!source || !source.HasProperty("_KtlEdge")) continue;
                // High geometry can use Medium materials (World Surface uses a float).
                if(!source.IsKeywordEnabled("_GROUNDMASKS") &&
                    !(source.HasProperty("_GroundMasks") && source.GetFloat("_GroundMasks")>.5f)) continue;
                // Different LODs can hold distinct instances of the same ground
                // material. Bind one projection and restore each original on unload.
                if(projections.Count==0)
                {
                    seamMaterial.shader=source.shader;
                    seamMaterial.CopyPropertiesFromMaterial(source);
                    seamMaterial.SetTexture("_KtlCover",seamCover);
                    seamMaterial.SetTexture("_KtlMasks",seamMasks);
                    seamMaterial.SetVector("_KtlEdge",EdgeProjection(northEdge,false));
                }
                if(!projections.TryGetValue(source,out var sceneCopy))
                {
                    sceneCopy=new Material(source);
                    projections.Add(source,sceneCopy);
                    if(northEdge) sceneCopy.SetVector("_KtlGrade",CrossingGrade);
                    sceneCopy.SetTexture("_KtlMasks",seamMasks);
                    sceneCopy.SetVector("_KtlEdge",EdgeProjection(northEdge,true));
                }
                sceneLayers.Add((renderer,source,sceneCopy));
                renderer.sharedMaterial=sceneCopy;
            }
        }


        KtlForest forest;
        int forestEast,forestNorth;
        IEnumerable<Material> CoverMaterial(BinaryReader r, int count, long eastCm, long northCm,List<object> roads)
        {
            Require(count > 0 && r.ReadUInt32() == count);
            forestEast=checked((int)(eastCm/200)); forestNorth=checked((int)(northCm/200));
            var map = Own(new Texture2D(Side,Side,TextureFormat.RGBA32,true) {
                name="KTL cover", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            });
            yield return null;
            Phase="Raster";
            string id=GetComponent<Game.World.WorldRegionRoot>().regionId;
            byte[] masks=null;
            bool north=id=="podlaskie-092-092";
            Color32[] pixels=null;
            try
            {
                var crowns=Canopy();
                foreach (var _ in Prepare(()=>{
                    pixels=System.Buffers.ArrayPool<Color32>.Shared.Rent(Side*Side);
                    forest=new KtlForest();
                    masks=PrepareCover(id,r,count,eastCm,northCm,pixels,water,roads,forest,crowns);
                })) yield return null;
                Phase="CoverCopy";
                map.SetPixelData(pixels,0);
            }
            finally
            {
                AfterWorker(()=>{
                    if (pixels!=null) System.Buffers.ArrayPool<Color32>.Shared.Return(pixels);
                });
            }
            yield return null;
            Phase="CoverApply";
            map.Apply(true,true);
            yield return null;
            Phase="CoverMaterial";
            var material=masks==null ? Q10FieldMaterial(eastCm,northCm) : Surface("NMT",Color.white);
            material.mainTexture=map;
            // TerrainJobs emits centred local XZ * 0.2 for unmasked NMT.
            material.mainTextureScale=CoverScale();
            material.mainTextureOffset=Vector2.one*.5f;
            if(masks!=null)
            {
                yield return null;
                Phase="Seam";
                foreach (var step in PrepareSeam(material,map,masks,north)) yield return step;
            }
            yield return material;
        }

        // Last managed stage before SetPixelData, shared by immediate and driving publication.
        static byte[] PrepareCover(string id,BinaryReader reader,int count,long eastCm,long northCm,
            Color32[] pixels,KtlWater water,List<object> roads,KtlForest forest,Color32[] crowns)
        {
            var masks=SceneMasks(id);
            var faces=masks==null ? null : new int[Side*Band];
            bool north=id=="podlaskie-092-092";
            foreach(var _ in Rasterize(reader,count,eastCm,northCm,pixels,faces,north,water,true,roads,forest,crowns)) {}
            if(faces!=null) SetWeights(pixels,faces,north);
            return masks;
        }

        public static Color32[] CoverPixels(BinaryReader r,int count,long eastCm,long northCm,bool banks,List<object> roads)
        {
            var pixels=new Color32[Side*Side];
            foreach (var _ in Rasterize(r,count,eastCm,northCm,pixels,null,false,new KtlWater(),banks,roads)) {}
            return pixels;
        }

        static IEnumerable<Material> Rasterize(BinaryReader r,int count,long eastCm,long northCm,Color32[] pixels,int[] faces,bool northEdge,KtlWater water,bool banks,List<object> roads,KtlForest forest=null,Color32[] sample=null)
        {
            // Absolute phase across all tile and strip boundaries.
            int east=checked((int)(eastCm/200)), north=checked((int)(northCm/200));
            var rows = new List<double>[Side];
            Array.Clear(pixels,0,Side*Side);
            int filled = 0, batch=0;
            var border=banks ? new CoverBorder() : null;
            var margins=roads==null ? null : new KtlMargins();
            var kinds=roads==null ? null : new byte[Side*Side];
            for (int face=0; face<count; face++)
            {
                ulong source = r.ReadUInt64();
                byte kind = r.ReadByte();
                r.ReadByte(); // priority resolved offline
                ushort variant = r.ReadUInt16();
                var field = kind==1 ? new FieldFallback(source,variant,forest!=null && faces==null) : default;
                var color = Albedo(kind);
                if (banks && kind==5) color=new Color32(61,65,48,255);
                var crowns=kind==2 ? (forest==null ? Canopy() : sample) : null;
                int rings = r.ReadInt32();
                Require(rings > 0);
                if (kind==5) water.BeginFace();
                int low=Side, high=0;
                for (int ring=0; ring<rings; ring++)
                {
                    int n = r.ReadInt32();
                    Require(n>=3 && n<=(r.BaseStream.Length-r.BaseStream.Position)/4);
                    int firstX=r.ReadUInt16(), firstY=r.ReadUInt16();
                    int x=firstX, y=firstY;
                    for (int i=1; i<=n; i++)
                    {
                        int u=i==n ? firstX : r.ReadUInt16();
                        int v=i==n ? firstY : r.ReadUInt16();
                        Require(u<=51200 && v<=51200 && x<=51200 && y<=51200);
                        border?.Add(x,y,u,v,east,north,kind,field,crowns,color);
                        if (kind==1) margins?.Add(source,x,y,u,v);
                        if (kind==5) water.Edge(x,y,u,v);
                        int a=x, b=y;
                        x=u; y=v;
                        if (b==v) continue;
                        if (b>v) { (a,u)=(u,a); (b,v)=(v,b); }
                        int start=StartPixel(b), end=StartPixel(v);
                        low=Math.Min(low,start);
                        high=Math.Max(high,end);
                        for (int j=start; j<end; j++)
                        {
                            double t=((j+.5)*Step-b)/(v-b);
                            (rows[j] ??= new List<double>()).Add(a+t*(u-a));
                        }
                    }
                }
                for (int j=low; j<high; j++)
                {
                    if (++batch%1024==0) yield return null; // WORKING_VALUE
                    var cuts=rows[j];
                    if (cuts==null) continue;
                    Require((cuts.Count & 1)==0);
                    cuts.Sort();
                    for (int k=0; k<cuts.Count; k+=2)
                    {
                        int start=StartPixel(cuts[k]), end=StartPixel(cuts[k+1]);
                        if(faces!=null && (northEdge ? j>=Side-Band : end>Side-Band))
                            for(int x=northEdge ? start : Math.Max(start,Side-Band); x<end; x++)
                                faces[(northEdge ? x : j)*Band+Side-1-(northEdge ? j : x)]=face;
                        if (kinds!=null) Array.Fill(kinds,kind,j*Side+start,end-start);
                        forest?.Span(j,start,end,kind);
                        filled+=end-start;
                        if (kind==1)
                        {
                            field.Fill(pixels,j*Side+start,east+start,north+j,end-start);
                        }
                        else if (crowns==null) Array.Fill(pixels,color,j*Side+start,end-start);
                        else
                        {

                            for (int i=start; i<end; i++)
                                pixels[j*Side+i]=Crown(crowns,east+i,north+j);
                        }
                    }
                    cuts.Clear();
                }
                if (kind==5) water.EndFace();
            }
            End(r);
            Require(filled==Side*Side);
            margins?.Trace();
            margins?.Paint(pixels,kinds,roads);
            // WORKING_VALUE damp soil beneath the opaque surface and across the bank.
            // Avoid a second blue outline from the lower resolution cover mip chain.
            if (banks && !water.Empty)
            for (int j=0;j<Side;j++)
            for (int i=0;i<Side;i++)
            {
                double dry=water.BankFraction((i+.5)*Step,(j+.5)*Step);
                if (dry>=1) continue;
                int index=j*Side+i;
                var c=pixels[index];
                byte Mix(int wet,int land)=>(byte)(wet+(land-wet)*dry);
                pixels[index]=new Color32(Mix(61,c.r),Mix(65,c.g),Mix(48,c.b),255);
            }
            // Bank and margin distances are local to the clipped geometry.
            // At the cut use the partition itself, including water and field IDs.
            border?.Publish(pixels);
        }
    }
}
