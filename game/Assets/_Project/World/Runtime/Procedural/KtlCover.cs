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
            new(133,124,80,255), new(126,132,81,255), new(151,137,96,255),
            new(107,117,67,255), new(139,122,91,255), new(120,126,70,255)
        };

        static Color32 Albedo(byte kind, ulong source, ushort variant)
        {
            // Stable across fragments, neighbouring tiles and load order.
            uint key = (uint)(source ^ (source >> 32)) + variant;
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

        Material CoverMaterial(BinaryReader r, int count)
        {
            Require(count > 0 && r.ReadUInt32() == count);
            var map = Own(new Texture2D(Side,Side,TextureFormat.RGBA32,true) {
                name="KTL cover", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            });
            var pixels = map.GetPixelData<Color32>(0);
            var rows = new List<double>[Side];
            int filled = 0;
            for (int face=0; face<count; face++)
            {
                ulong source = r.ReadUInt64();
                byte kind = r.ReadByte();
                r.ReadByte(); // priority resolved offline
                var color = Albedo(kind,source,r.ReadUInt16());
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
                        for (int i=start; i<end; i++) pixels[j*Side+i]=color;
                    }
                    cuts.Clear();
                }
            }
            End(r);
            Require(filled==Side*Side);
            map.Apply(true,true);
            var material=Surface("NMT",Color.white);
            material.mainTexture=map;
            // TerrainJobs emits centred local XZ * 0.2 for unmasked NMT.
            material.mainTextureScale=Vector2.one/(2048f*.2f);
            material.mainTextureOffset=Vector2.one*.5f;
            return material;
        }
    }
}
