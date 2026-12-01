param([Parameter(Mandatory)] [ValidateSet('before', 'after')] [string]$Phase, [switch]$ReuseExports)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$job = 'codex-hero-fix-bridges-s25'
$python = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
Push-Location $root
try {
    . ./scripts/env.ps1
    $output = Join-Path $root "artifacts/$job/$Phase"
    New-Item -ItemType Directory -Force $output | Out-Null
    $protected = @('game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat',
                   'game/ProjectSettings/QualitySettings.asset',
                   'game/ProjectSettings/ProjectSettings.asset')
    if (git status --porcelain -- $protected) { throw 'Unity QA requires clean lighting and project settings.' }
    $sites = @(
        @{ Name = 'narew'; Dir = "$job/narew"; Python = 'narew'; Class = 'Biebrza'; Method = 'RunNarew' }
        @{ Name = 'biebrza'; Dir = 'codex-hero-biebrza-s25'; Python = 'biebrza'; Class = 'Biebrza'; Method = 'RunRevision' }
        @{ Name = 'grajewo'; Dir = 'codex-hero-grajewo-s25'; Python = 'grajewo'; Class = 'Grajewo'; Method = 'RunRevision' }
    )
    $tools = 'game/Assets/_Generated/BridgeCritiquePreviewTools/Editor'
    New-Item -ItemType Directory -Force $tools | Out-Null
    foreach ($class in 'Biebrza', 'Grajewo') {
        Copy-Item (Join-Path $PSScriptRoot "${class}Preview.cs") $tools -Force
    }

    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
    if ($LASTEXITCODE -ne 0) { throw 'Unable to acquire the heavy slot.' }
    try {
        foreach ($site in $sites) {
            $dest = Join-Path $output $site.Name
            New-Item -ItemType Directory -Force $dest | Out-Null
            $path = "artifacts/$($site.Dir)"
            if (-not $ReuseExports) {
                cmd /c $python "tools/blender/world/landmarks/preview_$($site.Python).py" 2>&1 |
                    Tee-Object -FilePath "$dest/export.log"
                if ($LASTEXITCODE -ne 0) { throw "QA export failed for $($site.Name)." }
            }
            if (-not (Test-Path "$path/preview.glb")) { throw "Missing $path/preview.glb." }
            foreach ($file in 'geometry-audit.json', 'gis-placement.json', 'cameras.json', 'materials.json') {
                if (Test-Path "$path/$file") { Copy-Item "$path/$file" $dest -Force }
            }
            while (Test-Path 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN') {
                Start-Sleep -Seconds 60
            }
            $log = "$dest/unity.log"
            try {
                $code = Invoke-UnityBatch -LogFile $log -BuildTarget Win64 -Arguments @(
                    '-executeMethod', "$($site.Class)Preview.$($site.Method)", '-materialTier', 'High',
                    '-qaPcTiers', '1', '-qaNeighbours', 'none'
                )
                if ($code -ne 0 -or -not (Select-String -Quiet -Path $log -Pattern "$($site.Name.ToUpperInvariant())_QA_RESULT OK")) {
                    Show-UnityLogErrors $log
                    throw "Unity QA failed for $($site.Name). Exit $code."
                }
                Copy-Item "$path/unity/after/clear", "$path/unity/after/overcast" $dest -Recurse -Force
            } finally {
                git restore -- $protected
            }
        }
    } finally {
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
    }
} finally {
    Pop-Location
}
