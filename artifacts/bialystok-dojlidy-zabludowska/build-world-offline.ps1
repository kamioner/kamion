#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-dojlidy-zabludowska'
$owner = "tile-$rid-s25"
if ((git branch --show-current) -ne $owner) { throw "Uruchom w worktree $owner." }
foreach ($path in 'Data/raw/derived', 'Data/raw/gugik', 'Data/raw/osm') {
    if ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Wymagany prywatny staging: $path"
    }
}
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
function Run-Wg([string]$Log, [string[]]$Arguments) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B -u @Arguments 2>&1 | Tee-Object (Join-Path $PSScriptRoot "$Log.log") | Out-Host
    $code = $LASTEXITCODE
    $clock.Stop()
    "exit=$code seconds=$($clock.Elapsed.TotalSeconds)" | Set-Content (Join-Path $PSScriptRoot "$Log-time.txt")
    if ($code -ne 0) { throw "wgpy exit $($code): $Arguments" }
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    Run-Wg 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')
    Run-Wg 'build_world' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--context', '--refresh-restrictions')
    Run-Wg 'export-route' @('scripts/export-route.py', '--region', $rid)
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
