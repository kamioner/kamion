$ErrorActionPreference='Stop'
$base='artifacts/codex-ktl-q5-13-s25'
$run="$PSScriptRoot/check"
New-Item -ItemType Directory -Force $run | Out-Null
Copy-Item "$base/probe.csproj.txt" "$run/check.csproj"
Copy-Item game/Assets/_Project/World/Runtime/Streaming/KtlReader.cs $run
$path='game/Assets/_Project/World/Runtime/Procedural/KtlCover.cs'
foreach($ns in 'Before','TileLab'){
 $src=if($ns -eq 'Before'){(git show "3e33bf7237:$path") -join "`n"}else{Get-Content $path -Raw}
 # Keep CoverPixels and the actual scan converter. Disable optional layers for the base mask.
 $src=$src.Substring(0,$src.IndexOf('        // Q5-10.'))+'const int Band=16;'+$src.Substring($src.IndexOf('        public static Color32[] CoverPixels'))
 $src.Replace('namespace TileLab',"namespace $ns") | Set-Content "$run/$ns.cs"
 $support=(Get-Content "$base/Partial.cs" -Raw).Replace('namespace TileLab',"namespace $ns")
 $support+@"
namespace $ns {
 class KtlForest { public void Span(int a,int b,int c,byte d){} }
 class KtlMargins {
 public void Add(ulong s,int a,int b,int c,int d){}
 public void Trace(){}
 public void Paint(Color32[] a,byte[] b,System.Collections.Generic.List<object> c){}
 }
 class KtlWater {
 public bool Empty=>true;
 public void BeginFace(){}
 public void Edge(int a,int b,int c,int d){}
 public void EndFace(){}
 public double BankFraction(double x,double y)=>1;
 }
}
"@ | Set-Content "$run/support$ns.cs"
}
$probe=Get-Content "$base/Probe.cs" -Raw
$probe=$probe.Substring(0,$probe.IndexOf('new Game.Tests'))+$probe.Substring($probe.IndexOf('foreach(string id'))
$probe=$probe.Replace('Before.KtlRoot.Rasterize(r,n,e,f,before);','before=Before.KtlRoot.CoverPixels(r,n,e,f,false,null);').Replace('KtlRoot.Rasterize(input,input.ReadInt32(),e,f,a);','KtlRoot.CoverPixels(input,input.ReadInt32(),e,f,false,null).CopyTo(a,0);')
$probe=$probe.Replace('var style=new','var oldStyle=new Before.KtlRoot.FieldFallback(source,variant); var style=new').Replace('if(mask[i] ||','if(!before[i].Equals(oldStyle.Sample((int)(e/200)+x,(int)(f/200)+y)) || mask[i] ||')
$probe=$probe.Replace('int holes=0','long oldDiff=0,newDiff=0,pairs=0; int holes=0').Replace('mask[i]=true;size++;','
                for(int step=1;step<=1024;step*=1024){
                    if(step==1 ? x==0 : y==0)continue;
                    if(!mask[i-step])continue;
                    oldDiff+=Math.Abs(before[i].r-before[i-step].r);
                    newDiff+=Math.Abs(after[i].r-after[i-step].r);
                    pairs++;
                }
                mask[i]=true;size++;').Replace('reload=OK','reload=OK meanAbsDeltaR={(double)oldDiff/pairs:F4}->{(double)newDiff/pairs:F4}')
$probe=$probe.Replace('Draw(after); Draw(again);','
    Draw(after); Draw(again);
    double Measure(bool old){
        using var input=Open();
        int count=input.ReadInt32();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var pixels=old ? Before.KtlRoot.CoverPixels(input,count,e,f,false,null) : KtlRoot.CoverPixels(input,count,e,f,false,null);
        GC.KeepAlive(pixels);
        return timer.Elapsed.TotalMilliseconds;
    }
    var prior=new List<double>(); var current=new List<double>();
    for(int k=0;k<24;k++){
        bool old=(k%4==0 || k%4==3);
        double ms=Measure(old);
        if(k>=6)(old?prior:current).Add(ms);
    }
    prior.Sort(); current.Sort();
    Console.WriteLine($"{id} median CPU ms {prior[4]:F2} -> {current[4]:F2}");')
$probe | Set-Content "$run/Probe.cs"
dotnet run -c Release --project $run
if($LASTEXITCODE){throw 'mask check'}


