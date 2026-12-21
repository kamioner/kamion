using TileLab;
using System.Security.Cryptography;
using System.IO.Compression;
using Line = (int dx,int dy,long offset);
using Segment = (Point a,Point b);

var paths=File.ReadAllLines(args[0]);
var library=SHA256.HashData("ktl-library-1"u8);
var originals=new Dictionary<Segment,string>();
var cuts=new Dictionary<Line,List<Edge>>();
var totals=new SortedDictionary<string,long>();
using var csv=new StreamWriter(new GZipStream(File.Create(args[1]),CompressionLevel.Fastest));
csv.WriteLine("tile,edge,source,x_cm,y_cm,u_cm,v_cm,part_x_cm,part_y_cm,part_u_cm,part_v_cm,owner,decision");

void Count(string key) => totals[key]=totals.GetValueOrDefault(key)+1;
void Report(Edge e,Point a,Point b,string owner,string decision)
{
    Count(decision);
    csv.WriteLine($"{e.Tile},{e.Index},{e.Id},{e.A},{e.B},{a},{b},{owner},{decision}");
}

void Group(Dictionary<Line,List<Edge>> groups,Edge e)
{
    int x=e.B.X-e.A.X,y=e.B.Y-e.A.Y;
    int a=Math.Abs(x),b=Math.Abs(y);
    while(b!=0) (a,b)=(b,a%b);
    if(!e.Forward) a=-a;
    x/=a;
    y/=a;
    Line key=(x,y,(long)x*e.A.Y-(long)y*e.A.X);
    if(!groups.TryGetValue(key,out var list)) groups[key]=list=new();
    list.Add(e);
}

// Independent subdivision at every endpoint. A single input edge can
// contribute both a shared interval and an unmatched tail.
void Check(List<Edge> edges,bool border,HashSet<Segment> emitted)
{
    if(edges.Count==1)
    {
        var e=edges[0];
        Report(e,e.A,e.B,"",border?"cut_outer":"unpaired");
        return;
    }
    var ordered=edges.OrderBy(e=>e.Lo).ToArray();
    var points=ordered.SelectMany(e=>new[]{e.A,e.B}).Distinct().Order().ToArray();
    var active=new List<Edge>();
    int next=0;
    for(int i=1;i<points.Length;i++)
    {
        var a=points[i-1];
        var b=points[i];
        active.RemoveAll(e=>e.Hi==a);
        while(next<ordered.Length && ordered[next].Lo==a) active.Add(ordered[next++]);
        if(active.Count==0) continue;
        var first=active[0];
        bool shared=active.Any(e=>e.Forward!=first.Forward && e.Id!=first.Id);
        if(border || !shared)
        {
            string reason=active.Count==1 ? (border?"cut_outer":"unpaired") :
                border ? (active.Any(e=>e.Id!=first.Id)?"cut_different":"cut_continuation") :
                active.All(e=>e.Id==first.Id)?"same_source":"same_direction";
            foreach(var e in active) Report(e,a,b,"",reason);
            continue;
        }
        if(!emitted.Remove((a,b))) throw new InvalidDataException($"Missing {first} {a} {b}");
        var owner=first.Tile+"/"+first.Index;
        foreach(var e in active) Report(e,a,b,owner,e==first?"emit":"merged");
    }
}

for(int pass=0;pass<2;pass++)
{
    int tiles=0;
    foreach(var row in pass==0 ? paths : paths.Reverse())
    {
        var parts=row.Split(' ',2);
        var name=Path.GetFileNameWithoutExtension(parts[1]);
        var bytes=File.ReadAllBytes(parts[1]);
        if(!SHA256.HashData(bytes).AsSpan().SequenceEqual(Convert.FromHexString(parts[0])))
            throw new InvalidDataException(name);
        var tile=new KtlReader.Tile(bytes,2,1,library);
        int east=checked((int)tile.Info.EastCm),north=checked((int)tile.Info.NorthCm);
        Point World(int x,int y)=>new(east+4*x,north+4*y);
        int section=0;
        while(tile[section].Type!=3) section++;
        var data=new byte[tile[section].RawBytes];
        tile.Read(section,data);
        using var r=new BinaryReader(new MemoryStream(data));
        int faces=r.ReadInt32();
        if(faces!=tile[section].Count) throw new InvalidDataException(name);
        var groups=new Dictionary<Line,List<Edge>>();
        var emitted=new HashSet<Segment>();
        var margins=new KtlMargins();
        margins.OnSegment=(x,y,u,v)=>{
            Segment s=(World(x,y),World(u,v));
            if(!emitted.Add(s) || (pass==0 ? !originals.TryAdd(s,name) :
                !originals.Remove(s,out var owner) || owner!=name))
                throw new InvalidDataException($"Duplicate or changed owner {name} {s}");
        };
        int index=0;
        for(int f=0;f<faces;f++)
        {
            ulong id=r.ReadUInt64();
            int kind=r.ReadByte();
            r.ReadByte();
            r.ReadUInt16();
            int rings=r.ReadInt32();
            for(int j=0;j<rings;j++)
            {
                int n=r.ReadInt32();
                if(kind!=1) { r.BaseStream.Position+=4*n; continue; }
                int x0=r.ReadUInt16(),y0=r.ReadUInt16(),x=x0,y=y0;
                for(int k=1;k<=n;k++)
                {
                    int u=k==n?x0:r.ReadUInt16(),v=k==n?y0:r.ReadUInt16();
                    margins.Add(id,x,y,u,v);
                    if(pass==0)
                    {
                        var e=new Edge(name,++index,id,World(x,y),World(u,v));
                        Count("input");
                        if(id==0 || e.A==e.B) Report(e,e.A,e.B,"",id==0?"no_id":"zero");
                        else Group((x==u && x is 0 or 51200)||(y==v && y is 0 or 51200)?cuts:groups,e);
                    }
                    x=u;
                    y=v;
                }
            }
        }
        if(r.BaseStream.Position!=data.Length) throw new InvalidDataException(name);
        margins.Trace();
        if(pass==0)
        {
            foreach(var group in groups.Values) Check(group,false,emitted);
            if(emitted.Count!=0) throw new InvalidDataException($"Unexpected stroke {name}");
        }
        if(name.EndsWith("109-078")) Console.WriteLine($"{name} strokes {margins.SharedSegments}");
        tiles++;
    }
    Console.WriteLine($"pass {pass} tiles {tiles} remaining {originals.Count}");
}
if(originals.Count!=0) throw new InvalidDataException("Reload lost strokes");
foreach(var group in cuts.Values) Check(group,true,null);
foreach(var pair in totals) Console.WriteLine($"{pair.Key} {pair.Value}");

record struct Point(int X,int Y):IComparable<Point>
{
    public int CompareTo(Point p)=>X==p.X?Y.CompareTo(p.Y):X.CompareTo(p.X);
    public override string ToString()=>$"{X},{Y}";
}
record struct Edge(string Tile,int Index,ulong Id,Point A,Point B)
{
    public bool Forward=>A.CompareTo(B)<0;
    public Point Lo=>Forward?A:B;
    public Point Hi=>Forward?B:A;
}
