param([switch]$PrepareOnly,[string]$Owner='codex-ktl-q4-06-s25',[switch]$SkipTests)
$ErrorActionPreference='Stop'
$a='C:/Users/matma/Documents/Claude/kamion/artifacts'
$d="$PWD/artifacts/$owner"
$r="game/Assets/_Project/World/Runtime/Procedural"
$l="$PWD/artifacts/QualityLab"
New-Item -ItemType Directory -Force "$l/Assets/Editor","$l/ProjectSettings","$l/Packages",$d | Out-Null
foreach($name in 'base.ktl','detail.ktl','props.txt'){
    if (-not (Test-Path "$d/$name")) { throw "Missing $d/$name" }
}
Copy-Item game/ProjectSettings/ProjectVersion.txt "$l/ProjectSettings"
Copy-Item game/Packages/*.json "$l/Packages"
foreach($file in 'TileGeometry','TerrainJobs','RoadJobs','TileScheduler','JunctionJobs','PointRenderer'){
    Copy-Item "$r/$file.cs" "$l/Assets"
}
Copy-Item "$r/../WorldInstanceSet.cs" "$l/Assets"
foreach($file in 'SkyModel','LightingPreset'){
    Copy-Item "game/Assets/_Project/Rendering/Runtime/Sky/$file.cs" "$l/Assets"
}
Get-ChildItem art-source/world/vegetation/impostor_tree_*.png -Exclude '*_n.png' | Copy-Item -Destination "$l/Assets"
$render="game/Assets/_Project/Rendering"
Copy-Item "$render/Resources/Sky/T_ClearClouds.png" "$l/Assets"
Copy-Item "$render/Shaders/KamionAtmosphere.hlsl" "$l/Assets"
# Shared HLSL in the built-in diagnostic player. Convert its linear output to gamma.
$sky=Get-Content "$render/Shaders/Sky.shader" -Raw
$sky.Replace(' "RenderPipeline" = "UniversalPipeline"','').Replace('Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl','KamionAtmosphere.hlsl').Replace('return half4(c, 1.0);','return half4(LinearToSRGB(saturate(c)), 1.0);') | Set-Content "$l/Assets/Sky.shader"
$atmosphere=Get-Content "$render/Runtime/Sky/WorldAtmosphere.cs" -Raw
('using UnityEngine; namespace Game.Rendering {' + $atmosphere.Substring($atmosphere.IndexOf('    public static class CloudNoise'))) | Set-Content "$l/Assets/CloudNoise.cs"
Copy-Item art-source/world/megascans/_generated/grass_surface/High/basecolor.png "$l/Assets/Grass.png"
Copy-Item art-source/world/cc0/_raw/asphalt_04/asphalt_04_diff_2k.jpg "$l/Assets/Asphalt.jpg"
Copy-Item art-source/world/cc0/_raw/gravel_floor_02/gravel_floor_02_diff_2k.jpg "$l/Assets/Gravel.jpg"
$src=Get-Content "$r/TileProbe.cs" -Raw
$code=$src.Substring(0,$src.IndexOf('            var host =')).Replace('using UnityEngine.Rendering.Universal;','')
$code=$code.Replace('stage = "instances";','if (!detailed) yield break;
            stage = "instances";')
$code=$code.Replace('white = profiles ?', 'if (detailed) shoulder.mainTexture=gravelMap;
            white = profiles ?')
$code+='            visible=set;
            Debug.Log($"KTL instances={matrices.Count} skipped={skipped}");
            yield return Pause();
        }
'
$code+=Get-Content "$PSScriptRoot/Adapter.txt" -Raw
$code+=Get-Content "$PSScriptRoot/Run.txt" -Raw
$code|Set-Content "$l/Assets/TileProbe.cs"
Copy-Item "$PSScriptRoot/Build.txt" "$l/Assets/Editor/Build.cs"
Copy-Item "$r/../../Import/GlbReader.cs","$r/../../Import/MiniJson.cs" "$l/Assets/Editor"
Copy-Item "$d/props.txt" "$l/props.txt"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd "$PSScriptRoot/pack_props.py" "$d/props.txt" "$d/library"
if ($LASTEXITCODE) { throw 'pack_props' }
New-Item -ItemType Directory -Force "$l/library" | Out-Null
Copy-Item "$d/library/manifest.json" "$l/library/manifest.json"
New-Item -ItemType Directory -Force "$l/library/maps" | Out-Null
Copy-Item "$d/library/maps/*" "$l/library/maps"
$libs=@(Get-Item Data/raw/derived/knyszyn-w/props/street_props.glb,art-source/world/vegetation/trees.glb)
foreach($name in (Get-Content "$d/props.txt") -like 'fab_*'){
    $libs+=Get-ChildItem art-source/world/megascans/_generated -Recurse -Filter "$name.glb" | Sort-Object FullName | Select-Object -First 1
}
$libs.FullName | Set-Content "$l/libs.txt"
Copy-Item "$PSScriptRoot/Props.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/Vegetation.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/VegetationShadow.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/Contact.shader" "$l/Assets"
Copy-Item game/Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl "$l/Assets"
Copy-Item "$PSScriptRoot/Ground.txt" "$l/Assets/Ground.shader"
if ($PrepareOnly) {return}
while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {
 if (-not $SkipTests) {
     cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$d/tests.log"
     Get-Content "$d/tests.log" -Tail 4
     if($LASTEXITCODE){Write-Warning 'pytest failed'}
 }
 while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
 . "$PWD/scripts/env.ps1"
 Repair-UnityLicenseVisibility
 $hubLicense = Get-ChildItem "$env:LOCALAPPDATA\Packages\*\LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml" -ErrorAction SilentlyContinue |
     Sort-Object LastWriteTime -Descending | Select-Object -First 1
 $localLicense = Join-Path $env:LOCALAPPDATA 'Unity\licenses\UnityEntitlementLicense.xml'
 if ($hubLicense -and ((-not (Test-Path $localLicense)) -or $hubLicense.LastWriteTime -gt (Get-Item $localLicense).LastWriteTime)) {
     New-Item -ItemType Directory -Force (Split-Path $localLicense) | Out-Null
     Copy-Item $hubLicense.FullName $localLicense -Force
 }
 $exe='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe'
 $proc=Start-Process $exe -Wait -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -quit -projectPath `"$l`" -buildTarget Win64 -executeMethod Build.Run -logFile `"$d/editor.log`""
 if($proc.ExitCode){Select-String "$d/editor.log" -Pattern 'error |Exception|failed' | Select-Object -Last 12; throw $proc.ExitCode}
 if(Select-String "$d/editor.log" -Quiet -Pattern 'Shader error in'){throw 'shader error'}
 foreach($mode in 'after'){
 while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
 & "$l/out/Diagnostic.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tileLab "$d" $mode -logFile "$d/$mode.log" | Out-Host
 if($LASTEXITCODE){throw $mode}
 Get-Content "$d/$mode.txt"
 }
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
