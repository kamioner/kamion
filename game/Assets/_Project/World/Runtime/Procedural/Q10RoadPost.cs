using System.IO;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        // authored_overrides: PTS1 post on GRF1 294679733 axis in detail-4.
        // Shift along the outward normal by (48,102) grid units (WORKING_VALUE).
        // Patch only the decoded tile buffer consumed by Points, never the source.
        void Q10RoadPost(string region)
        {
            if(region!="podlaskie-092-089") return;
            var r=heights.points;
            var stream=r.BaseStream;
            long start=stream.Position;
            try
            {
                Require(Text(r,4)=="PTS1");
                int n=r.ReadUInt16(),groups=r.ReadInt32();
                Require(r.ReadInt32()==heights.instances && groups>=0 && groups<=heights.instances && n<=11);
                var names=new string[n];
                for(int i=0;i<n;i++) names[i]=Text(r,r.ReadUInt16());
                for(int i=0;i<groups;i++)
                {
                    r.ReadUInt16();
                    int id=r.ReadUInt16(),size=r.ReadUInt16();
                    Require(id<n);
                    for(int j=0;j<size;j++)
                    {
                        ulong key=r.ReadUInt64();
                        int flags=r.ReadByte();
                        bool wide=(flags&1)!=0;
                        long position=stream.Position;
                        int x=Value(r,wide),z=Value(r,wide);
                        Value(r,wide);
                        if(key==13553312488508563772UL && names[id]=="sign_post" &&
                            !wide && x==18269 && z==51008)
                        {
                            x+=48;
                            z+=102;
                            int h=Mathf.RoundToInt(Height(new Vector2(x*.04f-1024,z*.04f-1024))*100)-baseCm;
                            stream.Position=position;
                            using var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true);
                            w.Write((ushort)x);
                            w.Write((ushort)z);
                            w.Write(checked((ushort)h));
                            return;
                        }
                        r.ReadUInt16();
                        if((flags&4)!=0) { r.ReadByte(); r.ReadUInt16(); r.ReadInt16(); }
                        if((flags&8)!=0) Text(r,r.ReadUInt16());
                    }
                }
            }
            finally { stream.Position=start; }
        }
    }
}
