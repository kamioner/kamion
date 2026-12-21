param([string]$run='before',[int]$from=0)
$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$id='codex-ktl-q6-16-s25'
$out="$PSScriptRoot/$run"
New-Item -ItemType Directory -Force $out | Out-Null
$p='game/Assets/_Project/World/Runtime/Procedural'
$review="$p/KtlReview.cs"
$points="$p/PointRenderer.cs"
$env:KTL_INPUT="$PSScriptRoot/input"
$env:KTL_OUT=$out
$nav='game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk8-korycin-02_route.bytes.meta'
if(git diff --name-only -- $review $points $nav){throw 'lab files dirty'}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $id
if($LASTEXITCODE){throw 'slot'}
try {
 $source=Get-Content $review -Raw
 $extra=@'
            foreach(string view in new[]{"road","near"})
            foreach(var line in File.ReadAllLines(Path.Combine(folder,"../"+view+".txt")))
            {
                if(!line.StartsWith(suffix+"-"+view+"-High-clear")) continue;
                var m=System.Text.RegularExpressions.Regex.Matches(line.Substring(line.IndexOf('(')),@"-?\d+\.\d+");
                float Num(int i)=>float.Parse(m[i].Value,System.Globalization.CultureInfo.InvariantCulture);
                var eye=new Vector3(Num(0),Num(1),Num(2));
                var aim=new Vector3(Num(3),Num(4),Num(5));
                yield return Photos(suffix+"-"+view,aim,eye-aim);
                if(suffix=="109-078" && view=="near"){
                    float fov=cam.fieldOfView;
                    cam.fieldOfView=8; // WORKING_VALUE, diagnostic only
                    yield return Photos(suffix+"-zoom",aim,eye-aim);
                    cam.fieldOfView=fov;
                }
            }
            foreach(var mf in go.GetComponentsInChildren<MeshFilter>())
                if(Array.IndexOf(new[]{"Walls","Lime","Timber","Masonry","Glazing","Doors","Roofs","Slate"},mf.name)>=0)
                    Debug.Log($"VILLAGE {suffix} {mf.name} {mf.sharedMesh.vertexCount/3}");
'@ 
 $source=$source.Replace('            Destroy(go);',$extra+"`n            Destroy(go);").Replace(',"095-140","096-142","101-139","121-090","090-108","092-092"','')
 Set-Content $review $source
 (Get-Content $points -Raw).Replace('mesh.uv != null && mesh.uv.Length == 0','!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)') | Set-Content $points
 function Invoke-LabStage($index,$key,$flags){
    if($index -lt $from){return}
    while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep -Seconds 60}
    if(Test-Path game/Temp/UnityLockfile){throw 'locked'}
    $log="$out/$key.log"
    $process=Start-Process $UnityExe -ArgumentList "-batchmode -buildTarget Win64 -projectPath $PWD/game -logFile $log $flags" -Wait -PassThru -WindowStyle Hidden
    "$key $($process.ExitCode)"
    if($process.ExitCode){Select-String -Path $log -Pattern 'error CS|Exception|IMPORT_RESULT|error :' |Select-Object -Last 8;throw $key}
 }
 $i=0
 foreach($region in 'dw678-11','knyszyn-w'){Invoke-LabStage $i $region "-quit -executeMethod Game.World.Import.RegionImporter.ImportBatch -region $region -tiers High -materialTier Medium -cityBudget B";$i++}
 if($run -ne 'before'){Invoke-LabStage 2 EditMode "-runTests -testPlatform EditMode -testFilter KtlFactoryTests.Village -testResults $out/EditMode.xml"}
 Invoke-LabStage 3 build '-quit -executeMethod TileLab.LabBuild.Review'
 while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep -Seconds 60}
 $process=Start-Process artifacts/codex-ktl-odbior-unity-s25/player/Probe.exe -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -ktl 1 -ktlDir $env:KTL_INPUT -review $out -logFile $out/player.log" -Wait -PassThru -WindowStyle Normal
 if($process.ExitCode -or (Get-ChildItem "$out/*.png").Count -ne 26){throw 'photos'}
 foreach($png in Get-ChildItem "$out/*.png"){
    if([int](magick identify -format "%k" $png.FullName) -le 1){throw $png.Name}
 }
}finally{
 git restore -- $review $points $nav game/ProjectSettings/QualitySettings.asset game/ProjectSettings/ProjectSettings.asset game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $id
}
