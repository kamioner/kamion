using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TileLab
{
    // Section 3 coordinates in 4 cm units. Split each face at every ring
    // vertex latitude. Even-odd pairs bound convex strips, including islands.
    public sealed class KtlWater
    {
        public const float Clearance = .08f; // WORKING_VALUE, metres above visual NMT
        readonly struct Side
        {
            readonly int x, dx;
            public readonly int South, North;
            public Side(int x,int y,int u,int v)
            {
                this.x=x; dx=u-x; South=y; North=v;
            }
            public double At(double y) => x+dx*(y-South)/(North-South);
        }

        readonly struct Strip
        {
            public readonly Side Left, Right;
            public readonly int Bottom, Top;
            public readonly double Min, Max;
            public Strip(Side l,Side r,int bottom,int top)
            {
                Left=l; Right=r; Bottom=bottom; Top=top;
                Min=Math.Min(l.At(bottom),l.At(top));
                Max=Math.Max(r.At(bottom),r.At(top));
            }
        }

        readonly List<Side> edges=new();
        readonly SortedSet<int> levels=new();
        readonly List<Strip>[] rows=new List<Strip>[256];
        public bool Empty { get; private set; } = true;
        public double Area { get; private set; }
        public double Perimeter { get; private set; }
        // Index original shores only. Clipping a lake to a tile does not create land.
        // Coordinates in section units. WORKING_VALUE wet margin 2 m.
        const int Margin=50;
        readonly Dictionary<int,List<(int x,int y,int u,int v)>> shores=new();

        // Dense NMT border nodes are 50 units apart. Interpolate between
        // identical knots even when the two tiles have different scan rows.
        readonly List<(int side,int low,int high)> cuts=new();
        double Profile(double x,double y)
        {
            int side=x==0 ? 0 : x==51200 ? 1 : y==0 ? 2 : y==51200 ? 3 : -1;
            if (side<0) return BankFraction(x,y);
            double p=side<2 ? y : x;
            foreach (var cut in cuts)
            {
                if (cut.side!=side || p<cut.low || p>cut.high) continue;
                double a=Math.Max(cut.low,Math.Floor(p/50)*50);
                double b=Math.Min(cut.high,Math.Ceiling(p/50)*50);
                double Weight(double q) => Math.Min(1,Math.Min(
                    cut.low==0 ? 1 : (q-cut.low)/Margin,
                    cut.high==51200 ? 1 : (cut.high-q)/Margin));
                return a==b ? Weight(p) : Weight(a)+(Weight(b)-Weight(a))*(p-a)/(b-a);
            }
            return BankFraction(x,y);
        }
        void IndexShore(int x,int y,int u,int v)
        {
            if (x==u && y==v) return;
            if (x==u && (x==0 || x==51200))
            {
                cuts.Add((x==0 ? 0 : 1,Math.Min(y,v),Math.Max(y,v)));
                return;
            }
            if (y==v && (y==0 || y==51200))
            {
                cuts.Add((y==0 ? 2 : 3,Math.Min(x,u),Math.Max(x,u)));
                return;
            }
            for (int j=Math.Max(0,Math.Min(y,v)-Margin)/200;j<=Math.Min(51199,Math.Max(y,v)+Margin)/200;j++)
            for (int i=Math.Max(0,Math.Min(x,u)-Margin)/200;i<=Math.Min(51199,Math.Max(x,u)+Margin)/200;i++)
            {
                int key=j*256+i;
                if (!shores.TryGetValue(key,out var list)) shores.Add(key,list=new());
                list.Add((x,y,u,v));
            }
        }

        public double BankFraction(double x,double y)
        {
            int key=Math.Min(255,(int)y/200)*256+Math.Min(255,(int)x/200);
            if (!shores.TryGetValue(key,out var list)) return 1;
            double best=Margin*Margin;
            foreach (var e in list)
            {
                double dx=e.u-e.x,dy=e.v-e.y,a=x-e.x,b=y-e.y;
                double t=Math.Max(0,Math.Min(1,(a*dx+b*dy)/Math.Max(1,dx*dx+dy*dy)));
                a-=t*dx; b-=t*dy;
                best=Math.Min(best,a*a+b*b);
            }
            return Math.Sqrt(best)/Margin;
        }

        public bool ExcludesTree(float localX,float localZ)
        {
            double x=Math.Round((localX+1024d)*25), y=Math.Round((localZ+1024d)*25);
            if (x<0 || x>51200 || y<0 || y>51200) return false;
            if (BankFraction(x,y)<1) return true;
            var row=rows[Math.Min(255,(int)y/200)];
            if (row!=null)
                foreach (var strip in row)
                    if (y>=strip.Bottom && y<=strip.Top && x>=strip.Left.At(y) && x<=strip.Right.At(y)) return true;
            return false;
        }

        Vector3 SurfacePoint(Point p)
        {
            // Keep the NMT plane, close the offset continuously at the actual ring.
            return new Vector3((float)(p.x*.04-1024),(float)(p.h+Clearance*Profile(p.x,p.y)),
                (float)(p.y*.04-1024));
        }
        long twiceArea;

        public void BeginFace()
        {
            edges.Clear();
            levels.Clear();
            twiceArea=0;
        }

        public void Edge(int x,int y,int u,int v)
        {
            IndexShore(x,y,u,v);
            twiceArea+=(long)x*v-(long)y*u;
            Perimeter+=.04*Math.Sqrt((double)(x-u)*(x-u)+(double)(y-v)*(y-v));
            if (y==v) return;
            levels.Add(y);
            levels.Add(v);
            edges.Add(y<v ? new Side(x,y,u,v) : new Side(u,v,x,y));
        }

        public void EndFace()
        {
            Area+=Math.Abs(twiceArea)*.0008;
            edges.Sort((a,b)=>a.South.CompareTo(b.South));
            var active=new List<Side>();
            int next=0, bottom=-1;
            foreach (int top in levels)
            {
                if (bottom<0) { bottom=top; continue; }
                for (int i=active.Count-1;i>=0;i--)
                    if (active[i].North<=bottom) active.RemoveAt(i);
                while (next<edges.Count && edges[next].South<=bottom) active.Add(edges[next++]);
                if ((active.Count&1)!=0) throw new InvalidDataException("Open water ring");
                double mid=(bottom+top)*.5;
                active.Sort((a,b)=>a.At(mid).CompareTo(b.At(mid)));
                for (int i=0;i<active.Count;i+=2)
                {
                    var strip=new Strip(active[i],active[i+1],bottom,top);
                    for (int j=bottom/200;j<=(top-1)/200;j++)
                        (rows[j] ??= new List<Strip>()).Add(strip);
                    Empty=false;
                }
                bottom=top;
            }
        }

        // Clip the actual rendered triangles, including fans along mixed LODs.
        // A convex fan with an interior sample keeps narrow inlets above the bed.
        struct Point
        {
            public double x,y,h;
            public Point(Vector3 p) { x=(p.x+1024d)*25; y=(p.z+1024d)*25; h=p.y; }

            public double Distance(Strip s,int plane) => plane switch {
                0 => y-s.Bottom, 1 => s.Top-y, 2 => x-s.Left.At(y), _ => s.Right.At(y)-x
            };
        }

        static int Clip(Point[] input,int n,Point[] output,Strip s,int plane)
        {
            int m=0;
            Point a=input[n-1];
            double d=a.Distance(s,plane);
            for (int i=0;i<n;i++)
            {
                Point b=input[i];
                double e=b.Distance(s,plane);
                if (d*e<0)
                {
                    double t=d/(d-e);
                    output[m++]=new Point { x=a.x+t*(b.x-a.x), y=a.y+t*(b.y-a.y), h=a.h+t*(b.h-a.h) };
                }
                if (e>=0) output[m++]=b;
                a=b; d=e;
            }
            return m;
        }

        public void Build(Vector3[] ground,int[] indices,List<Vector3> vertices,List<int> triangles)
        {
            var lookup=new Dictionary<Vector3,int>();
            int Index(Vector3 point)
            {
                if (lookup.TryGetValue(point,out int index)) return index;
                index=vertices.Count;
                vertices.Add(point);
                lookup.Add(point,index);
                return index;
            }
            var p=new Point[8];
            var q=new Point[8];
            for (int k=0;k<indices.Length;k+=3)
            {
                var a=new Point(ground[indices[k]]);
                var b=new Point(ground[indices[k+1]]);
                var c=new Point(ground[indices[k+2]]);
                int lo=(int)Math.Min(a.y,Math.Min(b.y,c.y));
                int hi=(int)Math.Max(a.y,Math.Max(b.y,c.y));
                double west=Math.Min(a.x,Math.Min(b.x,c.x)), east=Math.Max(a.x,Math.Max(b.x,c.x));
                int first=Math.Max(0,lo/200), last=Math.Min(rows.Length-1,(hi-1)/200);
                if (hi<=0 || first>last) continue;
                for (int j=first;j<=last;j++)
                {
                    if (rows[j]==null) continue;
                    foreach (var s in rows[j])
                    {
                        if (j!=Math.Max(lo,s.Bottom)/200 || s.Bottom>=hi || s.Top<=lo ||
                            s.Min>=east || s.Max<=west) continue;
                        p[0]=a; p[1]=b; p[2]=c;
                        int n=3;
                        for (int plane=0;plane<4 && n>=3;plane++)
                        {
                            n=Clip(p,n,q,s,plane);
                            (p,q)=(q,p);
                        }

                        if (n<3) continue;
                        var center=new Point();
                        bool bank=false;
                        for (int i=0;i<n;i++)
                        {
                            center.x+=p[i].x/n;
                            center.y+=p[i].y/n;
                            center.h+=p[i].h/n;
                            bank |= BankFraction(p[i].x,p[i].y)<1;
                        }
                        var origin=SurfacePoint(bank ? center : p[0]);
                        for (int i=bank ? 0 : 1;i<(bank ? n : n-1);i++)
                        {
                            var left=SurfacePoint(p[i]);
                            var right=SurfacePoint(p[(i+1)%n]);
                            var u=left-origin;
                            var v=right-origin;
                            if (u.z*v.x<=u.x*v.z) continue;
                            triangles.Add(Index(origin));
                            triangles.Add(Index(left));
                            triangles.Add(Index(right));
                        }
                    }
                }
            }
        }
    }

}
