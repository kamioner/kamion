param([Parameter(Mandatory)][ValidateSet('before','after')][string]$Phase)

. "$PSScriptRoot/common.ps1"
Initialize-WaveRuntime
$views = @(
    @{ Tile = 'knyszyn-s'; Camera = 'dk65_forest' },
    @{ Tile = 'dk65-07'; Camera = 'drive_wood,owner02_seam_n_cab' },
    @{ Tile = 'dw671-tykocin-03'; Camera = 'route_s2035' },
    @{ Tile = 'monki-e'; Camera = 'route_s0146' },
    @{ Tile = 's8-01'; Camera = 'roundabout_01_above' }
)
foreach ($view in $views) {
    $tile = $view.Tile
    if ($Phase -eq 'after' -and -not (Test-Path -LiteralPath "$stateDir/tiles/$tile.done")) {
        throw "Brak ukończonego kafla $tile."
    }
    $log = "$evidenceDir/logs/vqa-$Phase-$tile.log"
    $scene = "World_${tile}_High"
    Invoke-WaveUnity "$waveName-vqa" $log {
        if ($Phase -eq 'before') { Invoke-WaveImport $tile $log }
        foreach ($lighting in @('clear','overcast')) {
            $destination = "$evidenceDir/vqa/$Phase/$tile/High-$lighting"
            $started = [DateTime]::UtcNow
            Invoke-WaveStep "visual-qa $lighting" 'pwsh' @('-NoProfile', '-File', 'scripts/visual-qa.ps1', '-Scene', $scene,
                '-BuildTarget', 'Win64', '-Tier', 'High', '-Pc', '-Width', '1920', '-Height', '1080',
                '-Neighbours', 'none', '-Wires', 'on', '-Lighting', $lighting, '-OutputDir', $destination,
                '-Cameras', $view.Camera) $log
            $fresh = @(Get-ChildItem -LiteralPath $destination -Filter '*.png' -File |
                Where-Object LastWriteTimeUtc -ge $started)
            $missing = @($view.Camera -split ',' | Where-Object {
                ($_ -replace '_','-') -notin ($fresh.BaseName -replace '_','-')
            })
            if ($missing.Count) { throw "Brak świeżych PNG w ${destination}: $($missing -join ', ')." }
        }
    }
}
