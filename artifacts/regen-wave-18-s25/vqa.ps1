[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][ValidateSet('before','after')][string]$Phase)

. "$PSScriptRoot/common.ps1"
$views = foreach ($entry in $cameraQueue) {
    $tile = $entry.tile
    $cameraPath = "$waveRoot/Data/Regions/$tile/generated/control_cameras.json"
    $available = (Get-Content -LiteralPath $cameraPath -Raw | ConvertFrom-Json).cameras
    $cameras = $entry.cameras -split ','
    if ($cameras.Count -notin 1, 2 -or @($cameras | Sort-Object -Unique).Count -ne $cameras.Count) {
        throw "$tile wymaga jednej lub dwóch różnych kamer."
    }
    $missing = @($cameras | Where-Object { -not $_ -or $_ -cnotin $available.id })
    if ($missing.Count) { throw "Nieprawidłowe ID kamer w ${cameraPath}: '$($missing -join "', '")'." }
    # RegionScenes.SceneNameFor zachowuje historyczną nazwę sceny C.
    $scene = if ($tile -ceq 'bialystok-industrial-c') { 'WorldC_High' } else { "World_${tile}_High" }
    Write-Host "VQA $Phase | $tile | $scene | High clear / overcast | $($entry.cameras)"
    @{ Tile = $tile; Scene = $scene; Camera = $entry.cameras
        Definitions = @($available | Where-Object id -CIn $cameras) }
}
if (-not $PSCmdlet.ShouldProcess(($cameraQueue.tile -join ', '), "Renderuj visual QA ($Phase)")) { return }

Initialize-WaveRuntime
foreach ($view in $views) {
    $tile = $view.Tile
    if ($Phase -eq 'after' -and -not (Test-Path -LiteralPath "$stateDir/tiles/$tile.done")) {
        throw "Brak ukończonego kafla $tile."
    }
    $log = "$evidenceDir/logs/vqa-$Phase-$tile.log"
    $viewDir = "$evidenceDir/vqa/$Phase/$tile"
    New-Item -ItemType Directory -Force $viewDir | Out-Null
    ConvertTo-Json -InputObject $view.Definitions -Depth 10 | Set-Content -LiteralPath "$viewDir/cameras.json"
    Invoke-WaveUnity "$waveName-vqa" $log {
        if ($Phase -eq 'before') { Invoke-WaveImport $tile $log }
        foreach ($lighting in @('clear','overcast')) {
            $destination = "$viewDir/High-$lighting"
            $started = [DateTime]::UtcNow
            Invoke-WaveStep "visual-qa $lighting" 'pwsh' @('-NoProfile', '-File', 'scripts/visual-qa.ps1', '-Scene', $view.Scene,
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
