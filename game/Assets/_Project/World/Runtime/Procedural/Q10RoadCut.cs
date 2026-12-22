using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileLab
{
    // One worker per tile. Insert the pavement first, then the uncovered apron,
    // then shoulders. A mask owns its footprint including its boundary height.
    sealed class Q10RoadCut
    {
        readonly struct Vertex
        {
            public readonly Vector3 p;
            public readonly Vector2 uv;
            public Vertex(Vector3 p,Vector2 uv) => (this.p,this.uv)=(p,uv);
        }

        readonly struct Face
        {
            public readonly Vertex a,b,c;
            public Face(Vertex a,Vertex b,Vertex c) => (this.a,this.b,this.c)=(a,b,c);
        }

        readonly struct Mask
        {
            public readonly Vector3 a,b,c;
            public readonly int owner;
            public Mask(Vector3 a,Vector3 b,Vector3 c,int owner) =>
                (this.a,this.b,this.c,this.owner)=(a,b,c,owner);
        }

        // Fixed blocks avoid temporarily duplicating the full index on growth.
        const int Block=2048;
        readonly List<Mask[]> blocks=new();
        int count;
        Mask At(int i)=>blocks[i/Block][i%Block];
        readonly Dictionary<(Vector3,Vector2),int> vertices=new();
        Geometry current;
        void Add(Geometry g,Vertex v)
        {
            if(current!=g)
            {
                vertices.Clear();
                current=g;
            }
            if(!vertices.TryGetValue((v.p,v.uv),out int id))
            {
                vertices.Add((v.p,v.uv),id=g.points.Count);
                g.points.Add(v.p);
                g.uvs.Add(v.uv);
            }
            g.indices.Add(id);
        }

        readonly Dictionary<(int,int),List<int>> cells=new();
        readonly HashSet<int> seen=new();
        readonly List<int> hits=new();
        readonly Vertex[] polygon=new Vertex[8], inside=new Vertex[8], outside=new Vertex[8];
        List<Face> pending=new(), next=new();

        static double Side(Vector3 a,Vector3 b,Vector3 p) =>
            ((double)b.z-a.z)*(p.x-(double)a.x)-((double)b.x-a.x)*(p.z-(double)a.z);

        static bool Apart(Vector3 a,Vector3 b,Vector3 x,Vector3 y,Vector3 z) =>
            Side(a,b,x)<=0 && Side(a,b,y)<=0 && Side(a,b,z)<=0;

        static bool Separate(Vector3 a,Vector3 b,Vector3 c,Vector3 x,Vector3 y,Vector3 z) =>
            Apart(a,b,x,y,z) || Apart(b,c,x,y,z) || Apart(c,a,x,y,z);

        // WORKING_VALUE 8 m grid. Keep insertion order even across cell boundaries.
        void Visit(Vector3 a,Vector3 b,Vector3 c,int owner,int id=-1)
        {
            int Cell(float f)=>Mathf.FloorToInt(f/8);
            int x0=Cell(Math.Min(a.x,Math.Min(b.x,c.x))), x1=Cell(Math.Max(a.x,Math.Max(b.x,c.x)));
            int z0=Cell(Math.Min(a.z,Math.Min(b.z,c.z))), z1=Cell(Math.Max(a.z,Math.Max(b.z,c.z)));
            bool insert=id>=0;
            for(int x=x0;x<=x1;x++)
            for(int z=z0;z<=z1;z++)
            {
                if(!cells.TryGetValue((x,z),out var list))
                {
                    if(!insert) continue;
                    cells[(x,z)]=list=new List<int>();
                }
                if(insert) list.Add(id);
                else foreach(int i in list)
                {
                    var m=At(i);
                    if(m.owner==owner || seen.Contains(i)) continue;
                    if(!Separate(a,b,c,m.a,m.b,m.c) && !Separate(m.a,m.b,m.c,a,b,c)) { seen.Add(i); hits.Add(i); }
                }
            }
        }

        static Vertex Cross(Vertex a,Vertex b,double da,double db,Vector3 p,Vector3 q)
        {
            double t=da/(da-db);
            float Mix(float x,float y)=>(float)(x+t*((double)y-x));
            var v=new Vector3(Mix(a.p.x,b.p.x),Mix(a.p.y,b.p.y),Mix(a.p.z,b.p.z));
            var d=q-p;
            float u=((v.x-p.x)*d.x+(v.z-p.z)*d.z)/(d.x*d.x+d.z*d.z);
            if(u>=0 && u<=1) v.y=p.y+u*d.y;
            // Snap a rounded intersection to the existing corner on both faces.
            // WORKING_VALUE 0.1 mm, about one float ULP near the tile limit.
            bool Corner(Vector3 w)=>Math.Abs(v.x-w.x)<.0001f && Math.Abs(v.z-w.z)<.0001f;
            if(Corner(p)) v=p;
            else if(Corner(q)) v=q;
            else if(u>=0 && u<=1 && Side(p,q,v)<0)
            {
                // A T vertex rounded outside its receiving edge opens a hairline
                // crack. Round the dominant component toward the occupied side.
                float Step(float value,float direction)
                {
                    if(value==0) return direction>0 ? float.Epsilon : -float.Epsilon;
                    int bits=BitConverter.SingleToInt32Bits(value);
                    return BitConverter.Int32BitsToSingle(bits+((value>0)==(direction>0) ? 1 : -1));
                }
                if(Math.Abs(d.z)>=Math.Abs(d.x)) v.x=Step(v.x,d.z);
                else v.z=Step(v.z,-d.x);
            }
            return new Vertex(v,Vector2.Lerp(a.uv,b.uv,(float)t));
        }

        int Split(int count,Vector3 p,Vector3 q)
        {
            if(count<3) return 0;
            int n=0,m=0;
            Vertex a=polygon[count-1];
            double da=Side(p,q,a.p);
            for(int i=0;i<count;i++)
            {
                Vertex b=polygon[i];
                double db=Side(p,q,b.p);
                if(da*db<0)
                    inside[n++]=outside[m++]=Cross(a,b,da,db,p,q);
                if(db>=0) inside[n++]=b;
                if(db<=0) outside[m++]=b;
                a=b;
                da=db;
            }
            for(int i=2;i<m;i++)
                if(Side(outside[0].p,outside[i-1].p,outside[i].p)>1e-7) // WORKING_VALUE m² x2
                    next.Add(new Face(outside[0],outside[i-1],outside[i]));
            Array.Copy(inside,polygon,n);
            return n;
        }

        void Subtract(Face f,Mask m)
        {
            var a=f.a.p;
            var b=f.b.p;
            var c=f.c.p;
            if(Separate(a,b,c,m.a,m.b,m.c) || Separate(m.a,m.b,m.c,a,b,c))
            {
                next.Add(f);
                return;
            }
            polygon[0]=f.a;
            polygon[1]=f.b;
            polygon[2]=f.c;
            int n=Split(3,m.a,m.b);
            n=Split(n,m.b,m.c);
            Split(n,m.c,m.a);
        }

        void Draw(Geometry g,Vertex a,Vertex b,Vertex c)
        {
            pending.Clear();
            pending.Add(new Face(a,b,c));
            foreach(int i in hits)
            {
                next.Clear();
                foreach(var f in pending) Subtract(f,At(i));
                (pending,next)=(next,pending);
                if(pending.Count==0) break;
            }
            foreach(var f in pending) { Add(g,f.a); Add(g,f.b); Add(g,f.c); }
        }

        public void Quad(Geometry g,int owner,Vector3 a,Vector3 b,Vector3 c,Vector3 d,
            float left,float right,float from,float to)
        {
            var va=new Vertex(a,new Vector2(left,from));
            var vb=new Vertex(b,new Vector2(left,to));
            var vc=new Vertex(c,new Vector2(right,to));
            var vd=new Vertex(d,new Vector2(right,from));
            bool first=Side(a,b,c)>0,second=Side(a,c,d)>0;
            if(!first && !second) return;

            hits.Clear();
            seen.Clear();
            if(first) Visit(a,b,c,owner);
            if(second) Visit(a,c,d,owner);
            if(hits.Count==0 && first && second)
            {
                Add(g,va); Add(g,vb); Add(g,vc);
                Add(g,va); Add(g,vc); Add(g,vd);
            }
            else
            {
                hits.Sort();
                if(first) Draw(g,va,vb,vc);
                if(second) Draw(g,va,vc,vd);
            }
            // Index the original footprint once. Triangulation after subtraction
            // creates internal edges that must not subdivide later shoulders.
            if(first) Insert(a,b,c,owner);
            if(second) Insert(a,c,d,owner);
        }

        void Insert(Vector3 a,Vector3 b,Vector3 c,int owner)
        {
            if(count%Block==0) blocks.Add(new Mask[Block]);
            blocks[count/Block][count%Block]=new Mask(a,b,c,owner);
            Visit(a,b,c,owner,count++);
        }
    }
}
