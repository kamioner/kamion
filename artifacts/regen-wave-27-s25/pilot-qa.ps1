[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
$ids = $anchors + $pilotTiles
if (!$PSCmdlet.ShouldProcess(($ids -join ', '), 'Zapisz High clear/overcast pilota z sąsiadami')) { return }
$guard = Enter-RegionalWave
try {
    Assert-WavePrepared
    foreach ($id in $ids) {
        Assert-RegionalTile $id
        $neighbours = @(($seams | Where-Object z -CEQ $id).do +
                        ($seams | Where-Object do -CEQ $id).z |
                        Where-Object { $_ -in $ids })
        Render-WaveTile $id 'pilot-neighbours' ($neighbours -join ',')
    }
    Set-WaveStamp "$stateDir/dk19-pilot-visual.checked" (Get-Dk19PilotStamp)
} finally { Exit-RegionalWave $guard }
