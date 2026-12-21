param($copy="artifacts/check08",$dir="F:/kamion-archiwum/ktl-podlasie")
$ErrorActionPreference="Stop"
$world="$copy/game/Assets/_Project/World/Runtime"
$target="$copy/probe"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "$world/Streaming/KtlReader.cs","$world/Streaming/KtlCatalog.cs","$world/MiniJson.cs" $target
function SliceSource($path,$first,$last){
    $v=Get-Content $path -Raw
    $i=$v.IndexOf($first)
    $v.Substring($i,$v.IndexOf($last,$i)-$i)
}
$root=SliceSource "$world/Procedural/KtlRoot.cs" "static BinaryReader Section" "public float Height"
$clock=Get-Content "$world/Streaming/WorldStreamer.cs" -Raw
$clock=$clock.Substring($clock.LastIndexOf("namespace Game.World.Streaming"))
$state=SliceSource "$world/Streaming/StreamingPolicy.cs" "public enum TileState" "public enum StreamOp"
$edge=SliceSource "$world/Streaming/EdgeClosureRules.cs" "public static bool SeamReady" "/// <summary>"
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>' | Set-Content "$target/probe.csproj"
@"
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using Game.World.Streaming;
using TileLab;
using static Game.World.Import.MiniJson;
$clock
class Probe {
$state
$edge
static class Mathf {
    public static float Lerp(float a,float b,float t)=>a+(b-a)*t;
    public static int RoundToInt(float v)=>(int)MathF.Round(v);
}
$root
}
static void Main(string[] args){
    var catalog=new KtlCatalog(args[0]);
    var hash=KtlCatalog.Hash(KtlCatalog.Library);
    double now=0;
    var ledger=new KtlFrame(()=>now);
    int n=0;
    for(int i=92;i>=87;i--){
        var id="podlaskie-092-0"+i;
        var data=catalog.Read(id,hash,default);
        var p=new Prepared(id,data,default);
        if(p.samples.Length==0 || p.steps.Length!=1024) throw new Exception();
        Console.WriteLine($"{id} bytes={data.Length} samples={p.samples.Length} edges={p.edges} houses={p.houses} points={p.instances}");
        if(SeamReady(TileState.Ready,TileState.Activating,true,false)) throw new Exception();
        using(ledger.Measure()) now+=2;
        if(++n%2==0){
            if(ledger.Available || ledger.Ms!=4) throw new Exception();
            ledger.Begin(n);
        }
        try { new Prepared(id,data,new CancellationToken(true)); throw new Exception(); }
        catch(OperationCanceledException){}
        data[^1]^=1;
        try { new Prepared(id,data,default); throw new Exception(); }
        catch(InvalidDataException){}
    }
    Console.WriteLine("PASS 6 decodes, 6 cancellations, 6 corruptions, seam closed, synthetic 2+2ms ledger");
}
}
"@ | Set-Content "$target/Probe.cs"
dotnet run --project $target -- $dir
if($LASTEXITCODE){throw "probe"}
