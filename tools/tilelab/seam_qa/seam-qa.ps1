param()
$ErrorActionPreference = 'Stop'
$owner = 'codex-ktl-q4-05-s25'
$a = 'C:/Users/matma/Documents/Claude/kamion/artifacts'
$d = "$PWD/artifacts/$owner"
$l = "$PWD/artifacts/SeamLab"
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
New-Item -ItemType Directory -Force "$l/Assets/Editor", "$l/ProjectSettings", "$l/Packages", "$d/visual", "$d/lab" | Out-Null
Copy-Item game/ProjectSettings/ProjectVersion.txt "$l/ProjectSettings"
@'
{
  "dependencies": {
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.modules.screencapture": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.terrainphysics": "1.0.0"
  }
}
'@ | Set-Content "$l/Packages/manifest.json"
Copy-Item "$PSScriptRoot/SeamRun.txt" "$l/Assets/SeamRun.cs"
Copy-Item "$PSScriptRoot/Road.txt" "$l/Assets/Road.shader"
Copy-Item "$PSScriptRoot/Build.txt" "$l/Assets/Editor/Build.cs"
Copy-Item art-source/world/megascans/_generated/grass_surface/High/basecolor.png "$d/lab/Grass.png"
Copy-Item art-source/world/cc0/_raw/asphalt_04/asphalt_04_diff_2k.jpg "$d/lab/Asphalt.jpg"
Copy-Item "$d/lab/Grass.png" "$l/Grass.png"
Copy-Item "$d/lab/Asphalt.jpg" "$l/Asphalt.jpg"

while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'slot' }
try {
    & $py tools/tilelab/seam_qa/prepare.py
    if ($LASTEXITCODE) { throw 'prepare' }
    while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
    . "$PWD/scripts/env.ps1"
    Repair-UnityLicenseVisibility
    $exe = 'C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe'
    $proc = Start-Process $exe -Wait -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -quit -projectPath `"$l`" -buildTarget Win64 -executeMethod Build.Run -logFile `"$d/editor.log`""
    if ($proc.ExitCode) {
        Select-String "$d/editor.log" -Pattern 'error |Exception|failed' | Select-Object -Last 16
        throw $proc.ExitCode
    }
    if (Select-String "$d/editor.log" -Quiet -Pattern 'Shader error in') { throw 'shader error' }
    while (Test-Path "$a/locks/PHONE_RUN") { Start-Sleep 60 }
    Remove-Item "$d/visual/*.png" -ErrorAction SilentlyContinue
    $player = Start-Process "$l/out/SeamLab.exe" -Wait -PassThru -ArgumentList "-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -seamLab `"$d`" `"$d/visual`" -logFile `"$d/player.log`""
    if ($player.ExitCode) {
        Get-Content "$d/player.log" -Tail 30
        throw "player $($player.ExitCode)"
    }
    if (Select-String "$d/player.log" -Quiet -Pattern 'Exception:') {
        Get-Content "$d/player.log" -Tail 30
        throw 'player exception'
    }
    Get-ChildItem "$d/visual/*.png" | Measure-Object | Select-Object Count
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
