$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$name='codex-ktl-q6-13-s25'
$out=(Resolve-Path "artifacts/$name").Path
function Wait-PhoneRun { while(Test-Path '../../../artifacts/locks/PHONE_RUN'){Start-Sleep 60} }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $name
if($LASTEXITCODE){throw 'slot'}
try {
 foreach($region in 'dw678-11','knyszyn-w'){
  if(Test-Path "game/Assets/_Generated/World/$region/World_${region}_High_Tile.unity"){continue}
  Wait-PhoneRun
  pwsh scripts/import-region.ps1 -Region $region -Tiers High -BuildTarget Win64 *> "$out/$region.txt"
  if($LASTEXITCODE){throw $region}
 }
 $archive='F:/kamion-archiwum/ktl-podlasie'
 $manifest=Get-Content $archive/manifest.json -Raw | ConvertFrom-Json -AsHashtable
 $tiles=@{}
 New-Item -ItemType Directory -Force "$out/tiles" | Out-Null
 foreach($id in '109-078','082-085','087-063','080-080'){
  $key="podlaskie-$id"
  $tiles[$key]=$manifest.tiles[$key]
  Copy-Item "$archive/$key.ktl" "$out/tiles/"
  if((Get-FileHash "$out/tiles/$key.ktl").Hash -ne $tiles[$key].sha256){throw $key}
 }
 $manifest.tiles=$tiles
 $manifest | ConvertTo-Json -Depth 30 | Set-Content "$out/tiles/manifest.json"
 $w='game/Assets/_Project/World/Runtime/Procedural'
 $uv="$w/PointRenderer.cs"
 $review="$w/KtlReview.cs"
 $oldUV=[IO.File]::ReadAllBytes($uv)
 $oldReview=[IO.File]::ReadAllBytes($review)
 (Get-Content $uv -Raw).Replace('mesh.uv != null && mesh.uv.Length == 0','!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)') | Set-Content $uv
 (Get-Content $review -Raw).Replace(',"095-140","096-142","101-139","121-090","090-108","092-092"','') | Set-Content $review
 Wait-PhoneRun
 $code=Invoke-UnityBatch -BuildTarget Win64 -LogFile "$out/build.log" -Arguments @('-executeMethod','TileLab.LabBuild.Review')
 if($code){throw "build $code"}
 Wait-PhoneRun
 New-Item -ItemType Directory -Force "$out/photos" | Out-Null
 $proc=Start-Process artifacts/codex-ktl-odbior-unity-s25/player/Probe.exe -ArgumentList "-ktl 1 -ktlDir $out/tiles -review $out/photos -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-d3d11 -logFile $out/photos/player.log" -Wait -PassThru
 "probe=$($proc.ExitCode)"
} finally {
 if($oldUV){[IO.File]::WriteAllBytes($uv,$oldUV); [IO.File]::WriteAllBytes($review,$oldReview)}
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $name
}


