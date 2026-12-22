using TileLab;
using UnityEngine;
using System.Reflection;
using System.Text.Json;
using System.Runtime.InteropServices;

const int N=1024;
var root=typeof(KtlRoot);
const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Static;
object Call(string method,params object[] values)=>root.GetMethod(method,Hidden).Invoke(null,values);
float[] Components(Vector4 v)=>new[]{v.x,v.y,v.z,v.w};
var scale=(Vector2)Call("CoverScale");
var grade=Components((Vector4)root.GetField("CrossingGrade",Hidden).GetValue(null));
var dir=args[0];
Directory.CreateDirectory(dir);
var inputs=args.Length>1 ? new[]{args[1]} :
    new[]{"q7-18-s25/final","q5-17-s25/combined/tiles","q5-07-s25/candidate"}
        .Select(p=>"../../../artifacts/codex-ktl-"+p).ToArray();

foreach(var suffix in new[]{"090-108","092-092","092-091","092-090","092-089","092-088","092-087"})
for(int visit=0;visit<2;visit++)
{
    string id="podlaskie-"+suffix;
    string file=inputs.Select(p=>Path.Combine(p,id+".ktl")).First(File.Exists);
    var type=root.Assembly.GetType("TileLab.KtlRoot+Prepared",true);
    var input=Activator.CreateInstance(type,id,File.ReadAllBytes(file),CancellationToken.None);
    object Field(string name)=>type.GetField(name).GetValue(input);
    using var r=(BinaryReader)Field("cover");
    using var buildings=(BinaryReader)Field("buildings");
    using var points=(BinaryReader)Field("points");
    int count=(int)Field("faces");
    if(r.ReadUInt32()!=count) throw new InvalidDataException();
    var pixels=new Color32[N*N];
    var masks=(byte[])Call("PrepareCover",id,r,count,Field("eastCm"),Field("northCm"),
        pixels,new KtlWater(),Field("axes"),new KtlForest(),null);
    bool north=suffix=="092-092";
    byte[] Row(int offset,int stride)=>MemoryMarshal.AsBytes(
        Enumerable.Range(0,N).Select(i=>pixels[offset+i*stride]).ToArray().AsSpan()).ToArray();
    var result=new {
        east=Field("east"),north=Field("north"),masks,grade,
        scale=new[]{scale.x,scale.y},
        tile=Components((Vector4)Call("EdgeProjection",north,false)),
        scene=Components((Vector4)Call("EdgeProjection",north,true)),
        top=Row(N*(N-1),1),bottom=Row(0,1),right=Row(N-1,N)
    };
    File.WriteAllText(Path.Combine(dir,$"{suffix}-{visit}.json"),JsonSerializer.Serialize(result));
    if(visit==0)
    {
        if(masks!=null)
        {
            // Recover the centre-face IDs before publication and compare Q8
            // and current weights at the last texel of each clipped run.
            r.BaseStream.Position=4;
            var faces=new int[N*16];
            var raw=new Color32[N*N];
            var raster=(System.Collections.IEnumerable)Call("Rasterize",r,count,Field("eastCm"),Field("northCm"),
                raw,faces,north,new KtlWater(),true,Field("axes"),new KtlForest(),null);
            foreach(var _ in raster) {}
            int single=0,stops=0,oldMax=0,newMax=0;
            for(int j=0;j<N;j++)
            {
                int k=1;
                while(k<16 && faces[16*j+k]==faces[16*j]) k++;
                int Weight(int d)=>pixels[north ? (N-1-d)*N+j : j*N+N-1-d].a;
                if(Weight(0)!=255 || Enumerable.Range(k,17-k).Any(d=>Weight(d)!=0))
                    throw new InvalidDataException("Profile crossed parcel");
                if(k==16) continue;
                if(k==1) { single++; continue; }
                stops++;
                oldMax=Math.Max(oldMax,(int)Math.Round(255*KtlRoot.SceneWeight(2*k-1)));
                newMax=Math.Max(newMax,Weight(k-1));
            }
            Console.WriteLine($"{id} one_texel={single} runs_2_to_15={stops} max_last_Q8={oldMax} max_last_Q9={newMax}");
        }
        r.BaseStream.Position=0;
        using var section=File.Create(Path.Combine(dir,suffix+".bin"));
        r.BaseStream.CopyTo(section);
    }
}
