using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace TileLab
{
    // One batch per worker, in source ID order. The decoder validates spans, finite
    // coordinates and simple polygons. One exterior followed by its courtyard rings.
    [BurstCompile]
    public struct BuildingJobs : IJob
    {
        public struct House
        {
            public int FirstRing, RingCount, Floors;
            public int Wall, Roof; // shared library material IDs
            public float Floor, Plinth; // rural finished floor and top of foundation
            public int Trim;
            public float Ground, Eave, Ridge; // absolute local Y in metres
            public Vector2 Across; // unit normal to ridge in E,N (flat roof ignores it)
            public float RidgeOffset; // dot(Across, ridge point)
        }

        public struct Ring
        {
            public int First, Count; // E,N metres, optional repeated last point
        }

        // Per outgoing edge, resolved by the typology library. -1 means blank.
        // Entries index Floors consecutive far_plan rows, expanded by far_row_v.
        public struct Row
        {
            public int Material, BayOffset;
            public float V;
            public int FirstOpening, OpeningCount;
        }

        // Near facade_kit cells instead of a far row. Sorted, non-overlapping
        // horizontal spans, measured from the left as seen from outside.
        public struct Opening
        {
            public float Left, Width, Sill, Height;
            public Vector2 AtlasMin, AtlasMax;
            public int Material;
        }

        public struct Vertex
        {
            public Vector3 Position;
            public Vector2 UV; // atlas metres, same as buildings_mesh
        }

        public struct Triangle
        {
            public int A, B, C, Material;
        }

        [ReadOnly] public NativeArray<House> Houses;
        [ReadOnly] public NativeArray<Ring> Rings;
        [ReadOnly] public NativeArray<Vector2> Points;
        [ReadOnly] public NativeArray<int> FirstRow;
        [ReadOnly] public NativeArray<Row> Rows;
        [ReadOnly] public NativeArray<Opening> Openings;
        public NativeList<Vertex> Vertices;
        public NativeList<Triangle> Triangles;

        // Reused scratch, owned and disposed by caller like the output lists.
        public struct Crossing
        {
            public Vector2 Low, High;
            public float Along;
        }
        public NativeList<float> Cuts;
        public NativeList<Crossing> Hits;

        House house;
        Vector2 normal, tangent;
        float min, max;

        public void Execute()
        {
            for (int i = 0; i < Houses.Length; ++i)
            {
                house = Houses[i];
                if (house.Eave <= house.Ground || house.Ridge < house.Eave) continue;
                normal = house.Ridge > house.Eave ? house.Across : Vector2.up;
                tangent = new Vector2(normal.y, -normal.x);
                Cuts.Clear();
                for (int j = 0; j < house.RingCount; ++j)
                {
                    Ring ring = Rings[house.FirstRing + j];
                    for (int k = 0; k < ring.Count; ++k)
                        Cuts.Add(S(Points[ring.First + k]));
                }
                if (Cuts.Length < 3) continue;
                if (house.Ridge > house.Eave) Cuts.Add(house.RidgeOffset);
                Cuts.Sort();
                min = Cuts[0];
                max = Cuts[Cuts.Length - 1];
                if (max <= min || (house.Ridge > house.Eave &&
                    (house.RidgeOffset <= min || house.RidgeOffset >= max))) continue;

                for (int j = 0; j < house.RingCount; ++j)
                    Walls(Rings[house.FirstRing + j], j != 0);
                for (int j = 1; j < Cuts.Length; ++j)
                    if (Cuts[j] > Cuts[j-1]) Strip(Cuts[j-1], Cuts[j]);
            }
        }

        float S(Vector2 p) => Vector2.Dot(p, normal);

        float Height(float s)
        {
            if (house.Ridge == house.Eave) return house.Eave;
            float r = house.RidgeOffset;
            float t = s < r ? (s - min) / (r - min) : (max - s) / (max - r);
            return house.Eave + (house.Ridge - house.Eave) * t;
        }

        static Vertex V(Vector2 p, float y, float u, float v) => new Vertex
        {
            Position = new Vector3(p.x, y, p.y), UV = new Vector2(u, v)
        };

        // Trapezoids collapse to triangles at roof tips and gable ends.
        void Face(Vertex a, Vertex b, Vertex c, Vertex d, int material)
        {
            bool first = !a.Position.Equals(b.Position);
            bool second = !c.Position.Equals(d.Position);
            if (!first && !second) return;
            int start = Vertices.Length;
            Vertices.Add(a);
            if (first) Vertices.Add(b);
            Vertices.Add(c);
            if (second) Vertices.Add(d);
            Triangles.Add(new Triangle { A=start, B=start+1, C=start+2, Material=material });
            if (first && second)
                Triangles.Add(new Triangle { A=start, B=start+2, C=start+3, Material=material });
        }

        void Walls(Ring ring, bool hole)
        {
            double area = 0;
            for (int i = 0; i < ring.Count; ++i)
            {
                Vector2 a = Points[ring.First+i], b = Points[ring.First+(i+1)%ring.Count];
                area += (double)a.x*b.y - (double)b.x*a.y;
            }
            if (area == 0) return;
            for (int i = 0; i < ring.Count; ++i)
            {
                int edge = ring.First+i;
                Vector2 a = Points[edge], b = Points[ring.First+(i+1)%ring.Count];
                if ((area < 0) != hole) (a,b) = (b,a);
                float length = (b-a).magnitude;
                if (length == 0) continue;
                int row = FirstRow[edge];
                const float pitch = 3f, rowHeight = 2.8f; // facade_atlas.py
                float width = Mathf.Floor(length / pitch) * pitch;
                if (row < 0 || house.Floors <= 0)
                    Plain(a,b);
                else
                {
                    float inset = (length-width)/(2*length);
                    Vector2 left = a+(b-a)*inset, right = b-(b-a)*inset;
                    bool allFar = true;
                    for (int f = 0; f < house.Floors; ++f)
                        if (Rows[row+f].OpeningCount > 0) { allFar = false; break; }
                    if (allFar && width > 0 && inset > 0) { Plain(a,left); Plain(right,b); }
                    float bottom = house.Ground;
                    float baseY = house.Trim==0 ? bottom : house.Floor;
                    for (int f = 0; f < house.Floors; ++f)
                    {
                        Row plan = Rows[row+f];
                        float top = f+1 == house.Floors ? house.Eave :
                            baseY + (house.Eave-baseY)*(f+1)/house.Floors;
                        if (plan.OpeningCount > 0)
                            Near(a,b,length,bottom,top,plan);
                        else if (width == 0)
                            Panel(a,b,0,bottom,top);
                        else
                        {
                            if (!allFar && inset > 0)
                            {
                                Panel(a,left,0,bottom,top);
                                Panel(right,b,length*inset+width,bottom,top);
                            }
                            float u = plan.BayOffset*pitch, v = plan.V;
                            Face(V(left,bottom,u,v), V(left,top,u,v+rowHeight),
                                 V(right,top,u+width,v+rowHeight), V(right,bottom,u+width,v), plan.Material);
                        }
                        bottom = top;
                    }
                }
                if (house.Ridge == house.Eave) continue;
                float r = house.RidgeOffset;
                if ((S(a)-r)*(S(b)-r) < 0)
                {
                    Vector2 mid = At(a,b,r);
                    Gable(a,mid,Height(S(a)),house.Ridge,0,house.Eave);
                    Gable(mid,b,house.Ridge,Height(S(b)),(mid-a).magnitude,house.Eave);
                }
                else Gable(a,b,Height(S(a)),Height(S(b)),0,house.Eave);
            }
        }

        void Near(Vector2 a, Vector2 b, float length, float bottom, float top, Row row)
        {
            float cursor = 0;
            Vector2 previous = a;
            for (int i = 0; i < row.OpeningCount; ++i)
            {
                Opening cell = Openings[row.FirstOpening+i];
                float end = cell.Left + cell.Width;
                float sill = bottom + cell.Sill, head = sill + cell.Height;
                if (cell.Left < cursor || end > length || end <= cell.Left ||
                    sill < bottom || head > top || head <= sill) continue;
                Vector2 l = a+(b-a)*(cell.Left/length);
                Vector2 r = end == length ? b : a+(b-a)*(end/length);
                if (cell.Left > cursor) Panel(previous,l,cursor,bottom,top);
                if (sill > bottom) Panel(l,r,cell.Left,bottom,sill);
                if (head < top) Panel(l,r,cell.Left,head,top);
                previous = r;
                if (house.Trim!=0)
                    Reveal(ref l,ref r,ref sill,ref head,cell);
                Vector2 lo = cell.AtlasMin, hi = cell.AtlasMax;
                Face(V(l,sill,lo.x,lo.y), V(l,head,lo.x,hi.y),
                     V(r,head,hi.x,hi.y), V(r,sill,hi.x,lo.y), cell.Material);
                cursor = end;
            }
            if (cursor < length) Panel(previous,b,cursor,bottom,top);
        }

        // WORKING_VALUE metres. Recess towards the interior of the oriented ring.
        void Reveal(ref Vector2 l,ref Vector2 r,ref float sill,ref float head,Opening cell)
        {
            Vector2 axis=(r-l).normalized;
            Vector2 depth=new Vector2(-axis.y,axis.x)*.12f;
            Vector2 a=l+depth+axis*.085f, b=r+depth-axis*.085f;
            float low=sill+(cell.Material==2 ? .085f : .015f), high=head-.085f;
            float h=head-sill, w=cell.Width;
            Vertex bl=V(l,sill,0,0), tl=V(l,head,0,h), tr=V(r,head,w,h), br=V(r,sill,w,0);
            Vertex il=V(a,low,.12f,.12f), it=V(a,high,.12f,h-.12f),
                   ir=V(b,high,w-.12f,h-.12f), ib=V(b,low,w-.12f,.12f);
            Face(bl,tl,it,il,house.Trim);
            Face(tl,tr,ir,it,house.Trim);
            Face(tr,br,ib,ir,house.Trim);
            Face(br,bl,il,ib,5);
            if (cell.Material==2 && cell.Width>1)
            {
                Vector2 mid=(a+b)*.5f-depth*.25f;
                Vector2 x=mid-axis*.032f, y=mid+axis*.032f;
                Face(V(x,low,0,0),V(x,high,0,high-low),V(y,high,.064f,high-low),V(y,low,.064f,0),house.Trim);
            }
            l=a; r=b; sill=low; head=high;
        }

        void Panel(Vector2 a, Vector2 b, float u, float bottom, float top)
        {
            float end = u + (b-a).magnitude;
            if (house.Trim!=0 && bottom<house.Plinth)
            {
                float cap=Mathf.Min(top,house.Plinth);
                Face(V(a,bottom,u,0),V(a,cap,u,cap-bottom),V(b,cap,end,cap-bottom),V(b,bottom,end,0),3);
                if (cap>=top) return;
                bottom=cap;
            }
            float v = bottom-house.Ground, h = top-house.Ground;
            Face(V(a,bottom,u,v), V(a,top,u,h), V(b,top,end,h), V(b,bottom,end,v), house.Wall);
        }

        void Plain(Vector2 a, Vector2 b) => Panel(a,b,0,house.Ground,house.Eave);

        void Gable(Vector2 a, Vector2 b, float ha, float hb, float u, float y)
        {
            float end = u + (b-a).magnitude;
            float origin=house.Ground;
            Face(V(a,y,u,y-origin), V(a,ha,u,ha-origin), V(b,hb,end,hb-origin), V(b,y,end,y-origin), house.Wall);
        }

        Vector2 At(Vector2 a, Vector2 b, float s)
        {
            if (S(a) > S(b)) (a,b) = (b,a);
            if (s == S(a)) return a;
            if (s == S(b)) return b;
            return a + (b-a)*((s-S(a))/(S(b)-S(a)));
        }

        // Between consecutive vertex projections no edges change order. Pair all
        // crossings by parity, including holes, splitting both slopes at the ridge.
        void Strip(float low, float high)
        {
            Hits.Clear();
            for (int j = 0; j < house.RingCount; ++j)
            {
                Ring ring = Rings[house.FirstRing+j];
                for (int k = 0; k < ring.Count; ++k)
                {
                    Vector2 a = Points[ring.First+k], b = Points[ring.First+(k+1)%ring.Count];
                    if (S(a) > S(b)) (a,b) = (b,a);
                    if (S(a) > low || S(b) < high) continue;
                    var hit = new Crossing { Low=At(a,b,low), High=At(a,b,high) };
                    hit.Along = Vector2.Dot(hit.Low+hit.High,tangent);
                    int n = Hits.Length;
                    Hits.Add(hit);
                    while (n > 0 && Hits[n-1].Along > hit.Along)
                    {
                        Hits[n] = Hits[n-1];
                        --n;
                    }
                    Hits[n] = hit;
                }
            }
            float y0 = Height(low), y1 = Height(high);
            for (int i = 1; i < Hits.Length; i += 2)
            {
                Crossing l = Hits[i-1], r = Hits[i];
                Face(Tile(r.Low,y0,low), Tile(l.Low,y0,low),
                     Tile(l.High,y1,high), Tile(r.High,y1,high), house.Roof);
            }
        }

        Vertex Tile(Vector2 p, float y, float s) => V(p,y,Vector2.Dot(p,tangent),s);
    }
}
