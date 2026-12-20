param([switch]$PrepareOnly, [switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$owner = 'codex-ktl-q4-03-s25'
$a = 'C:/Users/matma/Documents/Claude/kamion/artifacts'
$d = "$PWD/artifacts/$owner"
$r = 'game/Assets/_Project/World/Runtime/Procedural'
$l = "$PWD/artifacts/VegLab"
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'

New-Item -ItemType Directory -Force "$l/Assets/Editor", "$l/ProjectSettings", "$l/Packages", $d | Out-Null
Copy-Item game/ProjectSettings/ProjectVersion.txt "$l/ProjectSettings"
Copy-Item game/Packages/*.json "$l/Packages"

# Prepare KTL split lists and verify SHA-256 / budget.
cmd /c $py "$PSScriptRoot/prepare.py"
if ($LASTEXITCODE) { throw 'prepare.py failed' }

# Pack textures for the 48 non-tree props using existing quality/pack_props.py.
cmd /c $py "$PSScriptRoot/../quality/pack_props.py" "$d/veg_props.txt" "$d/library"
if ($LASTEXITCODE) { throw 'pack_props.py failed' }

# Copy core procedural runtime files (read-only reuse).
foreach ($file in 'TileGeometry', 'TerrainJobs', 'RoadJobs', 'TileScheduler', 'JunctionJobs', 'PointRenderer') {
    Copy-Item "$r/$file.cs" "$l/Assets"
}
Copy-Item "$r/../WorldInstanceSet.cs" "$l/Assets"
foreach ($file in 'SkyModel', 'LightingPreset') {
    Copy-Item "game/Assets/_Project/Rendering/Runtime/Sky/$file.cs" "$l/Assets"
}

$render = 'game/Assets/_Project/Rendering'
Copy-Item "$render/Resources/Sky/T_ClearClouds.png" "$l/Assets"
Copy-Item "$render/Shaders/KamionAtmosphere.hlsl" "$l/Assets"
$sky = Get-Content "$render/Shaders/Sky.shader" -Raw
$sky.Replace(' "RenderPipeline" = "UniversalPipeline"', '').Replace('Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl', 'KamionAtmosphere.hlsl').Replace('return half4(c, 1.0);', 'return half4(LinearToSRGB(saturate(c)), 1.0);') | Set-Content "$l/Assets/Sky.shader"
$atmosphere = Get-Content "$render/Runtime/Sky/WorldAtmosphere.cs" -Raw
('using UnityEngine; namespace Game.Rendering {' + $atmosphere.Substring($atmosphere.IndexOf('    public static class CloudNoise'))) | Set-Content "$l/Assets/CloudNoise.cs"

# Ground / road textures
Copy-Item art-source/world/megascans/_generated/grass_surface/High/basecolor.png "$l/Assets/Grass.png"
Copy-Item art-source/world/cc0/_raw/asphalt_04/asphalt_04_diff_2k.jpg "$l/Assets/Asphalt.jpg"
Copy-Item art-source/world/cc0/_raw/gravel_floor_02/gravel_floor_02_diff_2k.jpg "$l/Assets/Gravel.jpg"
Copy-Item game/Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl "$l/Assets"
Copy-Item "$PSScriptRoot/../quality/Ground.txt" "$l/Assets/Ground.shader"
Copy-Item "$PSScriptRoot/../quality/Props.shader" "$l/Assets"

# Vegetation library assets (read-only copies into lab project).
Copy-Item art-source/world/vegetation/trees.glb "$l/Assets"
Copy-Item art-source/world/vegetation/trees_lod2.glb "$l/Assets"
Copy-Item art-source/world/vegetation/impostor_tree_*.png "$l/Assets"
Copy-Item art-source/world/vegetation/bark_*.png "$l/Assets"
Copy-Item art-source/world/vegetation/leaves_*.png "$l/Assets"
Copy-Item art-source/world/vegetation/forest_edge_mixed_far_atlas.png "$l/Assets"
Copy-Item art-source/world/vegetation/forest_edge_mixed_far_atlas_n.png "$l/Assets"
Copy-Item art-source/world/textures/verge_tufts.png "$l/Assets"
Copy-Item Data/raw/derived/knyszyn-w/world/far_field.glb "$l/Assets"

# Lab shaders
Copy-Item "$PSScriptRoot/VegCard.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/VegImpostor.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/FarForest.shader" "$l/Assets"

# Patch TileProbe.cs for the vegetation lab (save NMT bytes for height sampling, apply tree href/sink/yaw).
$src = Get-Content "$r/TileProbe.cs" -Raw
$code = $src.Substring(0, $src.IndexOf('            var host =')).Replace('using UnityEngine.Rendering.Universal;', '')
$code = $code.Replace('stage = "instances";', 'nmtSteps = steps; nmtOffsets = offsets; nmtBytes = bytes;
            if (!detailed) yield break;
            stage = "instances";')
$code = $code.Replace('white = profiles ?', 'if (detailed) shoulder.mainTexture=gravelMap;
            white = profiles ?')
# Use trees_meta.json href_m and sink (-0.15 m for real trees, 0 for tree_floor) instead of bounds.size.y.
$oldScale = @'
                float unit = model.StartsWith("tree_",StringComparison.Ordinal)
                    ? Mathf.Max(.1f,library.prototypes[id].lods[0].bounds.size.y) : 0;
                for (int j=0; j<n; j++)
                {
                    if ((j & 127)==127 && Due) { yield return Pause(); slice.Start(); }
                    var pos = Geometry.Point(input);
                    var rot = Quaternion.Euler(0,-input.ReadUInt16()*0.005729578f,0);
                    var h = input.ReadUInt16()*0.01f;
                    var scale = h > 0 && unit > 0 ? h/unit : 1f;
                    matrices.Add(Matrix4x4.TRS(pos,rot,Vector3.one*scale));
                }
'@
$newScale = @'
                float unit = (id < trees.Length) ? Mathf.Max(.1f, trees[id].href) : 0f;
                float sink = (id < trees.Length) ? trees[id].sink : 0f;
                for (int j=0; j<n; j++)
                {
                    if ((j & 127)==127 && Due) { yield return Pause(); slice.Start(); }
                    var pos = Geometry.Point(input);
                    pos.y -= sink;
                    var rot = Quaternion.Euler(0,-input.ReadUInt16()*0.005729578f,0);
                    var h = input.ReadUInt16()*0.01f;
                    var scale = h > 0 && unit > 0 ? h/unit : 1f;
                    matrices.Add(Matrix4x4.TRS(pos,rot,Vector3.one*scale));
                }
'@
if ($code.IndexOf($oldScale.Replace("`r`n", "`n")) -lt 0 -and $code.IndexOf($oldScale) -lt 0) {
    throw 'Could not patch tree scale block in TileProbe.cs'
}
$code = $code.Replace("`r`n", "`n").Replace($oldScale.Replace("`r`n", "`n"), $newScale.Replace("`r`n", "`n"))
$code += @'
            visible = set;
            Debug.Log($"KTL instances={matrices.Count} skipped={skipped}");
            yield return Pause();
        }
'@
$code += Get-Content "$PSScriptRoot/Adapter.txt" -Raw
$code += Get-Content "$PSScriptRoot/Run.txt" -Raw
$code | Set-Content "$l/Assets/TileProbe.cs"

Copy-Item "$PSScriptRoot/Build.txt" "$l/Assets/Editor/Build.cs"
Copy-Item "$r/../../Import/GlbReader.cs", "$r/../../Import/MiniJson.cs" "$l/Assets/Editor"

Copy-Item "$d/veg_props.txt" "$l/veg_props.txt"
Copy-Item "$d/veg_trees.txt" "$l/veg_trees.txt"
Copy-Item "$d/tree_meta_lab.json" "$l/tree_meta_lab.json"

New-Item -ItemType Directory -Force "$l/library/maps" | Out-Null
Copy-Item "$d/library/manifest.json" "$l/library/manifest.json"
Copy-Item "$d/library/maps/*" "$l/library/maps"

$libs = @(Get-Item Data/raw/derived/knyszyn-w/props/street_props.glb)
foreach ($name in (Get-Content "$d/veg_props.txt") -like 'fab_*') {
    $libs += Get-ChildItem art-source/world/megascans/_generated -Recurse -Filter "$name.glb" | Sort-Object FullName | Select-Object -First 1
}
$libs.FullName | Set-Content "$l/libs.txt"

if ($PrepareOnly) { return }

while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'slot acquire failed' }
try {
    if (-not $SkipBuild) {
        while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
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
            Select-String "$d/editor.log" -Pattern 'error |Exception|failed' | Select-Object -Last 20
            throw "Unity exit $($proc.ExitCode)"
        }
        if (Select-String "$d/editor.log" -Quiet -Pattern 'Shader error in') {
            Select-String "$d/editor.log" -Pattern 'Shader error in' -Context 0,3 | Select-Object -First 10
            throw 'shader error'
        }
    }
    while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
    & "$l/out/Diagnostic.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tileLab "$d" after -logFile "$d/after.log" | Out-Host
    if ($LASTEXITCODE) { throw "Diagnostic exit $LASTEXITCODE" }
    Get-Content "$d/after.txt"
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
