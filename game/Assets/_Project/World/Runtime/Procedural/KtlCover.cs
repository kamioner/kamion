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
        static readonly Color32[] Fields = {
            new(118,110,85,255), new(114,113,80,255), new(129,117,91,255),
            new(97,105,74,255), new(122,104,82,255), new(108,110,77,255)
        };

        static Color32 Albedo(byte kind, ulong source, ushort variant)
        {
            // Stable across fragments, neighbouring tiles and load order.
            uint key = unchecked((uint)(source ^ (source >> 32)) + variant);
            return kind switch {
                0 => new Color32(97,110,69,255),
                1 => Fields[key % Fields.Length],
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
        static Color32[] Canopy()
        {
            if (canopy != null) return canopy;
            string path=Path.Combine(Vegetation,CanopyFile);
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
            uint h=unchecked((uint)(x/patch)*73856093u ^ (uint)(y/patch)*19349663u);
            h ^= h >> 16;
            int u=(int)(h%Repeat)+x%patch;
            int v=(int)((h>>8)%Repeat)+y%patch;
            return sample[(v%Repeat)*Repeat+u%Repeat];
        }
        Material CoverMaterial(BinaryReader r, int count, long eastCm, long northCm,List<object> roads)
        {
            Require(count > 0 && r.ReadUInt32() == count);
            var map = Own(new Texture2D(Side,Side,TextureFormat.RGBA32,true) {
                name="KTL cover", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            });
            var pixels = System.Buffers.ArrayPool<Color32>.Shared.Rent(Side*Side);
            try
            {
                Rasterize(r,count,eastCm,northCm,pixels,roads);
                map.SetPixelData(pixels,0);
            }
            finally { System.Buffers.ArrayPool<Color32>.Shared.Return(pixels); }
            map.Apply(true,true);
            var material=Surface("NMT",Color.white);
            material.mainTexture=map;
            // TerrainJobs emits centred local XZ * 0.2 for unmasked NMT.
            material.mainTextureScale=Vector2.one/(2048f*.2f);
            material.mainTextureOffset=Vector2.one*.5f;
            return material;
        }

        static void Rasterize(BinaryReader r,int count,long eastCm,long northCm,Color32[] pixels,List<object> roads)
        {
            // Absolute phase across all tile and strip boundaries.
            int east=checked((int)(eastCm/200)), north=checked((int)(northCm/200));
            var rows = new List<double>[Side];
            Array.Clear(pixels,0,Side*Side);
            int filled = 0;
            var margins=new KtlMargins();
            var kinds=System.Buffers.ArrayPool<byte>.Shared.Rent(Side*Side);
            try
            {
                for (int face=0; face<count; face++)
                {
                    ulong source = r.ReadUInt64();
                    byte kind = r.ReadByte();
                    r.ReadByte(); // priority resolved offline
                    var color = Albedo(kind,source,r.ReadUInt16());
                    var crowns=kind==2 ? Canopy() : null;
                    int rings = r.ReadInt32();
                    Require(rings > 0);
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
                            if (kind==1) margins.Add(source,x,y,u,v);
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
                        var cuts=rows[j];
                        if (cuts==null) continue;
                        Require((cuts.Count & 1)==0);
                        cuts.Sort();
                        for (int k=0; k<cuts.Count; k+=2)
                        {
                            int start=StartPixel(cuts[k]), end=StartPixel(cuts[k+1]);
                            filled+=end-start;
                            Array.Fill(kinds,kind,j*Side+start,end-start);
                            if (crowns==null) Array.Fill(pixels,color,j*Side+start,end-start);
                            else
                            {

                                for (int i=start; i<end; i++)
                                    pixels[j*Side+i]=Crown(crowns,east+i,north+j);
                            }
                        }
                        cuts.Clear();
                    }
                }
                End(r);
                Require(filled==Side*Side);
                margins.Trace();
                margins.Paint(pixels,kinds,roads);
            }
            finally { System.Buffers.ArrayPool<byte>.Shared.Return(kinds); }
        }
    }
}
