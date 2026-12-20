param([switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
$owner = 'codex-ktl-q4-09-s25'
$mainArt = 'C:/Users/matma/Documents/Claude/kamion/artifacts'
$d = "$PWD/artifacts/$owner"
$q = "$PWD/tools/tilelab/quality"
$r = "game/Assets/_Project/World/Runtime/Procedural"
$l = "$PWD/artifacts/InletsLab"
$srcBase = "$mainArt/codex-ktl-q4-02-s25"

New-Item -ItemType Directory -Force "$l/Assets/Editor", "$l/ProjectSettings", "$l/Packages", $d | Out-Null
Copy-Item "$srcBase/base.ktl" "$d/base.ktl" -Force
Copy-Item "$srcBase/detail.ktl" "$d/before.ktl" -Force
Copy-Item "$srcBase/props.txt" "$d/props.txt" -Force

cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/lab_profile.py "$d/base.ktl" Data/Regions/knyszyn-w/roads.graph.json "$d/detail.ktl" --inlets
if ($LASTEXITCODE) { throw 'lab_profile failed' }
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/tilelab/inlets/check.py "$d" | Tee-Object "$d/check.txt"
if ($LASTEXITCODE) { throw 'check.py failed' }

Copy-Item game/ProjectSettings/ProjectVersion.txt "$l/ProjectSettings" -Force
Copy-Item game/Packages/*.json "$l/Packages" -Force
foreach ($file in 'TileGeometry', 'TerrainJobs', 'RoadJobs', 'TileScheduler', 'JunctionJobs', 'PointRenderer') {
    Copy-Item "$r/$file.cs" "$l/Assets" -Force
}
Copy-Item "$r/../WorldInstanceSet.cs" "$l/Assets" -Force
foreach ($file in 'SkyModel', 'LightingPreset') {
    Copy-Item "game/Assets/_Project/Rendering/Runtime/Sky/$file.cs" "$l/Assets" -Force
}
Get-ChildItem art-source/world/vegetation/impostor_tree_*.png -Exclude '*_n.png' | Copy-Item -Destination "$l/Assets" -Force
$render = "game/Assets/_Project/Rendering"
Copy-Item "$render/Resources/Sky/T_ClearClouds.png" "$l/Assets" -Force
Copy-Item "$render/Shaders/KamionAtmosphere.hlsl" "$l/Assets" -Force
$sky = Get-Content "$render/Shaders/Sky.shader" -Raw
$sky.Replace(' "RenderPipeline" = "UniversalPipeline"', '').Replace('Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl', 'KamionAtmosphere.hlsl').Replace('return half4(c, 1.0);', 'return half4(LinearToSRGB(saturate(c)), 1.0);') | Set-Content "$l/Assets/Sky.shader"
$atmosphere = Get-Content "$render/Runtime/Sky/WorldAtmosphere.cs" -Raw
('using UnityEngine; namespace Game.Rendering {' + $atmosphere.Substring($atmosphere.IndexOf('    public static class CloudNoise'))) | Set-Content "$l/Assets/CloudNoise.cs"
Copy-Item art-source/world/megascans/_generated/grass_surface/High/basecolor.png "$l/Assets/Grass.png" -Force
Copy-Item art-source/world/cc0/_raw/asphalt_04/asphalt_04_diff_2k.jpg "$l/Assets/Asphalt.jpg" -Force
Copy-Item art-source/world/cc0/_raw/gravel_floor_02/gravel_floor_02_diff_2k.jpg "$l/Assets/Gravel.jpg" -Force

$src = Get-Content "$r/TileProbe.cs" -Raw
$code = $src.Substring(0, $src.IndexOf('            var host =')).Replace('using UnityEngine.Rendering.Universal;', '')
$code = $code.Replace('stage = "instances";', 'if (!detailed) yield break;
            stage = "instances";')
$code = $code.Replace('white = profiles ?', 'if (detailed) shoulder.mainTexture=gravelMap;
            white = profiles ?')
$code += '            visible=set;
            Debug.Log($"KTL instances={matrices.Count} skipped={skipped}");
            yield return Pause();
        }
'
$code += Get-Content "$q/Adapter.txt" -Raw
$code += Get-Content "$PSScriptRoot/Run.txt" -Raw
$code | Set-Content "$l/Assets/TileProbe.cs"

Copy-Item "$q/Build.txt" "$l/Assets/Editor/Build.cs" -Force
Copy-Item "$r/../../Import/GlbReader.cs", "$r/../../Import/MiniJson.cs" "$l/Assets/Editor" -Force
Copy-Item "$d/props.txt" "$l/props.txt" -Force
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd "$q/pack_props.py" "$d/props.txt" "$d/library"
if ($LASTEXITCODE) { throw 'pack_props failed' }
New-Item -ItemType Directory -Force "$l/library/maps" | Out-Null
Copy-Item "$d/library/manifest.json" "$l/library/manifest.json" -Force
Copy-Item "$d/library/maps/*" "$l/library/maps" -Force
$libs = @(Get-Item Data/raw/derived/knyszyn-w/props/street_props.glb, art-source/world/vegetation/trees.glb)
foreach ($name in (Get-Content "$d/props.txt") -like 'fab_*') {
    $libs += Get-ChildItem art-source/world/megascans/_generated -Recurse -Filter "$name.glb" | Sort-Object FullName | Select-Object -First 1
}
$libs.FullName | Set-Content "$l/libs.txt"
Copy-Item "$q/Props.shader", "$q/Vegetation.shader" "$l/Assets" -Force
Copy-Item game/Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl "$l/Assets" -Force
Copy-Item "$q/Ground.txt" "$l/Assets/Ground.shader" -Force

if ($PrepareOnly) { return }

while (Test-Path "$mainArt/locks/PHONE_RUN") { Start-Sleep 60 }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'unity slot acquire failed' }
try {
    while (Test-Path "$mainArt/locks/PHONE_RUN") { Start-Sleep 60 }
    . "$PWD/scripts/env.ps1"
    Repair-UnityLicenseVisibility
    $hubLicense = Get-ChildItem "$env:LOCALAPPDATA\Packages\*\LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml" -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    $localLicense = Join-Path $env:LOCALAPPDATA 'Unity\licenses\UnityEntitlementLicense.xml'
    if ($hubLicense -and ((-not (Test-Path $localLicense)) -or $hubLicense.LastWriteTime -gt (Get-Item $localLicense).LastWriteTime)) {
        New-Item -ItemType Directory -Force (Split-Path $localLicense) | Out-Null
        Copy-Item $hubLicense.FullName $localLicense -Force
    }
    $exe = 'C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe'
    $proc = Start-Process $exe -Wait -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -quit -projectPath `"$l`" -buildTarget Win64 -executeMethod Build.Run -logFile `"$d/editor.log`""
    if ($proc.ExitCode) {
        Select-String "$d/editor.log" -Pattern 'error |Exception|failed' | Select-Object -Last 15
        throw "Unity build failed ($($proc.ExitCode))"
    }
    if (Select-String "$d/editor.log" -Quiet -Pattern 'Shader error in') { throw 'shader error' }
    while (Test-Path "$mainArt/locks/PHONE_RUN") { Start-Sleep 60 }
    & "$l/out/Diagnostic.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tileLab "$d" -logFile "$d/player.log" | Out-Host
    if ($LASTEXITCODE) { throw "Diagnostic.exe failed ($LASTEXITCODE)" }
    Get-Content "$d/before.txt", "$d/after.txt"
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
