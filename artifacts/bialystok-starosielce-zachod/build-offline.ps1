#requires -Version 7.0
param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-starosielce-zachod'
$owner = "tile-$rid-s25"
$ev = "artifacts/$rid"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUTF8 = '1'
$env:PYTHONUNBUFFERED = '1'

function Run-Wg([string]$Name, [string[]]$Arguments) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B @Arguments 2>&1 | Tee-Object "$ev/$Name.log" | Out-Host
    $code = $LASTEXITCODE
    "$Name exit=$code seconds=$($timer.Elapsed.TotalSeconds)" | Tee-Object "$ev/build-offline-time.txt" -Append | Out-Host
    if ($code) { throw "wgpy zakończył $Name kodem $code" }
}

if ((git branch --show-current) -ne $owner) { throw "Uruchom w worktree $owner" }
foreach ($path in 'Data/raw/derived', 'Data/raw/gugik', 'Data/raw/osm') {
    if ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Staging nadal współdzielony: $path"
    }
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    Run-Wg 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')
    if (!$CheckOnly) {
        Run-Wg 'build-world' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--context', '--refresh-restrictions')
        Run-Wg 'export-route' @('scripts/export-route.py', '--region', $rid)
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
