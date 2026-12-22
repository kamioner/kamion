using System;
using System.Collections.Generic;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    // Section 3 is a partition. On each supporting line the intervals on
    // either side are disjoint, even if only one ring has a split vertex.
    public sealed class KtlMargins
    {
        struct Edge
        {
            public int X,Y,U,V;
            public ulong Id;
        }
        readonly Dictionary<(int,int,long),List<Edge>> lines = new();
        readonly Dictionary<int,float> ink = new();
        const int Side=1024, Step=50;
        public int SharedSegments { get; private set; }

        public void Add(ulong id,int x,int y,int u,int v)
        {
            if (id==0 || (x==u && y==v) ||
                (x==u && (x==0 || x==51200)) || (y==v && (y==0 || y==51200))) return;
            int dx=u-x, dy=v-y;
            int a=Math.Abs(dx), b=Math.Abs(dy);
            while (b!=0) (a,b)=(b,a%b);
            if (dx<0 || (dx==0 && dy<0)) a=-a;
            dx/=a;
            dy/=a;
            var key=(dx,dy,(long)dx*y-(long)dy*x);
            if (!lines.TryGetValue(key,out var list)) lines[key]=list=new List<Edge>();
            list.Add(new Edge { X=x,Y=y,U=u,V=v,Id=id });
        }

        internal Action<int,int,int,int> OnSegment { get; set; }

        public void Trace()
        {
            foreach (var pair in lines)
            {
                var list=pair.Value;
                if (list.Count<2) continue;
                bool vertical=pair.Key.Item1==0;
                int Start(Edge e)=>vertical ? e.Y : e.X;
                int End(Edge e)=>vertical ? e.V : e.U;
                // Reverse winding gives the other side. Sweep ascending lower endpoints.
                list.Sort((a,b)=>Math.Min(Start(a),End(a)).CompareTo(Math.Min(Start(b),End(b))));
                Edge forward=default, reverse=default;
                foreach (var e in list)
                {
                    bool up=Start(e)<End(e);
                    // A replayed ring can repeat a side after its opposite was
                    // matched. The partition forbids other same-side overlaps.
                    Edge previous=up ? forward : reverse;
                    if (previous.Id==e.Id && Start(previous)==Start(e) && End(previous)==End(e))
                        continue;
                    if (up) forward=e;
                    else reverse=e;
                    if (forward.Id==reverse.Id || forward.Id==0 || reverse.Id==0) continue;
                    if (Math.Max(Start(forward),End(reverse))>=Math.Min(End(forward),Start(reverse))) continue;
                    SharedSegments++;
                    bool f=End(forward)<Start(reverse);
                    int x=up?e.X:e.U, y=up?e.Y:e.V;
                    int u=f?forward.U:reverse.X, v=f?forward.V:reverse.Y;
                    OnSegment?.Invoke(x,y,u,v);
                    Stroke(x,y,u,v,0);
                }
            }
            lines.Clear();
        }

        // Coordinates in 4 cm units. WORKING_VALUE: dense grass core with soft shoulders over 1.25 NMT
        // albedo texel. Keep maximum coverage at joints, never accumulate.
        void Stroke(double x,double y,double u,double v,double exclusion)
        {
            double dx=u-x, dy=v-y, length2=dx*dx+dy*dy;
            double radius=exclusion>0 ? exclusion : Step*1.25;
            int First(double q)=>Math.Max(0,(int)Math.Floor((q-radius)/Step));
            int Last(double q)=>Math.Min(Side-1,(int)Math.Floor((q+radius)/Step));
            for (int j=First(Math.Min(y,v));j<=Last(Math.Max(y,v));j++)
            {
                double py=(j+.5)*Step-y;
                double t0=dy==0 ? 0 : Math.Clamp(py/dy,0,1);
                double span=dy==0 ? 1 : radius/Math.Abs(dy);
                double left=x+dx*Math.Max(0,t0-span), right=x+dx*Math.Min(1,t0+span);
                for (int i=First(Math.Min(left,right));i<=Last(Math.Max(left,right));i++)
                {
                    double px=(i+.5)*Step-x;
                    double t=length2==0 ? 0 : Math.Clamp((px*dx+py*dy)/length2,0,1);
                    double a=px-t*dx,b=py-t*dy,d=Math.Sqrt(a*a+b*b);
                    if (d>=radius) continue;
                    int index=j*Side+i;
                    if (exclusion>0) ink.Remove(index);
                    else
                    {
                        ink.TryGetValue(index,out float old);
                        ink[index]=Math.Max(old,(float)(1-d*d/(radius*radius)));
                    }
                }
            }
        }

        public static float HalfWidth(string highway)=>highway switch {
            "primary" or "trunk" or "motorway" => 3.5f,
            "service" or "track" => 1.75f, _ => 3f };

        // WORKING_VALUE: fade over two texels into the shared unpainted cut.
        public static float EdgeWeight(int index)
        {
            int x=index%Side, y=index/Side;
            int distance=Math.Min(Math.Min(x,Side-1-x),Math.Min(y,Side-1-y));
            return Math.Min(1f,distance*.5f);
        }

        public void Paint(Color32[] pixels,byte[] kinds,List<object> roads)
        {
            if (ink.Count==0) return;
            foreach (var item in roads)
            {
                var edge=Obj(item);
                var coords=Arr(edge["coords_cm4"]);
                // Gravel plus half a texel diagonal, WORKING_VALUE.
                double half=edge.TryGetValue("half_width_cm",out var width) ? Num(width)*.01 : HalfWidth(Str(edge["highway"]));
                double cutoff=(half+.75+Math.Sqrt(2))*25;
                for (int i=1;i<coords.Count;i++)
                {
                    var a=Arr(coords[i-1]);
                    var b=Arr(coords[i]);
                    Stroke(Num(a[0]),Num(a[1]),Num(b[0]),Num(b[1]),cutoff);
                }
            }
            foreach (var p in ink)
                if (kinds[p.Key]==1)
                    {
                    var land=pixels[p.Key];
                    float weight=p.Value*EdgeWeight(p.Key);
                    var grass=Color32.Lerp(land,new Color32(49,76,39,255),weight);
                    // Preserve categorical alpha. The continuous ink weight remains in RGB.
                    grass.a=land.a!=255 && weight>=.5f ? (byte)25 : land.a;
                    pixels[p.Key]=grass;
                }
        }
    }
}
