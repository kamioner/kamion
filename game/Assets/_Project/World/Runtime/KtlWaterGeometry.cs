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
        long twiceArea;

        public void BeginFace()
        {
            edges.Clear();
            levels.Clear();
            twiceArea=0;
        }

        public void Edge(int x,int y,int u,int v)
        {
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
        // Linear interpolation preserves clearance everywhere inside a triangle.
        struct Point
        {
            public double x,y,h;
            public Point(Vector3 p) { x=(p.x+1024d)*25; y=(p.z+1024d)*25; h=p.y; }
            public Vector3 Position => new((float)(x*.04-1024),(float)h+Clearance,(float)(y*.04-1024));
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
                for (int j=lo/200;j<=(hi-1)/200;j++)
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

                        for (int i=1;i+1<n;i++)
                        {
                            var origin=p[0].Position;
                            var u=p[i].Position-origin;
                            var v=p[i+1].Position-origin;
                            if (u.z*v.x<=u.x*v.z) continue;
                            triangles.Add(Index(origin));
                            triangles.Add(Index(p[i].Position));
                            triangles.Add(Index(p[i+1].Position));
                        }
                    }
                }
            }
        }
    }

}
