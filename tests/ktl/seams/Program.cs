using TileLab;
using UnityEngine;
using System.Reflection;
using System.Collections;
const int N=1024;
var flags=BindingFlags.NonPublic|BindingFlags.Static;
object Call(string method,params object[] args)=>typeof(KtlRoot).GetMethod(method,flags).Invoke(null,args);
Color32[] Load(string suffix){
    string id="podlaskie-"+suffix;
    string file=new[]{"q7-18-s25/final","q5-17-s25/combined/tiles","q5-07-s25/candidate"}
        .Select(p=>$"../../../artifacts/codex-ktl-{p}/{id}.ktl").First(File.Exists);
    var tile=new KtlReader.Tile(File.ReadAllBytes(file),2,1,KtlCatalog.Hash(KtlCatalog.Library));
    var prepared=Activator.CreateInstance(typeof(KtlRoot).Assembly.GetType("TileLab.KtlRoot+Prepared"),id,File.ReadAllBytes(file),CancellationToken.None);
    var roads=prepared.GetType().GetField("axes").GetValue(prepared);
    int idx=0;
    while(tile[idx].Type!=3) idx++;
    var raw=new byte[tile[idx].RawBytes];
    tile.Read(idx,raw);
    using var r=new BinaryReader(new MemoryStream(raw));
    int count=tile[idx].Count;
    if(r.ReadUInt32()!=count) throw new InvalidDataException();
    var pixels=new Color32[N*N];
    var faces=KtlRoot.SceneMasks(id)==null?null:new int[N*16];
    bool north=suffix=="092-092";
    foreach(var _ in (IEnumerable)Call("Rasterize",r,count,tile.Info.EastCm,tile.Info.NorthCm,pixels,faces,north,new KtlWater(),true,roads,new KtlForest(),null)){}
    if(faces!=null) Call("SetWeights",pixels,faces,north);
    if(faces!=null) Console.WriteLine($"{id} max last weight before boundary="+Enumerable.Range(0,N).SelectMany(j=>Enumerable.Range(1,15).Where(k=>faces[j*16+k]!=faces[j*16]).Select(k=>(int)pixels[north?(N-k)*N+j:j*N+N-k].a)).DefaultIfEmpty().Max());
    return pixels;
}
var last=Load("090-108");
for(int i=92;i>=87;i--){
    var p=Load($"092-{i:000}");
    if(i<92) Console.WriteLine(Enumerable.Range(0,N).Count(j=>p[N*N-N+j].r!=last[j].r || p[N*N-N+j].g!=last[j].g || p[N*N-N+j].b!=last[j].b));
    last=p;
}




