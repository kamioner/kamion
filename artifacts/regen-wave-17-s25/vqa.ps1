param([Parameter(Mandatory)][ValidateSet('before','after')][string]$Phase)

. "$PSScriptRoot/common.ps1"
Initialize-WaveRuntime
$views = @(@{ Tile = 'bialystok-industrial-c'; Camera = 'stretch_04,g3a_rondo_bie_approach' })
foreach ($view in $views) {
    $tile = $view.Tile
    if ($Phase -eq 'after' -and -not (Test-Path -LiteralPath "$stateDir/tiles/$tile.done")) {
        throw "Brak ukończonego kafla $tile."
    }
    $log = "$evidenceDir/logs/vqa-$Phase-$tile.log"
    $scene = 'WorldC_High'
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
