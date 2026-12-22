using TileLab;
using UnityEngine;
using System.Reflection;
using System.Text.Json;
using System.Runtime.InteropServices;

const int N=1024;
var root=typeof(KtlRoot);
const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Static;
object Call(string method,params object[] values)=>root.GetMethod(method,Hidden).Invoke(null,values);
var inputs=Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
var crowns=Enumerable.Repeat(new Color32(57,78,52,255),24*24).ToArray();
root.GetField("canopy",Hidden).SetValue(null,crowns);
Color32[] west=null;
foreach(var suffix in new[]{"109-078","110-078","109-079","080-080"})
{
    string id="podlaskie-"+suffix;
    string file=Path.Combine(inputs,id+".ktl");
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
        pixels,new KtlWater(),Field("axes"),new KtlForest(),crowns);
    if(masks!=null) throw new InvalidDataException();
    r.BaseStream.Position=4;
    var baseline=KtlRoot.CoverPixels(r,count,(long)Field("eastCm"),(long)Field("northCm"),true,(List<object>)Field("axes"));
    var histogram=new int[5];
    for(int i=0;i<pixels.Length;i++)
    {
        var p=pixels[i];
        var b=baseline[i];
        if(p.r!=b.r || p.g!=b.g || p.b!=b.b) throw new InvalidDataException($"RGB {id} {i}");
        if(p.a!=255 && (p.a<1 || p.a>25)) throw new InvalidDataException($"tag {p.a}");
        histogram[p.a==255 ? 4 : (p.a-1)/8]++;
    }
    Console.WriteLine($"{id} RGB exact, crop0/1/2 margin other: {string.Join(" ",histogram)}");
    if(suffix=="109-078")
    {
        west=pixels;
        if(histogram.Any(n=>n==0)) throw new InvalidDataException();
    }
    if(suffix=="110-078" || suffix=="109-079")
    {
        bool north=suffix=="109-079";
        int mismatch=Enumerable.Range(0,N).Count(j=>west[north ? N*(N-1)+j : j*N+N-1].a!=pixels[north ? j : j*N].a);
        Console.WriteLine($"edge tag mismatches {mismatch}/{N}");
        if(mismatch>0) throw new InvalidDataException();
    }
}
