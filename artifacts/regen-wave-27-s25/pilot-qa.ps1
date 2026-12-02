[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
$ids = $anchors + $pilotTiles
if (!$PSCmdlet.ShouldProcess(($ids -join ', '), 'Zapisz High clear/overcast pilota z sąsiadami')) { return }
$guard = Enter-RegionalWave
try {
    Assert-WavePrepared
    foreach ($id in $ids) { Assert-RegionalTile $id }
    $stagedGraph = "$stateDir/pilot-tile_graph.json"
    $runtimeGraph = "$waveRoot/game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json"
    $baselineGraph = [IO.File]::ReadAllBytes($runtimeGraph)
    Invoke-WaveStep 'graf kafli pilota' $python @('-m','tools.worldgen.streaming.tile_graph','--out',$stagedGraph) "$evidenceDir/logs/pilot-qa.log"
    try {
        Copy-Item -LiteralPath $stagedGraph -Destination $runtimeGraph
        foreach ($id in $ids) {
            $neighbours = @(@(($seams | Where-Object z -CEQ $id).do) + @(
                            ($seams | Where-Object do -CEQ $id).z) |
                            Where-Object { $_ -in $ids })
            Render-WaveTile $id 'pilot-neighbours' ($neighbours -join ',')
        }
        Set-WaveStamp "$stateDir/dk19-pilot-visual.checked" (Get-Dk19PilotStamp)
    } finally {
        [IO.File]::WriteAllBytes($runtimeGraph, $baselineGraph)
    }
} finally { Exit-RegionalWave $guard }
