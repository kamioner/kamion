using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TileLab;
using UnityEngine;

new Game.Tests.KtlFieldTests().HalfOpenHoleAndSplitKeepSourcePhase();
Console.WriteLine("PASS hole + split");
foreach(string id in new[]{"109-078","082-085","087-063","080-080"})
{
    var t=new KtlReader.Tile(File.ReadAllBytes($@"F:\kamion-archiwum\ktl-podlasie\podlaskie-{id}.ktl"),2,1,
        Convert.FromHexString("ea0a11b59bc3365d4f0e3f9c2ea37a21c688fbbcb824d66904b29c50d9e686d4"));
    int s=0;
    while(t[s].Type!=3) s++;
    var data=new byte[t[s].RawBytes];
    t.Read(s,data);
    BinaryReader Open()=>new(new MemoryStream(data));
    using var r=Open();
    int n=r.ReadInt32();
    var before=new Color32[1048576];
    var after=new Color32[1048576];
    var again=new Color32[1048576];
    long e=t.Info.EastCm,f=t.Info.NorthCm;
    Before.KtlRoot.Rasterize(r,n,e,f,before);
    void Draw(Color32[] a){using var input=Open(); KtlRoot.Rasterize(input,input.ReadInt32(),e,f,a);}
    Draw(after); Draw(again);
    if(!after.AsSpan().SequenceEqual(again)) throw new Exception("reload");
    using var g=Open();
    g.ReadInt32();
    var fields=new Dictionary<ulong,int>();
    var oldColors=new HashSet<int>();
    var newColors=new HashSet<int>();
    var mask=new bool[after.Length];
    int holes=0, mismatch=0, parcels=0;
    int Pack(Color32 c)=>c.r*65536+c.g*256+c.b;
    for(int k=0;k<n;k++){
        ulong source=g.ReadUInt64();
        byte kind=g.ReadByte(); g.ReadByte();
        ushort variant=g.ReadUInt16();
        int rings=g.ReadInt32();
        if(kind==3) parcels++;
        if(kind==1) holes+=rings-1;
        var crossings=new bool[1024,1025];
        for(int j=0;j<rings;j++){
            int count=g.ReadInt32();
            var pts=Enumerable.Range(0,count).Select(_=>((int)g.ReadUInt16(),(int)g.ReadUInt16())).ToArray();
            if(kind!=1) continue;
            for(int i=0;i<count;i++){
                var (x,y)=pts[i];
                var (u,v)=pts[(i+1)%count];
                if(y>v){(x,u)=(u,x);(y,v)=(v,y);}
                for(int row=(y+24)/50; row*50+25<v;row++){
                    long num=(long)(x-25)*(v-y)+(long)(row*50+25-y)*(u-x);
                    long den=50L*(v-y);
                    int col=(int)((num+den-1)/den);
                    crossings[row,col]^=true;
                }
            }
        }
        if(kind!=1) continue;
        var style=new KtlRoot.FieldFallback(source,variant);
        int size=0;
        for(int y=0;y<1024;y++){
            bool inside=false;
            for(int x=0;x<1024;x++){
                inside^=crossings[y,x]; if(!inside)continue;
                int i=y*1024+x;
                if(mask[i] || !after[i].Equals(style.Sample((int)(e/200)+x,(int)(f/200)+y))) mismatch++;
                mask[i]=true;size++;
                oldColors.Add(Pack(before[i]));newColors.Add(Pack(after[i]));
            }
        }
        fields[source]=fields.GetValueOrDefault(source)+size;
    }
    for(int i=0;i<mask.Length;i++) if(!mask[i]&&!before[i].Equals(after[i])) mismatch++;
    Console.WriteLine($"{id} FIELD={fields.Values.Sum()} ids={fields.Count} largest={fields.Values.Max()} holes={holes} PARCEL={parcels} RGB={oldColors.Count}->{newColors.Count} errors={mismatch} reload=OK");
    if(mismatch>0)throw new Exception();
}
