$ErrorActionPreference="Stop"
$a=Split-Path $PSScriptRoot -Leaf
$reg="bialystok-krywlany-olmonty"
$wg="C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd"
$env:PYTHONUTF8=1
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $a
if($LASTEXITCODE){throw "slot"}
try {
 & $wg -B tools/worldgen/roads/build_world.py --region $reg --check-route *> "$PSScriptRoot/check.log"
 if($LASTEXITCODE){throw "check"}
 & $wg -B -u "$PSScriptRoot/isolated.py" *> "$PSScriptRoot/build.log"
 Get-Content "$PSScriptRoot/build.log" -Tail 10
 if($LASTEXITCODE){throw "build"}
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $a}
