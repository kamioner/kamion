param([switch]$PrepareOnly, [string]$Mode='after')
$ErrorActionPreference='Stop'
$owner='codex-ktl-q4-02-s25'
$a='C:/Users/matma/Documents/Claude/kamion/artifacts'
$d="$PWD/artifacts/$owner"
$r="game/Assets/_Project/World/Runtime/Procedural"
$l="$PWD/artifacts/SignsLab"
$py='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
New-Item -ItemType Directory -Force "$l/Assets/Editor","$l/ProjectSettings","$l/Packages",$d | Out-Null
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
$sky=Get-Content "$render/Shaders/Sky.shader" -Raw
$sky.Replace(' "RenderPipeline" = "UniversalPipeline"','').Replace('Assets/_Project/Rendering/Shaders/KamionAtmosphere.hlsl','KamionAtmosphere.hlsl').Replace('return half4(c, 1.0);','return half4(LinearToSRGB(saturate(c)), 1.0);') | Set-Content "$l/Assets/Sky.shader"
$atmosphere=Get-Content "$render/Runtime/Sky/WorldAtmosphere.cs" -Raw
('using UnityEngine; namespace Game.Rendering {' + $atmosphere.Substring($atmosphere.IndexOf('    public static class CloudNoise'))) | Set-Content "$l/Assets/CloudNoise.cs"
Copy-Item art-source/world/megascans/_generated/grass_surface/High/basecolor.png "$l/Assets/Grass.png"
Copy-Item art-source/world/cc0/_raw/asphalt_04/asphalt_04_diff_2k.jpg "$l/Assets/Asphalt.jpg"
Copy-Item art-source/world/cc0/_raw/gravel_floor_02/gravel_floor_02_diff_2k.jpg "$l/Assets/Gravel.jpg"
Get-ChildItem "$d/faces/*.png" | ForEach-Object { Copy-Item $_.FullName "$l/Assets/sign_$($_.BaseName).png" }
Copy-Item "$d/signs-sz.txt" "$l/signs-sz.txt"
Copy-Item "$d/signs-sz.txt" "$d/signs-sz.txt" -ErrorAction SilentlyContinue
$src=Get-Content "$r/TileProbe.cs" -Raw
$code=$src.Substring(0,$src.IndexOf('            var host =')).Replace('using UnityEngine.Rendering.Universal;','')
$code=$code.Replace('stage = "instances";','if (!detailed) yield break;
            stage = "instances";')
$code=$code.Replace('white = profiles ?', 'if (detailed) shoulder.mainTexture=gravelMap;
            white = profiles ?')
$code=$code.Replace('                    var scale = h > 0 && unit > 0 ? h/unit : 1f;
                    matrices.Add(Matrix4x4.TRS(pos,rot,Vector3.one*scale));',
                    '                    var scale = h > 0 && unit > 0 ? h/unit : 1f;
                    var scl = Vector3.one * scale;
                    if (model=="sign_post") {
                        int qe=Mathf.RoundToInt((pos.x+1024f)*25f), qn=Mathf.RoundToInt((pos.z+1024f)*25f);
                        if (postSz.TryGetValue(((long)qe<<32)|(uint)qn, out float sz) && sz>0) scl = new Vector3(1f,sz,1f);
                    }
                    matrices.Add(Matrix4x4.TRS(pos,rot,scl));')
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
$libs=@(Get-Item Data/raw/derived/knyszyn-w/props/street_props.glb,art-source/world/vegetation/trees.glb)
foreach($name in (Get-Content "$d/props.txt") -like 'fab_*'){
    $libs+=Get-ChildItem art-source/world/megascans/_generated -Recurse -Filter "$name.glb" | Sort-Object FullName | Select-Object -First 1
}
$libs.FullName | Set-Content "$l/libs.txt"
Copy-Item "$PSScriptRoot/../quality/Props.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/../quality/Vegetation.shader" "$l/Assets"
Copy-Item "$PSScriptRoot/Signs.shader" "$l/Assets"
Copy-Item game/Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl "$l/Assets"
Copy-Item "$PSScriptRoot/../quality/Ground.txt" "$l/Assets/Ground.shader"
Copy-Item "$d/detail.ktl" "$d/knyszyn-w.ktl"
if ($PrepareOnly) {return}
while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {
 cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$d/tests.log"
 Get-Content "$d/tests.log" -Tail 4
 if($LASTEXITCODE){throw 'pytest failed'}
 while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
 $exe='C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe'
 $proc=Start-Process $exe -Wait -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -quit -projectPath `"$l`" -buildTarget Win64 -executeMethod Build.Run -logFile `"$d/editor.log`""
 if($proc.ExitCode){Select-String "$d/editor.log" -Pattern 'error |Exception|failed' | Select-Object -Last 12; throw $proc.ExitCode}
 if(Select-String "$d/editor.log" -Quiet -Pattern 'Shader error in'){throw 'shader error'}
 while(Test-Path "$a/locks/PHONE_RUN"){Start-Sleep 60}
 & "$l/out/Diagnostic.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tileLab "$d" $Mode -logFile "$d/$Mode.log" | Out-Host
 if($LASTEXITCODE){throw $Mode}
 Get-Content "$d/$Mode.txt"
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
